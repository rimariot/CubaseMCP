// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Ricostruisce le due frasi della 1.4 attraverso lo stesso percorso STDIO e client Codex.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

internal static partial class Program
{
   /// <summary>Riusa i documenti restituiti dal server come input del confronto e delle anteprime.</summary>
   internal static async Task CheckCompositionWorkflow(Func<string, JsonObject, bool, Task<JsonNode>> call)
   {
      const string compose = "music_compose_phrase", compare = "music_compare_revisions", preview = "music_preview_midi";
      var first = MusicFixture("two-bar-motif-r1");
      var second = MusicFixture("two-bar-motif-r2");
      var phrase = await call(compose, new() { ["motif"] = first.DeepClone(), ["variation"] = MusicFixture("two-bar-motif-variation") }, false);
      Check(JsonNode.DeepEquals(first, phrase["motif"]) && JsonNode.DeepEquals(second, phrase["variant"]), "Generated motif r1 and variant r2 match both reference scores");
      var diff = await call(compare, new() { ["before"] = phrase["motif"]!.DeepClone(), ["after"] = phrase["variant"]!.DeepClone() }, false);
      var expectedDiff = JsonNode.Parse("""
         [{"eventId":"m01","kind":"modified","fields":{"durationTicks":{"before":480,"after":720}}},
          {"eventId":"m02","kind":"modified","fields":{"offsetTick":{"before":480,"after":720},"durationTicks":{"before":480,"after":240}}},
          {"eventId":"m05","kind":"modified","fields":{"durationTicks":{"before":480,"after":720}}},
          {"eventId":"m06","kind":"modified","fields":{"offsetTick":{"before":2400,"after":2640},"durationTicks":{"before":480,"after":240}}}]
         """);
      Check((string?)diff["documentId"] == "two-bar-motif" && (int?)diff["beforeRevision"] == 1 && (int?)diff["afterRevision"] == 2 &&
         diff["documentChanges"]!.AsObject().Count == 0 && JsonNode.DeepEquals(expectedDiff, diff["events"]), "Exactly two attacks and four durations changed");

      async Task<JsonArray> Preview(JsonNode document)
      {
         var data = await call(preview, new() { ["document"] = document.DeepClone() }, false);
         Check((string?)data["documentId"] == (string?)document["documentId"] && (int?)data["revision"] == (int?)document["revision"] &&
            (int?)data["ticksPerQuarter"] == 480, "Preview identifies its input revision and timebase");
         return data["events"]!.AsArray();
      }
      var origins = phrase["origins"]!.AsArray().ToDictionary(o => (string)o!["eventId"]!);
      var combined = await Preview(phrase["document"]!);
      Check(combined.Count == 16 && origins.Count == 16, "Four-bar phrase has 16 ordered MIDI events and 16 origins");
      foreach (var (source, key, part, start) in new[] { (first, "motif", "proposal", 0), (second, "variant", "response", 3840) })
      {
         var local = await Preview(phrase[key]!);
         var reference = source["notes"]!.AsArray();
         Check(local.Count == 8 && reference.Select((n, i) =>
         {
            string id = (string)n!["id"]!;
            var note = new JsonObject { ["eventId"] = id, ["voiceId"] = "lead", ["partId"] = "theme", ["channel"] = 1,
               ["pitch"] = (int)n["pitch"]!, ["velocity"] = (int)n["velocity"]!, ["tick"] = (int)n["offsetTick"]!, ["durationTicks"] = (int)n["durationTicks"]! };
            if (!JsonNode.DeepEquals(note, local[i])) return false;
            string fullId = part + "." + id;
            note["eventId"] = fullId;
            note["partId"] = part;
            note["tick"] = start + (int)n["offsetTick"]!;
            var origin = origins[fullId]!;
            return JsonNode.DeepEquals(note, combined[(start == 0 ? 0 : 8) + i]) && (string?)origin["sourceEventId"] == id &&
               (string?)origin["sourceDocumentId"] == "two-bar-motif" && (int?)origin["sourceRevision"] == (int?)source["revision"];
         }).All(equal => equal), part + ": reconstructed eight source notes and eight phrase notes with provenance");
      }
      var brief = MusicFixture("curva-in-re-brief");
      var composed = await call(compose, new() { ["brief"] = brief.DeepClone() }, false);
      var events = await Preview(composed["document"]!);
      Check(composed["occurrences"]!.AsArray().Select(o => (string?)o!["role"]).SequenceEqual(["theme", "sequence", "reprise", "retrograde"]) &&
         events.Select(e => (int)e!["pitch"]!).SequenceEqual([62,64,65,69,64,65,67,71,62,64,65,69,69,65,64,62]) &&
         events.Select(e => (int)e!["tick"]!).SequenceEqual([0,480,720,960,1440,1920,2280,2400,2880,3360,3600,3840,4320,4800,5040,5280]) &&
         events.Select(e => (int)e!["durationTicks"]!).SequenceEqual([480,240,240,480,480,360,120,480,480,240,240,480,480,240,240,480]) &&
         events.Select(e => (int)e!["velocity"]!).SequenceEqual([96,76,76,76,76,76,96,76,96,76,76,76,96,76,76,76]) &&
         events.All(e => (string?)e!["voiceId"] == "lead" && (int?)e["channel"] == 1), "Curva in Re: four roles, all 16 pitches, attacks, durations and accents");
      brief["maxPitch"] = 69;
      var invalid = await call(compose, new() { ["brief"] = brief }, true);
      Check((string?)invalid["reason"] == "invalid_arguments" && ((string)invalid["message"]!).Contains("bar2.n4 requires MIDI 71"),
         "Incompatible register identifies the required note");
   }
}
