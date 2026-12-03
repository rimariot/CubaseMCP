// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-03
// Pubblica gli schemi MCP e adatta i documenti in linea alle analisi musicali offline.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;

namespace CubaseMCP.Protocol;

/// <summary>Adatta le richieste di sola analisi senza dipendenze da file utente, bridge o trasporto MIDI.</summary>
internal static class MusicTools
{
   internal const string Harmony = "music_analyze_harmony";
   internal const string Voicings = "music_compare_voicings";
   internal static readonly string[] Names = [Harmony, Voicings, CompositionTools.Phrase, CompositionTools.Compare, CompositionTools.Preview, CompositionTools.Arrange];

   /// <summary>Separa il documento v1 dalle definizioni da inserire alla radice dello schema MCP.</summary>
   internal static JsonObject DocumentSchema(out JsonObject definitions)
   {
      using var file = typeof(MusicTools).Assembly.GetManifestResourceStream("Music.DocumentSchema")!;
      var document = JsonNode.Parse(file)!.AsObject();
      document.Remove("$schema");
      document.Remove("$defs", out var nested);
      definitions = nested!.AsObject();
      return document;
   }

   /// <summary>Incorpora lo schema canonico v1 risolvendo i suoi riferimenti alla radice degli argomenti.</summary>
   internal static JsonObject Definition(string name)
   {
      var document = DocumentSchema(out var definitions);
      if (name is not (Harmony or Voicings)) return CompositionTools.Definition(name, document, definitions);
      var properties = new JsonObject { ["document"] = document };
      JsonArray required;
      if (name == Harmony)
      {
         properties["startTick"] = new JsonObject { ["$ref"] = "#/$defs/tick" };
         properties["endTick"] = new JsonObject { ["$ref"] = "#/$defs/tick" };
         required = new("document", "startTick", "endTick");
      }
      else
      {
         properties["query"] = JsonNode.Parse("""
            {"type":"object","additionalProperties":false,"required":["fromTick","toTick","profile"],
             "properties":{
               "fromTick":{"$ref":"#/$defs/tick"},"toTick":{"$ref":"#/$defs/tick"},
               "profile":{"enum":["contrapuntal","parallel-friendly"]},"lockedBassVoiceId":{"type":["string","null"]},
               "choiceLimit":{"type":"integer","minimum":1,"maximum":2147483647,"default":100000},
               "registers":{"type":"array","items":{"type":"object","additionalProperties":false,
                  "required":["voiceId","minPitch","maxPitch"],"properties":{"voiceId":{"$ref":"#/$defs/text"},
                  "minPitch":{"type":"integer","minimum":0,"maximum":127},"maxPitch":{"type":"integer","minimum":0,"maximum":127}}}}}}
            """);
         required = new("document", "query");
      }
      return new()
      {
         ["name"] = name, ["description"] = name == Harmony
            ? "Analyze harmony in an inline v1 musical document over [startTick, endTick). Return keys, chords and source event IDs."
            : "Compare voice leading at fromTick and toTick in an inline v1 musical document, with a style profile and optional bass and register constraints.",
         ["inputSchema"] = new JsonObject { ["type"] = "object", ["properties"] = properties, ["required"] = required,
            ["additionalProperties"] = false, ["$defs"] = definitions },
         ["annotations"] = new JsonObject { ["readOnlyHint"] = true, ["destructiveHint"] = false, ["openWorldHint"] = false }
      };
   }

   /// <summary>Restituisce il rapporto con gli ID originali oppure una diagnostica dell'input.</summary>
   internal static JsonObject Call(string name, JsonObject arguments, CancellationToken cancellation)
   {
      var json = MusicJsonContext.Default;
      try
      {
         cancellation.ThrowIfCancellationRequested();
         JsonObject data;
         if (name == Harmony)
         {
            var args = arguments.Deserialize(json.HarmonyArguments)!;
            var report = HarmonicAnalysis.Analyze(args.Document, args.StartTick, args.EndTick, cancellation);
            data = JsonSerializer.SerializeToNode(report, json.HarmonyReport)!.AsObject();
            data["durationMilliseconds"] = args.Document.DurationMilliseconds(args.StartTick, args.EndTick);
         }
         else if (name == Voicings)
         {
            var args = arguments.Deserialize(json.VoicingArguments)!;
            var report = VoiceLeading.Compare(args.Document, args.Query, cancellation);
            data = JsonSerializer.SerializeToNode(report, json.VoiceLeadingReport)!.AsObject();
         }
         else if (HarmonizationTools.Names.Contains(name)) data = HarmonizationTools.Call(name, arguments, cancellation);
         else data = CompositionTools.Call(name, arguments, cancellation);
         cancellation.ThrowIfCancellationRequested();
         return ToolRegistry.Wrap(data, false);
      }
      catch (Exception ex) when (ex is JsonException or ArgumentException)
      {
         return ToolRegistry.Wrap(new() { ["status"] = "failed", ["reason"] = "invalid_arguments", ["message"] = ex.Message }, true);
      }
   }
}
