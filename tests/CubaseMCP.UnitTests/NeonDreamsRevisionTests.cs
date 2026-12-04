// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-04
// Verifies the selective Theme B revision and the written bass register in successive Neon Dreams scores.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the lead and bass revisions against the preceding 112-bar score.</summary>
public sealed class NeonDreamsRevisionTests
{
   private static (MusicalDocument Score, ProductionBlueprint Plan) FullScore()
   {
      var (source, plan) = ProductionPreviewTests.ReadProduction("neon-dreams-32-r2");
      var r3 = ProductionPreview.CompleteNeonDreams(source, plan, TestContext.Current.CancellationToken);
      return (r3["document"]!.Deserialize(MusicJsonContext.Default.MusicalDocument)!,
         r3["blueprint"]!.Deserialize(BlueprintJsonContext.Default.ProductionBlueprint)!);
   }

   /// <summary>Checks all changed lead notes and all protected notes, including bass and the later Theme B2.</summary>
   [Fact]
   public void OnlyTheLeadInThemeBChanges()
   {
      var token = TestContext.Current.CancellationToken;
      var (original, _) = FullScore();
      var revised = NeonDreamsComposer.ReviseThemeB(original, token);
      Assert.Equal(original with { Revision = 4, Source = revised.Source, Notes = revised.Notes }, revised);
      Assert.Equal(original.Notes.Select(n => n.Id), revised.Notes.Select(n => n.Id));
      var before = DocumentReview.Preview(original, token).Events;
      var after = DocumentReview.Preview(revised, token).Events.ToDictionary(n => n.EventId);
      static bool IsTarget(MidiPreviewNote n) => n.VoiceId == "lead" && n.Tick is >= 46080 and < 76800;
      var targets = before.Where(IsTarget).ToArray();
      Assert.Equal(48, targets.Length);
      Assert.Equal(Enumerable.Range(25, 16), targets.Select(n => n.Tick / 1920 + 1).Distinct());
      Assert.All(targets, n => Assert.Equal(n with { Pitch = n.Pitch + (n.Tick >= 61440 ? 12 : 0),
         Velocity = n.Velocity + (n.Tick % 1920 == 0 ? 8 : 4) }, after[n.EventId]));
      Assert.Equal(366, before.Count(n => n.VoiceId == "bass"));
      var locked = before.Where(n => !IsTarget(n)).ToArray();
      Assert.Equal(1414, locked.Length);
      Assert.All(locked, n => Assert.Equal(n, after[n.EventId]));
   }

   /// <summary>Checks that r5 writes the chosen bass octave directly into every affected note.</summary>
   [Fact]
   public void R5WritesOnlyTheBassOneOctaveHigher()
   {
      var token = TestContext.Current.CancellationToken;
      var (original, _) = FullScore();
      var r4 = NeonDreamsComposer.ReviseThemeB(original, token);
      var (r5, plan) = ProductionPreviewTests.ReadProduction("neon-dreams-112-r5");
      var bassParts = r4.Parts.Where(p => p.VoiceId == "bass").Select(p => p.Id).ToHashSet();
      var expected = r4 with
      {
         Revision = 5, Source = r5.Source,
         Notes = [.. r4.Notes.Select(n => bassParts.Contains(n.PartId) ? n with { Pitch = n.Pitch + 12 } : n)]
      };
      Assert.Equal(expected.Notes.AsEnumerable(), r5.Notes.AsEnumerable());
      Assert.Equal(BlueprintDocument.From(expected), BlueprintDocument.From(r5));
      var report = ProductionPreview.Create(r5, plan, token: token);
      var preview = Assert.Single(report["previews"]!.AsArray())!;
      var events = preview["events"]!.Deserialize(MusicJsonContext.Default.MidiPreviewNoteArray)!;
      var bass = events.Where(n => n.VoiceId == "bass").ToArray();
      Assert.Equal(366, bass.Length);
      Assert.Equal(1096, events.Length - bass.Length);
      Assert.Equal((48, 69), (bass.Min(n => n.Pitch), bass.Max(n => n.Pitch)));
      Assert.Equal(new[] { 57, 57, 53, 53, 48, 48, 55, 55 }, bass.Take(8).Select(n => n.Pitch));
   }

