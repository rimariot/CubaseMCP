// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies the eight-section Autonomous Composer score against the archived 32-bar revision of Neon Dreams.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the full musical form, preservation of r2 and the repeatable offline delivery.</summary>
public sealed class NeonDreamsComposerTests
{
   private static (MusicalDocument Score, ProductionBlueprint Plan) R2() =>
      ProductionPreviewTests.ReadProduction("neon-dreams-32-r2");

   /// <summary>Matches every original score field and projected MIDI event through the end of bar 32.</summary>
   [Fact]
   public void PreservesTheArchivedFirstThirtyTwoBars()
   {
      var (original, plan) = R2();
      Assert.Equal("479461D92EE0956CC3266D7F5FA3D5C481B19924FD6A4026D16DF04FDE2445AF", plan.MusicalDocument.Sha256);
      var report = ProductionPreview.CompleteNeonDreams(original, plan, token: TestContext.Current.CancellationToken);
      var score = report["document"]!.Deserialize(MusicJsonContext.Default.MusicalDocument)!;
      Assert.Equal((original.DocumentId, 3, original.TicksPerQuarter), (score.DocumentId, score.Revision, score.TicksPerQuarter));
      var prefix = score.Parts.Where(p => p.StartTick < 61440).ToArray();
      Assert.Equal(10, prefix.Length);
      Assert.Equal(original.Parts.ToArray(), prefix);
      var partIds = prefix.Select(p => p.Id).ToHashSet();
      Assert.Equal(original.Notes.ToArray(), score.Notes.Where(n => partIds.Contains(n.PartId)));
      Assert.Equal(original.Voices.ToArray(), score.Voices.ToArray());
      Assert.Equal(original.TempoMap.ToArray(), score.TempoMap.ToArray());
      Assert.Equal(original.MeterMap.ToArray(), score.MeterMap.ToArray());
      Assert.Equal(original.KeyMap.ToArray(), score.KeyMap.ToArray());
      var before = DocumentReview.Preview(original, TestContext.Current.CancellationToken).Events;
      var events = DocumentReview.Preview(score, TestContext.Current.CancellationToken).Events;
      Assert.Equal(366, before.Length);
      Assert.Equal(before, events.Where(n => n.Tick < 61440));
      Assert.Equal(61440, events[before.Length].Tick);
      var locked = report["protectedPrefix"]!;
      Assert.Equal(plan.MusicalDocument.Sha256, (string?)locked["sha256"]);
      Assert.Equal((2, 0, 61440, 366), ((int)locked["revision"]!, (int)locked["startTick"]!,
         (int)locked["endTickExclusive"]!, (int)locked["matchingEvents"]!));
   }

   /// <summary>Verifies each section in order against actual sounding events, active voices and occupied bars.</summary>
   [Theory]
   [InlineData(0, "intro", 1, 8, 62, "pad,bass,lead")]
   [InlineData(1, "theme-a", 9, 24, 232, "pad,bass,lead,arp")]
   [InlineData(2, "theme-b", 25, 40, 144, "pad,bass,lead")]
   [InlineData(3, "theme-a2", 41, 56, 232, "pad,bass,lead,arp")]
   [InlineData(4, "theme-b2", 57, 72, 272, "pad,bass,lead,arp")]
   [InlineData(5, "breakdown", 73, 80, 40, "pad,bass")]
   [InlineData(6, "finale", 81, 104, 426, "pad,bass,lead,arp")]
   [InlineData(7, "outro", 105, 112, 54, "pad,bass,lead")]
   public void EightSectionsCoverTheScore(int index, string id, int first, int last, int count, string voiceList)
   {
      var (score, sections) = NeonDreamsComposer.Compose(R2().Score, TestContext.Current.CancellationToken);
      Assert.Equal(8, sections.Length);
      var section = sections[index];
      Assert.Equal((id, first, last), (section.Id, section.FirstBar, section.LastBar));
      string[] voices = voiceList.Split(',');
      Assert.Equal(voices, section.VoiceIds.ToArray());
      int start = (first - 1) * 1920, end = last * 1920;
      var notes = DocumentReview.Preview(score, TestContext.Current.CancellationToken).Events.Where(n => n.Tick >= start && n.Tick < end).ToArray();
      Assert.Equal(count, notes.Length);
      Assert.Equal(Enumerable.Range(first, last - first + 1), notes.Select(n => n.Tick / 1920 + 1).Distinct());
      Assert.Equal(voices.Order(), notes.Select(n => n.VoiceId).Distinct().Order());
      Assert.All(notes, note =>
      {
         Assert.StartsWith(id + ".", note.PartId);
         Assert.InRange(note.Tick + note.DurationTicks, start + 1, end);
      });
   }

