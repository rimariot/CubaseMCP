// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-04
// Last-Modified: 2026-12-04
// Verifica via MCP la revisione del tema B sulle partiture r3 e r4 restituite dal server.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Confronta le note e le impronte delle due revisioni di Neon Dreams su STDIO e da Codex.</summary>
internal sealed class ProductionRevisionCheck(string evidenceDirectory)
{
   internal const string Name = "production_revise_theme_b";

   /// <summary>Genera la r3 dal corpus, revisiona il tema B e rilegge la r4 con il piano restituito.</summary>
   internal async Task Verify(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      var directory = Directory.CreateDirectory(Path.Combine(evidenceDirectory, client));
      void Save(string file, JsonNode result) => File.WriteAllText(Path.Combine(directory.FullName, file), result.ToJsonString());

      const string preview = ProductionPreviewCheck.Name;
      var r3 = await call(preview, new() { ["mode"] = "autonomous_composer", ["document"] = Program.MusicFixture("neon-dreams-32-r2"),
         ["blueprint"] = Program.MusicFixture("neon-dreams-32-r2-blueprint") }, false);
      var original = r3["document"]!;
      var r3Plan = r3["blueprint"]!;
      var r4 = await call(Name, new() { ["document"] = original.DeepClone(), ["blueprint"] = r3Plan.DeepClone() }, false);
      var revised = r4["document"]!;
      var r4Plan = r4["blueprint"]!;
      Program.Check((int?)original["revision"] == 3 && (int?)revised["revision"] == 4 &&
         (string?)r4["mode"] == "selective_revision_offline" && JsonNode.DeepEquals(r4["original"], r3Plan["musicalDocument"]) &&
         (string?)r4["original"]!["sha256"] == "0C0AD9205DBC6ABB1F27C638800E9CF405C4D815E9436FF1A5F6394CB7E7E642" &&
         (string?)r4Plan["musicalDocument"]!["sha256"] == "DB6524F7EC04D39F38513620CAFF84128F6AFDD7A9E0FE3E09F67D5F3E3BDA4C",
         client + " returns the reference r4 score and blueprint from the generated r3");

      var comparison = await call("music_compare_revisions", new() { ["before"] = original.DeepClone(), ["after"] = revised.DeepClone() }, false);
      var changes = comparison["events"]!.AsArray();
      Program.Check(JsonNode.DeepEquals(comparison, r4["comparison"]) && (int?)comparison["beforeRevision"] == 3 &&
         (int?)comparison["afterRevision"] == 4 && changes.Count == 48 && changes.All(n => (string?)n!["kind"] == "modified") &&
         changes.Count(n => n!["fields"]!["velocity"] is not null) == 48 && changes.Count(n => n!["fields"]!["pitch"] is not null) == 24,
         client + " independently compares r3 and r4 with 48 velocity changes and 24 pitch changes");

      var readback = await call(preview, new() { ["mode"] = "assistant", ["document"] = revised.DeepClone(), ["blueprint"] = r4Plan.DeepClone() }, false);
      Program.Check(JsonNode.DeepEquals(readback["previews"], r4["previews"]) && JsonNode.DeepEquals(readback["preflight"], r4["preflight"]) &&
         (int?)readback["previews"]![0]!["endTickExclusive"] == 215040 && (string?)readback["preflight"]!["status"] == "awaiting_authorization" &&
         (string?)readback["hostEvidence"]!["midiPlayback"] == "not_observed" && (string?)readback["hostEvidence"]!["audio"] == "not_measured",
         client + " reads back the 112-bar r4 preview with recording pending");
      CheckEvents(r3["previews"]![0]!["events"]!.AsArray(), readback["previews"]![0]!["events"]!.AsArray(), changes, client);
      Save("r3.json", r3);
      Save("r4.json", r4);
      Save("confronto.json", comparison);

      var stale = await call(Name, new() { ["document"] = original.DeepClone(), ["blueprint"] = r4Plan.DeepClone() }, true);
      var repeated = await call(Name, new() { ["document"] = revised.DeepClone(), ["blueprint"] = r4Plan.DeepClone() }, true);
      Program.Check((string?)stale["reason"] == "invalid_arguments" && (string?)stale["message"] == "musical_document_mismatch" &&
         (string?)repeated["reason"] == "invalid_arguments" && (string?)repeated["message"] == "expected_neon_dreams_112_bar_r3",
         client + " rejects a mismatched blueprint and a second revision of r4");
   }

   private static void CheckEvents(JsonArray before, JsonArray after, JsonArray changes, string client)
   {
      var byId = after.ToDictionary(n => (string)n!["eventId"]!);
      var targets = new HashSet<string>(StringComparer.Ordinal);
      int locked = 0, bass = 0;
      foreach (var note in before)
      {
         string id = (string)note!["eventId"]!, voice = (string)note["voiceId"]!;
         int tick = (int)note["tick"]!;
         var expected = note.DeepClone();
         if (voice == "lead" && tick is >= 46080 and < 76800)
         {
            targets.Add(id);
            expected["velocity"] = (int)note["velocity"]! + (tick % 1920 == 0 ? 8 : 4);
            if (tick >= 61440) expected["pitch"] = (int)note["pitch"]! + 12;
         }
         else
         {
            locked++;
            if (voice == "bass") bass++;
         }
         if (!byId.Remove(id, out var actual) || !JsonNode.DeepEquals(expected, actual))
            throw new InvalidDataException($"{client}: unexpected r4 event {id}");
      }
      Program.Check(byId.Count == 0 && before.Count == 1462 && targets.Count == 48 && locked == 1414 && bass == 366 &&
         targets.SetEquals(changes.Select(n => (string)n!["eventId"]!)),
         client + " matches all 1462 events by ID, including 1414 protected events and all 366 bass notes");
   }
}
