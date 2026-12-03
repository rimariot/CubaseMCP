// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Ripete il workflow creativo da brief a rubrica attraverso STDIO e il client MCP di Codex.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Riutilizza i risultati MCP delle chiamate precedenti per verificare le due partiture di Curva in Re.</summary>
internal sealed class CreativeWorkflowCheck(string evidenceDirectory)
{
   internal const string Compose = "music_harmonize_brief", Revise = "music_revise_harmony", Compare = "music_compare_harmonizations";
   internal static readonly string[] Names = [Compose, Revise, Compare];

   /// <summary>Verifica la creazione, la modifica della battuta 2 e la rubrica sulle revisioni prodotte dal server.</summary>
   internal async Task Verify(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      var directory = Directory.CreateDirectory(Path.Combine(evidenceDirectory, client));
      void Save(string file, JsonNode result) => File.WriteAllText(Path.Combine(directory.FullName, file), result.ToJsonString());

      var proposals = await call(Compose, new() { ["melody"] = Program.MusicFixture("curva-in-re-brief"),
         ["harmony"] = Program.MusicFixture("curva-in-re-harmony") }, false);
      var originals = proposals["alternatives"]!.AsArray();
      Program.Check(originals.Select(p => (string?)p!["id"]).SequenceEqual(["tonica", "aperta"]) &&
         originals.All(p => (int?)p!["document"]!["revision"] == 1 && p["document"]!["notes"]!.AsArray().Count == 28),
         client + " generates the two r1 scores of 28 notes");
      Save("proposte-r1.json", proposals);

      var edit = Program.MusicFixture("curva-in-re-harmony-edit");
      var revised = await call(Revise, new() { ["proposals"] = proposals.DeepClone(), ["edit"] = edit.DeepClone() }, false);
      var alternatives = revised["alternatives"]!.AsArray();
      var open = alternatives[1]!;
      Program.Check(JsonNode.DeepEquals(originals[0], alternatives[0]) && JsonNode.DeepEquals(proposals["melody"], revised["melody"]) &&
         (string?)open["document"]!["documentId"] == "curva-in-re.aperta" && (int?)open["document"]!["revision"] == 2,
         client + " revises aperta to r2 and preserves tonica r1 and the common melody");
      Save("proposte-r2.json", revised);

      var diff = await call("music_compare_revisions", new() { ["before"] = originals[1]!["document"]!.DeepClone(),
         ["after"] = open["document"]!.DeepClone() }, false);
      var changes = diff["events"]!.AsArray();
      Program.Check(diff["documentChanges"]!.AsObject().Count == 0 &&
         changes.Select(e => (string?)e!["eventId"]).SequenceEqual(["bar2.harmony.n1", "bar2.harmony.n2", "bar2.harmony.n3"]) &&
         changes.All(e => (string?)e!["kind"] == "modified" && e["fields"]!.AsObject().Count == 1) &&
         changes.Select(e => (int?)e!["fields"]!["pitch"]!["before"]).SequenceEqual([43, 47, 50]) &&
         changes.Select(e => (int?)e!["fields"]!["pitch"]!["after"]).SequenceEqual([48, 52, 55]),
         client + " changes only the three pitches from G major to C major in bar 2");
      var rejected = await call(Revise, new() { ["proposals"] = revised.DeepClone(), ["edit"] = edit.DeepClone() }, true);
      Program.Check((string?)rejected["reason"] == "invalid_arguments" && ((string?)rejected["message"])?.Contains("revision 2") == true,
         client + " rejects the stale edit for revision 1");

      var rubric = await call(Compare, new() { ["proposals"] = revised.DeepClone() }, false);
      Program.Check((string?)rubric["musicalPreference"] == "requires_listening" && (string?)rubric["melodyDocumentId"] == "curva-in-re" &&
         (int?)rubric["referenceMelodyNotes"] == 16 && rubric["alternatives"]!.AsArray().Count == 2,
         client + " leaves musical preference to listening");
      foreach (var (index, id, revision, covered, percent, motion, maxLeap, degrees) in new[]
      {
         (0, "tonica", 1, 4680, 81.25m, 12, 2, new[] { 1, 2, 1, 1 }),
         (1, "aperta", 2, 2520, 43.75m, 48, 7, new[] { 3, 7, 3, 4 })
      })
      {
         var row = rubric["alternatives"]![index]!;
         Program.Check((string?)row["documentId"] == "curva-in-re." + id && (int?)row["revision"] == revision &&
            (bool?)row["melodyPreserved"] == true && (int?)row["matchingMelodyNotes"] == 16 && (int?)row["melodyNotes"] == 16 &&
            (int?)row["chordToneTicks"] == covered && (int?)row["melodyTicks"] == 5760 && (decimal?)row["chordTonePercent"] == percent &&
            (int?)row["totalMotionSemitones"] == motion && (int?)row["largestLeapSemitones"] == maxLeap &&
            (bool?)row["withinRegister"] == true && (bool?)row["degreesInPalette"] == true && (bool?)row["finalDegreeMatches"] == true &&
            row["bars"]!.AsArray().Select(b => (int)b!["degree"]!).SequenceEqual(degrees),
            $"{client} {id} r{revision}: {covered}/5760 chord-tone ticks and {motion} semitones of motion");
      }
      Save("rubrica.json", rubric);
   }
}
