// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies the eight-bar Synthwave production preview against the score and its offline limits.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the Assistant preview, document binding, stage boundaries and absent host observations.</summary>
public sealed class ProductionPreviewTests
{
   private static (MusicalDocument Score, ProductionBlueprint Plan) Intro()
   {
      var assembly = typeof(ProductionPreviewTests).Assembly;
      using var score = assembly.GetManifestResourceStream("Music.neon-dreams-intro.json")!;
      using var plan = assembly.GetManifestResourceStream("Music.neon-dreams-intro-blueprint.json")!;
      return (MusicalDocument.Read(score), JsonSerializer.Deserialize(plan, BlueprintJsonContext.Default.ProductionBlueprint)!);
   }

   private static MidiPreviewNote[] Events(JsonNode preview) =>
      preview["events"]!.Deserialize(MusicJsonContext.Default.MidiPreviewNoteArray)!;

   /// <summary>Checks the two chord cycles, independent voices, lead entrance and planned duration.</summary>
   [Fact]
   public void ProjectsEightBarsOfNeonDreams()
   {
      var (score, plan) = Intro();
      var report = ProductionPreview.Create(score, plan);
      Assert.Equal(110m, (decimal)report["tempoMap"]![0]!["bpm"]!);
      Assert.Equal((4, 4), ((int)report["meterMap"]![0]!["numerator"]!, (int)report["meterMap"]![0]!["denominator"]!));
      Assert.Equal(("A", "natural_minor"), ((string?)report["keyMap"]![0]!["tonic"], (string?)report["keyMap"]![0]!["mode"]));
      var preview = Assert.Single(report["previews"]!.AsArray())!;
      Assert.Equal(("preview", 0, 15360), ((string?)preview["stageId"], (int)preview["startTick"]!, (int)preview["endTickExclusive"]!));
      Assert.Equal(32 * 60_000.0 / 110, (double)preview["plannedDurationMs"]!, 8);
      var events = Events(preview);
      Assert.Equal(62, events.Length);
      Assert.Equal(62, events.DistinctBy(note => note.EventId).Count());
      Assert.All(events, note => Assert.InRange(note.Tick + note.DurationTicks, 1, 15360));
      var voices = events.ToLookup(note => (note.VoiceId, note.Channel));
      Assert.Equal((24, 24, 14), (voices[("pad", 1)].Count(), voices[("bass", 2)].Count(), voices[("lead", 3)].Count()));
      Assert.Equal(7920, voices[("lead", 3)].First().Tick);
      int[][] chords = [[57, 60, 64], [57, 60, 65], [55, 60, 64], [55, 59, 62]];
      for (int bar = 0; bar < 8; bar++)
         Assert.Equal(chords[bar % 4], voices[("pad", 1)].Where(note => note.Tick == bar * 1920).Select(note => note.Pitch));
      Assert.Equal(report.ToJsonString(), ProductionPreview.Create(score, plan).ToJsonString());
   }

   /// <summary>Separates the symbolic result from both recording consent and observations in Artist.</summary>
   [Fact]
   public void ReportsRecordingAndReadbackAsPending()
   {
      var (score, plan) = Intro();
      var report = ProductionPreview.Create(score, plan);
      Assert.Equal("assistant_offline", (string?)report["mode"]);
      Assert.Equal("awaiting_authorization", (string?)report["preflight"]!["status"]);
      var stages = report["preflight"]!["stages"]!.AsArray();
      Assert.Equal(new[] { "validated", "awaiting_authorization", "blocked_by_dependency" }, stages.Select(stage => (string?)stage!["preflightStatus"]));
      Assert.Equal("record", (string?)Assert.Single(stages[2]!["blockedBy"]!.AsArray()));
      Assert.Equal("not_observed", (string?)report["hostEvidence"]!["trackRouting"]);
      Assert.Equal("not_observed", (string?)report["hostEvidence"]!["midiPlayback"]);
      Assert.Equal("not_measured", (string?)report["hostEvidence"]!["audio"]);
   }

   /// <summary>Resolves each preview independently, including silent time before the lead enters.</summary>
   [Fact]
   public void LimitsEachPreviewToItsOwnParts()
   {
      var (score, plan) = Intro();
      var lead = plan.Stages[0] with { Id = "lead-only", PartIds = ["intro.lead"], ExpectedNotes = 14 };
      var report = ProductionPreview.Create(score, plan with { Stages = [.. plan.Stages, lead] });
      var previews = report["previews"]!.AsArray();
      Assert.Equal(2, previews.Count);
      var scoped = Assert.Single(previews, preview => (string?)preview!["stageId"] == lead.Id)!;
      Assert.Equal((7680, 15360), ((int)scoped["startTick"]!, (int)scoped["endTickExclusive"]!));
      Assert.Equal(16 * 60_000.0 / 110, (double)scoped["plannedDurationMs"]!, 8);
      var events = Events(scoped);
      Assert.Equal(14, events.Length);
      Assert.All(events, note => Assert.Equal(("intro.lead", 3), (note.PartId, note.Channel)));
   }

   /// <summary>A preview depending on the unapproved recording produces no events.</summary>
   [Fact]
   public void OmitsPreviewBlockedByRecording()
   {
      var (score, plan) = Intro();
      var later = plan.Stages[0] with { Id = "after-record", DependsOn = ["record"] };
      var report = ProductionPreview.Create(score, plan with { Stages = [.. plan.Stages, later] });
      Assert.Equal("preview", (string?)Assert.Single(report["previews"]!.AsArray())!["stageId"]);
      var blocked = Assert.Single(report["preflight"]!["stages"]!.AsArray(), stage => (string?)stage!["id"] == later.Id);
      Assert.Equal("blocked_by_dependency", (string?)blocked!["preflightStatus"]);
   }

   /// <summary>Rejects changed score data before reporting a preview for an approved document identity.</summary>
   [Fact]
   public void RejectsChangedScoreWithSameIdAndRevision()
   {
      var (score, plan) = Intro();
      var changed = score with { Notes = score.Notes.SetItem(0, score.Notes[0] with { Pitch = 58 }) };
      Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() => ProductionPreview.Create(changed, plan)).Message);
   }
}
