// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Collauda le tre modalità di Neon Dreams attraverso il client MCP e rilegge la partitura completa.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Verifica i rapporti delle tre revisioni e il contenuto musicale protetto nelle estensioni.</summary>
internal sealed class ProductionPreviewCheck(string evidenceDirectory)
{
   internal const string Name = "production_preview";

   /// <summary>Ripete il percorso dalle otto battute dell'intro alla rilettura delle 112 battute restituite dal server.</summary>
   internal async Task Verify(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      var directory = Directory.CreateDirectory(Path.Combine(evidenceDirectory, client));
      void Save(string file, JsonNode result) => File.WriteAllText(Path.Combine(directory.FullName, file), result.ToJsonString());

      static JsonObject Request(string mode, string fixture) => new()
      {
         ["mode"] = mode, ["document"] = Program.MusicFixture(fixture), ["blueprint"] = Program.MusicFixture(fixture + "-blueprint")
      };
      static JsonArray Events(JsonNode report) => report["previews"]![0]!["events"]!.AsArray();
      static bool MatchesPrefix(JsonArray original, JsonArray extension, int endTick) =>
         original.SequenceEqual(extension.Where(e => (int)e!["tick"]! < endTick), EqualityComparer<JsonNode?>.Create(JsonNode.DeepEquals));

      var intro = Request("assistant", "neon-dreams-intro");
      var assistant = await call(Name, intro, false);
      Program.Check((string?)assistant["mode"] == "assistant_offline" && Events(assistant).Count == 62 &&
         (int?)assistant["previews"]![0]!["endTickExclusive"] == 15360, client + " previews 8 bars and 62 events in Assistant");
      Save("assistant.json", assistant);

      var proposal = Request("co_composer", "neon-dreams-32-r2");
      proposal["original"] = intro["document"]!.DeepClone();
      var co = await call(Name, proposal, false);
      Program.Check((string?)co["mode"] == "co_composer_offline" && Events(co).Count == 366 &&
         (int?)co["previews"]![0]!["endTickExclusive"] == 61440 && (int?)co["protectedIntro"]!["matchingEvents"] == 62 &&
         MatchesPrefix(Events(assistant), Events(co), 15360), client + " verifies 32 bars and the intact 8-bar intro in Co-Composer");
      Save("co-composer.json", co);

      var autonomous = await call(Name, Request("autonomous_composer", "neon-dreams-32-r2"), false);
      var sections = autonomous["sections"]!.AsArray();
      Program.Check((string?)autonomous["mode"] == "autonomous_composer_offline" &&
         sections.Select(s => ((string)s!["id"]!, (int)s["firstBar"]!, (int)s["lastBar"]!)).SequenceEqual([
            ("intro", 1, 8), ("theme-a", 9, 24), ("theme-b", 25, 40), ("theme-a2", 41, 56), ("theme-b2", 57, 72),
            ("breakdown", 73, 80), ("finale", 81, 104), ("outro", 105, 112)]), client + " composes all eight sections through bar 112");
      var preview = autonomous["previews"]![0]!;
      var prefix = autonomous["protectedPrefix"]!;
      Program.Check(Events(autonomous).Count == 1462 && (int?)preview["endTickExclusive"] == 215040 &&
         Math.Abs((double)preview["plannedDurationMs"]! - 244363.636) < 0.001 &&
         (int?)prefix["revision"] == 2 && (int?)prefix["endTickExclusive"] == 61440 && (int?)prefix["matchingEvents"] == 366 &&
         JsonNode.DeepEquals(prefix["sha256"], proposal["blueprint"]!["musicalDocument"]!["sha256"]) &&
         MatchesPrefix(Events(co), Events(autonomous), 61440), client + " verifies 1462 events and all 366 events of r2 in bars 1-32");
      var blueprint = autonomous["blueprint"]!;
      Program.Check((int?)autonomous["document"]!["revision"] == 3 &&
         (string?)blueprint["musicalDocument"]!["sha256"] == "0C0AD9205DBC6ABB1F27C638800E9CF405C4D815E9436FF1A5F6394CB7E7E642",
         client + " returns the reference r3 score and blueprint");
      Save("autonomous.json", autonomous);

      var readback = await call(Name, new() { ["mode"] = "assistant", ["document"] = autonomous["document"]!.DeepClone(),
         ["blueprint"] = blueprint.DeepClone() }, false);
      Program.Check(JsonNode.DeepEquals(autonomous["previews"], readback["previews"]) &&
         JsonNode.DeepEquals(autonomous["preflight"], readback["preflight"]) &&
         readback["preflight"]!["stages"]!.AsArray().Select(s => (string?)s!["preflightStatus"]).SequenceEqual([
            "validated", "awaiting_authorization", "blocked_by_dependency"]) &&
         JsonNode.DeepEquals(readback["hostEvidence"], JsonNode.Parse("""{"trackRouting":"not_observed","midiPlayback":"not_observed","audio":"not_measured"}""")),
         client + " reads back r3 with identical events, pending recording and explicit host evidence");
   }
}
