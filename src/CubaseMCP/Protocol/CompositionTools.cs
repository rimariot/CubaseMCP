// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-03
// Espone al client MCP composizione simbolica, confronto delle revisioni e anteprima MIDI offline.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;

namespace CubaseMCP.Protocol;

/// <summary>Adatta i contratti MCP di composizione e arrangiamento ai documenti in memoria.</summary>
internal static class CompositionTools
{
   internal const string Phrase = "music_compose_phrase";
   internal const string Compare = "music_compare_revisions";
   internal const string Preview = "music_preview_midi";
   internal const string Arrange = "music_arrange_theme";

   /// <summary>Restituisce il contratto del brief melodico con registri MIDI, accenti, ruoli e modi supportati.</summary>
   internal static JsonObject BriefSchema()
   {
      var brief = JsonNode.Parse("""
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
         """)!.AsObject();
      brief["properties"]!["mode"]!["enum"] = new JsonArray(ScalePattern.Names.Select(n => (JsonNode?)n).ToArray());
      return brief;
   }

   /// <summary>Annuncia i campi richiesti e riusa lo schema v1 per ogni documento in linea.</summary>
   internal static JsonObject Definition(string name, JsonObject document, JsonObject definitions)
   {
      definitions["document"] = document;
      static JsonObject Ref(string key) => new() { ["$ref"] = "#/$defs/" + key };
      var props = new JsonObject();
      var schema = new JsonObject { ["type"] = "object", ["properties"] = props, ["additionalProperties"] = false, ["$defs"] = definitions };
      if (name is Phrase or Arrange)
      {
         props["motif"] = Ref("document");
         props["variation"] = JsonNode.Parse("""
            {"type":"object","additionalProperties":false,"required":["shiftTicks","pairs"],"properties":{
               "shiftTicks":{"type":"integer","minimum":-2147483648,"maximum":2147483647,"not":{"const":0}},
               "pairs":{"type":"array","minItems":1,"items":{"type":"object","additionalProperties":false,"required":["firstId","secondId"],
                  "properties":{"firstId":{"$ref":"#/$defs/text"},"secondId":{"$ref":"#/$defs/text"}}}}}}
            """);
      }
      string description;
      switch (name)
      {
         case Phrase:
            description = "Compose an inline v1 phrase from a structured brief, or generate a rhythmic variant of a motif and assemble the proposal and response. Returns the document and its motif development.";
            props["brief"] = BriefSchema();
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
         case Arrange:
            description = "Arrange a two-bar C major motif in 4/4 across 32 bars. Apply optional pad velocity, return transition and bass density edits in that order. Returns sections, document with voices and parts, and event origins. Use document for comparison and multitrack MIDI preview.";
            schema["required"] = new JsonArray("motif", "variation");
            props["velocityEdit"] = JsonNode.Parse("""
               {"type":["object","null"],"additionalProperties":false,"required":["velocity","eventIds"],"properties":{
                  "velocity":{"type":"integer","minimum":1,"maximum":127},"eventIds":{"type":"array","minItems":1,"items":{"$ref":"#/$defs/text"}}}}
               """);
            props["transition"] = new JsonObject { ["type"] = "boolean", ["default"] = false };
            props["densityEdit"] = JsonNode.Parse("""
               {"type":["object","null"],"additionalProperties":false,"required":["documentId","baseRevision","changes"],"properties":{
                  "documentId":{"$ref":"#/$defs/text"},"baseRevision":{"type":"integer","minimum":1,"maximum":2147483647},
                  "changes":{"type":"array","minItems":1,"items":{"type":"object","additionalProperties":false,"required":["removeId","addNotes"],
                     "properties":{"removeId":{"$ref":"#/$defs/text"},"addNotes":{"type":"array","items":{"$ref":"#/$defs/note"}}}}}}}
               """);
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
         case Arrange:
            var args = arguments.Deserialize(json.ArrangementArguments)!;
            var arrangement = ThemeArrangement.Create(args.Motif, args.Variation);
            if (args.VelocityEdit is not null) arrangement = arrangement.ReviseVelocity(args.VelocityEdit);
            if (args.Transition) arrangement = arrangement.ApplyReturnTransition();
            if (args.DensityEdit is not null) arrangement = arrangement.ReviseDensity(args.DensityEdit);
            return JsonSerializer.SerializeToNode(arrangement, json.ThemeArrangement)!.AsObject();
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
