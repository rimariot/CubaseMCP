// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Rilegge le due revisioni dai client MCP e ricostruisce le anteprime dalle partiture di riferimento.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Confronta le risposte vere di STDIO e Codex con gli arrangiamenti collaudati negli incrementi precedenti.</summary>
internal sealed class ArrangementCheck(string r3Path, string r4Path, string evidenceDirectory)
{
   private readonly JsonNode reference3 = JsonNode.Parse(File.ReadAllText(r3Path))!;
   private readonly JsonNode reference4 = JsonNode.Parse(File.ReadAllText(r4Path))!;

   /// <summary>Invoca il server tramite il client indicato e conserva i risultati verificati per quel percorso.</summary>
   internal async Task Verify(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      Console.WriteLine("Arrangement workflow on " + client);
      var args = new JsonObject
      {
         ["motif"] = Program.MusicFixture("two-bar-motif-r1"), ["variation"] = Program.MusicFixture("two-bar-motif-variation"),
         ["velocityEdit"] = Program.MusicFixture("four-section-pad-velocity"), ["transition"] = true
      };
      var r3 = await call("music_arrange_theme", args, false);
      args["densityEdit"] = Program.MusicFixture("four-section-return-density");
      var r4 = await call("music_arrange_theme", args, false);
      Program.Check(JsonNode.DeepEquals(reference3, r3) && JsonNode.DeepEquals(reference4, r4),
         "Both returned arrangements match the saved r3 and r4, including every note and origin");
      var document3 = r3["document"]!;
      var document4 = r4["document"]!;
      var expectedSections = JsonNode.Parse("""
         [{"id":"intro","firstBar":1,"lastBar":8,"voiceIds":["lead"]},
          {"id":"theme","firstBar":9,"lastBar":16,"voiceIds":["lead","bass"]},
          {"id":"development","firstBar":17,"lastBar":24,"voiceIds":["lead","bass","pad"]},
          {"id":"return","firstBar":25,"lastBar":32,"voiceIds":["lead","bass"]}]
         """);
      Program.Check(JsonNode.DeepEquals(expectedSections, r4["sections"]), "Four eight-bar sections and their active voices");
      var expectedVoices = JsonNode.Parse("""
         [{"id":"lead","role":"melody","channel":1},{"id":"bass","role":"bass","channel":2},{"id":"pad","role":"harmony","channel":3}]
         """);
      Program.Check(JsonNode.DeepEquals(expectedVoices, document4["voices"]) && document4["parts"]!.AsArray().Count == 8,
         "Eight parts, with melody on channel 1, bass on 2 and harmony on 3");

      var diff = await call("music_compare_revisions", new() { ["before"] = document3.DeepClone(), ["after"] = document4.DeepClone() }, false);
      var changes = diff["events"]!.AsArray();
      string[] ids = ["b29.bass.1", "b29.bass.2", "b29.bass.3", "b30.bass.1", "b30.bass.2", "b30.bass.3"];
      Program.Check((string?)diff["documentId"] == "four-section-theme" && (int?)diff["beforeRevision"] == 3 && (int?)diff["afterRevision"] == 4 &&
         diff["documentChanges"]!.AsObject().Count == 0 && changes.Select(e => (string?)e!["eventId"]).SequenceEqual(ids),
         "r3 to r4: exactly six bass IDs in bars 29 and 30, identical document context");
      foreach (var change in changes.OfType<JsonObject>())
      {
         string id = (string)change["eventId"]!;
         bool removed = id is "b29.bass.1" or "b30.bass.1";
         var reference = (removed ? reference3 : reference4)["document"]!["notes"]!.AsArray().Single(n => (string?)n!["id"] == id);
         Program.Check((string?)change["kind"] == (removed ? "removed" : "added") &&
            JsonNode.DeepEquals(reference, change[removed ? "before" : "after"]), "Complete diff event " + id);
      }

      var preview3 = await call("music_preview_midi", new() { ["document"] = document3.DeepClone() }, false);
      var preview4 = await call("music_preview_midi", new() { ["document"] = document4.DeepClone() }, false);
      VerifyPreview(reference3["document"]!, preview3, 3, 26);
      VerifyPreview(reference4["document"]!, preview4, 4, 28);
      var directory = Directory.CreateDirectory(Path.Combine(evidenceDirectory, client));
      foreach (var (name, data) in new[] { ("r3", r3), ("r4", r4), ("confronto", diff), ("anteprima-r3", preview3), ("anteprima-r4", preview4) })
         await File.WriteAllTextAsync(Path.Combine(directory.FullName, name + ".json"), data.ToJsonString());
   }

   /// <summary>Risolve ogni parte e ogni voce della partitura di riferimento e confronta tutti i campi MIDI in ordine assoluto.</summary>
   private static void VerifyPreview(JsonNode reference, JsonNode preview, int revision, int bassNotes)
   {
      var parts = reference["parts"]!.AsArray().ToDictionary(p => (string)p!["id"]!);
      var voices = reference["voices"]!.AsArray().ToDictionary(v => (string)v!["id"]!);
      var expected = reference["notes"]!.AsArray().Select(note =>
      {
         var part = parts[(string)note!["partId"]!]!;
         var voice = voices[(string)part["voiceId"]!]!;
         return new JsonObject
         {
            ["eventId"] = (string)note["id"]!, ["partId"] = (string)part["id"]!, ["voiceId"] = (string)voice["id"]!,
            ["channel"] = (int)voice["channel"]!, ["pitch"] = (int)note["pitch"]!, ["velocity"] = (int)note["velocity"]!,
            ["tick"] = (int)part["startTick"]! + (int)note["offsetTick"]!, ["durationTicks"] = (int)note["durationTicks"]!
         };
      }).OrderBy(n => (int)n["tick"]!).ThenBy(n => (int)n["channel"]!).ThenBy(n => (int)n["pitch"]!)
         .ThenBy(n => (string)n["eventId"]!, StringComparer.Ordinal).ToArray();
      var events = preview["events"]!.AsArray();
      Program.Check((string?)preview["documentId"] == "four-section-theme" && (int?)preview["revision"] == revision &&
         (int?)preview["ticksPerQuarter"] == 480 && JsonNode.DeepEquals(new JsonArray(expected), events),
         $"r{revision}: every ordered MIDI event matches the independent part/voice projection");
      Program.Check(events.Count == 128 + bassNotes + 24 && events.Count(n => (int?)n!["channel"] == 1) == 128 &&
         events.Count(n => (int?)n!["channel"] == 2) == bassNotes && events.Count(n => (int?)n!["channel"] == 3) == 24 &&
         events.Max(n => (int)n!["tick"]! + (int)n["durationTicks"]!) == 61440,
         $"r{revision}: 128 melody, {bassNotes} bass and 24 pad notes, ending at tick 61440");
   }
}