   /// <summary>Checks the lower answer, brighter development, reduced breakdown and final sustained A minor triad.</summary>
   [Fact]
   public void DevelopsTheThemesAndResolvesTheOutro()
   {
      var (score, _) = NeonDreamsComposer.Compose(R2().Score, TestContext.Current.CancellationToken);
      var bars = DocumentReview.Preview(score, TestContext.Current.CancellationToken).Events.ToLookup(n => (n.Tick / 1920 + 1, n.VoiceId));
      Assert.Equal(bars[(29, "lead")].Select(n => n.Pitch - 12), bars[(33, "lead")].Select(n => n.Pitch));
      Assert.Equal(bars[(29, "lead")].Select(n => n.Pitch + 12), bars[(65, "lead")].Select(n => n.Pitch));
      Assert.Equal(new[] { 69, 72, 77, 72, 69, 77, 72, 77 }, bars[(57, "arp")].Select(n => n.Pitch));
      Assert.Empty(bars[(73, "bass")]);
      Assert.NotEmpty(bars[(77, "bass")]);
      Assert.Equal(bars[(25, "lead")].Select(n => n.Pitch + 12), bars[(89, "lead")].Select(n => n.Pitch));
      Assert.Equal(new[] { 57, 60, 64 }, bars[(112, "pad")].Select(n => n.Pitch));
      Assert.All(bars[(112, "pad")], n => Assert.Equal((48, 215040), (n.Velocity, n.Tick + n.DurationTicks)));
   }

   /// <summary>Checks reproducibility, the exported blueprint, duration and the distinction from a physical take.</summary>
   [Fact]
   public void DeliversTheCompleteOfflineScoreAndBlueprint()
   {
      var (original, originalPlan) = R2();
      var report = ProductionPreview.CompleteNeonDreams(original, originalPlan, token: TestContext.Current.CancellationToken);
      Assert.Equal("autonomous_composer_offline", (string?)report["mode"]);
      Assert.Equal(8, report["sections"]!.AsArray().Count);
      var score = report["document"]!.Deserialize(MusicJsonContext.Default.MusicalDocument)!;
      var plan = report["blueprint"]!.Deserialize(BlueprintJsonContext.Default.ProductionBlueprint)!;
      Assert.True(JsonNode.DeepEquals(plan.Preflight(score), report["preflight"]));
      var stages = report["preflight"]!["stages"]!.AsArray();
      Assert.Equal(new[] { "validated", "awaiting_authorization", "blocked_by_dependency" }, stages.Select(s => (string?)s!["preflightStatus"]));
      var preview = Assert.Single(report["previews"]!.AsArray())!;
      var events = preview["events"]!.Deserialize(MusicJsonContext.Default.MidiPreviewNoteArray)!;
      Assert.Equal(DocumentReview.Preview(score, TestContext.Current.CancellationToken).Events, events);
      Assert.Equal(1462, events.Length);
      Assert.Equal((0, 215040), ((int)preview["startTick"]!, (int)preview["endTickExclusive"]!));
      Assert.Equal(448 * 60_000.0 / 110, (double)preview["plannedDurationMs"]!, 8);
      Assert.Equal("not_observed", (string?)report["hostEvidence"]!["midiPlayback"]);
      Assert.Equal("not_measured", (string?)report["hostEvidence"]!["audio"]);
      Assert.Equal(report.ToJsonString(), ProductionPreview.CompleteNeonDreams(original, originalPlan, token: TestContext.Current.CancellationToken).ToJsonString());
   }

   /// <summary>Rejects a changed last note in r2 and a valid blueprint for the earlier eight-bar revision.</summary>
   [Fact]
   public void RequiresThePinnedThirtyTwoBarSource()
   {
      var (original, plan) = R2();
      var changed = original with { Notes = original.Notes.SetItem(original.Notes.Length - 1, original.Notes[^1] with { Velocity = 1 }) };
      Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() => ProductionPreview.CompleteNeonDreams(changed, plan, token: TestContext.Current.CancellationToken)).Message);
      var (intro, introPlan) = ProductionPreviewTests.ReadProduction("neon-dreams-intro");
      Assert.Equal("expected_neon_dreams_32_bar_r2", Assert.Throws<ArgumentException>(() => ProductionPreview.CompleteNeonDreams(intro, introPlan, token: TestContext.Current.CancellationToken)).Message);
   }
}
