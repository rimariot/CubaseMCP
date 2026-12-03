// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Espone su MCP la composizione delle alternative, la revisione per battuta e il confronto tecnico.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;
using CubaseMCP.Music;

namespace CubaseMCP.Protocol;

/// <summary>Adatta i tre passaggi del workflow creativo a richieste e risultati MCP in memoria.</summary>
internal static class HarmonizationTools
{
   internal const string Compose = "music_harmonize_brief", Revise = "music_revise_harmony", Compare = "music_compare_harmonizations";
   internal static readonly string[] Names = [Compose, Revise, Compare];

   /// <summary>Descrive gli ingressi chiusi con gli stessi metadati generati usati per deserializzarli.</summary>
   internal static JsonObject Definition(string name)
   {
      var json = MusicJsonContext.Default;
      (JsonTypeInfo Type, string Description) input = name switch
      {
         Compose => (json.HarmonizeArguments, "Generate two offline harmonizations of one melody from inline briefs. Supply a 3/4 melody and a v1 harmony brief with two ordered degree palettes (1..7), their final degrees and a MIDI register. Pass the returned proposals to music_revise_harmony or music_compare_harmonizations."),
         Revise => (json.ReviseHarmonyArguments, "Revise one accompanying chord in the inline proposals returned by music_harmonize_brief or this tool. Specify documentId, current baseRevision, one-based bar and allowed degree. Returns both proposals, preserving the melody and all other bars."),
         Compare => (json.CompareHarmonizationsArguments, "Compare the two current revisions in the supplied harmonization result. Measure melodic identity, chord-tone duration, register, voice motion and final degrees from the notes. Musical preference requires listening."),
         _ => throw new ArgumentException("Unknown harmonization tool.", nameof(name))
      };
      var schema = input.Type.GetJsonSchemaAsNode(new() { TreatNullObliviousAsNonNullable = true }).AsObject();
      var props = schema["properties"]!;
      if (name == Compose)
      {
         MusicTools.DocumentSchema(out var definitions);
         schema["$defs"] = new JsonObject { ["text"] = definitions["text"]!.DeepClone() };
         props["melody"] = CompositionTools.BriefSchema();
         var harmony = props["harmony"]!["properties"]!;
         harmony["schemaVersion"]!["const"] = 1;
         harmony["minPitch"] = IntegerRange(0, 127);
         harmony["maxPitch"] = IntegerRange(0, 127);
         harmony["velocity"] = IntegerRange(1, 127);
         var palettes = harmony["alternatives"]!;
         palettes["minItems"] = 2;
         palettes["maxItems"] = 2;
         var palette = palettes["items"]!["properties"]!;
         palette["degrees"]!["minItems"] = 1;
         palette["degrees"]!["uniqueItems"] = true;
         palette["degrees"]!["items"] = IntegerRange(1, 7);
         palette["finalDegree"] = IntegerRange(1, 7);
      }
      if (name == Revise)
      {
         var edit = props["edit"]!["properties"]!;
         edit["baseRevision"] = IntegerRange(1, int.MaxValue);
         edit["bar"] = IntegerRange(1, int.MaxValue);
         edit["degree"] = IntegerRange(1, 7);
      }
      return new()
      {
         ["name"] = name, ["description"] = input.Description,
         ["inputSchema"] = schema,
         ["annotations"] = new JsonObject { ["readOnlyHint"] = true, ["destructiveHint"] = false, ["openWorldHint"] = false }
      };
   }

   private static JsonObject IntegerRange(int low, int high) =>
      new() { ["type"] = "integer", ["minimum"] = low, ["maximum"] = high };

   /// <summary>Restituisce il rapporto del motore simbolico già usato dai comandi locali.</summary>
   internal static JsonObject Call(string name, JsonObject arguments, CancellationToken token)
   {
      var json = MusicJsonContext.Default;
      switch (name)
      {
         case Compose:
            var briefs = arguments.Deserialize(json.HarmonizeArguments)!;
            return JsonSerializer.SerializeToNode(BriefHarmonizer.Compose(briefs.Melody, briefs.Harmony, token), json.HarmonizationResult)!.AsObject();
         case Revise:
            var revision = arguments.Deserialize(json.ReviseHarmonyArguments)!;
            return JsonSerializer.SerializeToNode(BriefHarmonizer.Revise(revision.Proposals, revision.Edit), json.HarmonizationResult)!.AsObject();
         case Compare:
            var comparison = arguments.Deserialize(json.CompareHarmonizationsArguments)!;
            return JsonSerializer.SerializeToNode(HarmonyRubric.Compare(comparison.Proposals, token), json.HarmonyRubricReport)!.AsObject();
         default: throw new ArgumentException("Unknown harmonization tool.", nameof(name));
      }
   }
}
