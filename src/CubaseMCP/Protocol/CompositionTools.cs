// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Espone al client MCP composizione simbolica, confronto delle revisioni e anteprima MIDI offline.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;

namespace CubaseMCP.Protocol;

/// <summary>Adatta i tre contratti di composizione MCP ai documenti in memoria.</summary>
internal static class CompositionTools
{
   internal const string Phrase = "music_compose_phrase";
   internal const string Compare = "music_compare_revisions";
   internal const string Preview = "music_preview_midi";

   /// <summary>Annuncia i campi richiesti e riusa lo schema v1 per ogni documento in linea.</summary>
   internal static JsonObject Definition(string name, JsonObject document, JsonObject definitions)
   {
      definitions["document"] = document;
      static JsonObject Ref(string key) => new() { ["$ref"] = "#/$defs/" + key };
      var props = new JsonObject();
      var schema = new JsonObject { ["type"] = "object", ["properties"] = props, ["additionalProperties"] = false, ["$defs"] = definitions };
      string description;
      switch (name)
      {
         case Phrase:
            description = "Compose an inline v1 phrase from a structured brief, or generate a rhythmic variant of a motif and assemble the proposal and response. Returns the document and its motif development.";
            props["motif"] = Ref("document");
            props["variation"] = JsonNode.Parse("""
               {"type":"object","additionalProperties":false,"required":["shiftTicks","pairs"],"properties":{
                  "shiftTicks":{"type":"integer","minimum":-2147483648,"maximum":2147483647,"not":{"const":0}},
                  "pairs":{"type":"array","minItems":1,"items":{"type":"object","additionalProperties":false,"required":["firstId","secondId"],
                     "properties":{"firstId":{"$ref":"#/$defs/text"},"secondId":{"$ref":"#/$defs/text"}}}}}}
               """);
            props["brief"] = JsonNode.Parse("""
               {"type":"object","additionalProperties":false,
                "required":["id","request","tonic","mode","finalMotifDegree","minPitch","maxPitch","bpm","form","accents"],
                "properties":{"id":{"$ref":"#/$defs/text"},"request":{"$ref":"#/$defs/text"},
                  "tonic":{"type":"string","description":"Spelled tonic with Artist octave, e.g. D3 (MIDI 62)."},
                  "mode":{"type":"string"},"finalMotifDegree":{"type":"integer","minimum":1,"maximum":8},
                  "minPitch":{"type":"integer","minimum":0,"maximum":127},"maxPitch":{"type":"integer","minimum":0,"maximum":127},
                  "bpm":{"type":"number","exclusiveMinimum":0},"form":{"type":"array","minItems":1,
                     "description":"One role per 3/4 bar, starting with theme.","items":{"enum":["theme","sequence","reprise","retrograde"]}},
                  "accents":{"type":"object","additionalProperties":false,"required":["themeNote","sequenceNote","baseVelocity","accentVelocity"],
                     "properties":{"themeNote":{"type":"integer","minimum":1,"maximum":4},"sequenceNote":{"type":"integer","minimum":1,"maximum":4},
                        "baseVelocity":{"type":"integer","minimum":1,"maximum":126},"accentVelocity":{"type":"integer","minimum":2,"maximum":127}}}}}
               """);
            props["brief"]!["properties"]!["mode"]!["enum"] = new JsonArray(ScalePattern.Names.Select(n => (JsonNode?)n).ToArray());
            schema["oneOf"] = JsonNode.Parse("""[{"required":["brief"],"maxProperties":1},{"required":["motif","variation"],"maxProperties":2}]""");
            break;
         case Compare:
            description = "Compare two ordered revisions of one v1 document by event ID, with added, removed and modified notes and document context changes.";
            props["before"] = Ref("document");
            props["after"] = Ref("document");
            schema["required"] = new JsonArray("before", "after");
            break;
         case Preview:
            description = "Preview v1 notes in memory, ordered by absolute tick, MIDI channel, pitch and event ID. Includes voice, part, velocity and duration in ticks.";
            props["document"] = Ref("document");
            schema["required"] = new JsonArray("document");
            break;
         default: throw new ArgumentException("Unknown composition tool.", nameof(name));
      }
      return new() { ["name"] = name, ["description"] = description, ["inputSchema"] = schema,
         ["annotations"] = new JsonObject { ["readOnlyHint"] = true, ["destructiveHint"] = false, ["openWorldHint"] = false } };
   }

   /// <summary>Valida gli argomenti completi e restituisce il risultato simbolico.</summary>
   internal static JsonObject Call(string name, JsonObject arguments, CancellationToken token)
   {
      var json = MusicJsonContext.Default;
      switch (name)
      {
         case Phrase when arguments.ContainsKey("brief"):
            var brief = arguments.Deserialize(json.BriefArguments)!;
            return JsonSerializer.SerializeToNode(BriefComposer.Compose(brief.Brief, token), json.BriefComposition)!.AsObject();
         case Phrase:
            var motif = arguments.Deserialize(json.MotifArguments)!;
            var variant = RhythmVariation.Apply(motif.Motif, motif.Variation);
            var phrase = PhraseAssembly.Create(motif.Motif, variant.Document);
            var report = JsonSerializer.SerializeToNode(phrase, json.AssembledPhrase)!.AsObject();
            report["motif"] = JsonSerializer.SerializeToNode(motif.Motif, json.MusicalDocument);
            report["variant"] = JsonSerializer.SerializeToNode(variant.Document, json.MusicalDocument);
            return report;
         case Compare:
            var revisions = arguments.Deserialize(json.RevisionArguments)!;
            return DocumentReview.Compare(revisions.Before, revisions.After, token);
         case Preview:
            var preview = arguments.Deserialize(json.PreviewArguments)!;
            return JsonSerializer.SerializeToNode(DocumentReview.Preview(preview.Document, token), json.DocumentPreview)!.AsObject();
         default: throw new ArgumentException("Unknown composition tool.", nameof(name));
      }
   }
}