   /// <summary>Checks the motif, harmonic turning point, cadence and all protected r5 notes.</summary>
   [Fact]
   public void R6RewritesOnlyLeadAndPadInTheFirstEightBarsOfThemeB()
   {
      var token = TestContext.Current.CancellationToken;
      var (r5, _) = ProductionPreviewTests.ReadProduction("neon-dreams-112-r5");
      var (r6, plan) = ProductionPreviewTests.ReadProduction("neon-dreams-112-r6");
      Assert.Equal(BlueprintDocument.From(r5 with { Revision = 6, Source = r6.Source, Notes = r6.Notes }), BlueprintDocument.From(r6));
      var preview = Assert.Single(ProductionPreview.Create(r6, plan, token: token)["previews"]!.AsArray())!;
      var events = preview["events"]!.Deserialize(MusicJsonContext.Default.MidiPreviewNoteArray)!;
      var after = events.ToDictionary(n => n.EventId);
      var before = DocumentReview.Preview(r5, token).Events;
      Assert.Equal(before.Length, after.Count);
      var protectedCount = 0;
      foreach (var note in before)
      {
         var revised = after[note.EventId];
         if (note.Tick is >= 46080 and < 61440 && note.VoiceId is "lead" or "pad")
         {
            Assert.Equal(note.PartId, revised.PartId);
            Assert.Equal(note.Channel, revised.Channel);
            Assert.InRange(revised.Tick, 46080, 61439);
            Assert.True(revised.Tick + revised.DurationTicks <= 61440);
         }
         else
         {
            Assert.Equal(note, revised);
            protectedCount++;
         }
      }
      Assert.Equal(1414, protectedCount);
      var changed = before.Where(note => note != after[note.EventId]).ToArray();
      Assert.Equal(24, changed.Count(n => n.VoiceId == "lead"));
      Assert.Equal(19, changed.Count(n => n.VoiceId == "pad"));
      Assert.Equal(366, events.Count(n => n.VoiceId == "bass"));
      var lead = events.Where(n => n.PartId == "theme-b.lead").ToArray();
      Assert.Equal(24, lead.Length);
      Assert.Equal(new[] { 76, 81, 79 }, lead.Take(3).Select(n => n.Pitch));
      Assert.Equal(new[] { 76, 81, 79 }, lead.Skip(12).Take(3).Select(n => n.Pitch));
      Assert.Equal(46080 + 4 * 1920 + 240, lead[12].Tick);
      Assert.Equal(new[] { 84, 83, 81 }, lead.TakeLast(3).Select(n => n.Pitch));
      var pad = events.Where(n => n.PartId == "theme-b.pad").ToArray();
      Assert.Equal(24, pad.Length);
      Assert.Equal(new[] { 56, 62, 65 }, pad.Where(n => n.Tick == 46080 + 3 * 1920).Select(n => n.Pitch).Order());
      Assert.Equal(new[] { 60, 64, 71 }, pad.TakeLast(3).Select(n => n.Pitch).Order());
   }

   /// <summary>Revalidates the delivered score and plan, the note-level diff and the absence of live evidence.</summary>
   [Fact]
   public void ReportCanBeReplayedAndComparedWithR3()
   {
      var token = TestContext.Current.CancellationToken;
      var (original, plan) = FullScore();
      var report = ProductionPreview.ReviseNeonDreams(original, plan, token);
      var revised = report["document"]!.Deserialize(MusicJsonContext.Default.MusicalDocument)!;
      var revisedPlan = report["blueprint"]!.Deserialize(BlueprintJsonContext.Default.ProductionBlueprint)!;
      var replay = ProductionPreview.Create(revised, revisedPlan, token: token);
      Assert.Equal("selective_revision_offline", (string?)report["mode"]);
      Assert.Equal("0C0AD9205DBC6ABB1F27C638800E9CF405C4D815E9436FF1A5F6394CB7E7E642", (string?)report["original"]!["sha256"]);
      Assert.Equal(BlueprintDocument.From(revised), revisedPlan.MusicalDocument);
      Assert.True(JsonNode.DeepEquals(report["preflight"], replay["preflight"]));
      Assert.True(JsonNode.DeepEquals(report["previews"], replay["previews"]));
      Assert.True(JsonNode.DeepEquals(report["comparison"], DocumentReview.Compare(original, revised, token)));
      var changes = report["comparison"]!["events"]!.AsArray();
      Assert.Equal(48, changes.Count);
      Assert.All(changes, c => Assert.Equal("modified", (string?)c!["kind"]));
      Assert.Equal(24, changes.Count(c => c!["fields"]!["pitch"] is not null));
      Assert.Equal("awaiting_authorization", (string?)replay["preflight"]!["status"]);
      Assert.Equal("not_observed", (string?)report["hostEvidence"]!["midiPlayback"]);
      Assert.Equal("not_measured", (string?)report["hostEvidence"]!["audio"]);
      Assert.True(JsonNode.DeepEquals(report, ProductionPreview.ReviseNeonDreams(original, plan, token)));
      Assert.Equal("expected_neon_dreams_112_bar_r3", Assert.Throws<ArgumentException>(() =>
         ProductionPreview.ReviseNeonDreams(revised, revisedPlan, token)).Message);
   }

   /// <summary>Rejects a stale blueprint even when the changed note falls outside the target section.</summary>
   [Fact]
   public void StaleBlueprintIsRejectedBeforeRevision()
   {
      var (score, plan) = FullScore();
      var changed = score with { Notes = score.Notes.SetItem(0, score.Notes[0] with { Velocity = 1 }) };
      Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() =>
         ProductionPreview.ReviseNeonDreams(changed, plan, TestContext.Current.CancellationToken)).Message);
   }

   /// <summary>Rejects a missing lead phrase and a phrase that extends into a protected bar.</summary>
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void BothLeadPhrasesMustLieInsideThemeB(bool silent)
   {
      var (score, _) = FullScore();
      const string id = "theme-b.33.lead";
      var changed = silent ? score with { Notes = [.. score.Notes.Where(n => n.PartId != id)] }
         : score with { Parts = [.. score.Parts.Select(p => p.Id == id ? p with { EndTick = 76801 } : p)] };
      Assert.Equal("expected_theme_b_lead_parts", Assert.Throws<ArgumentException>(() =>
         NeonDreamsComposer.ReviseThemeB(changed, TestContext.Current.CancellationToken)).Message);
   }
}
