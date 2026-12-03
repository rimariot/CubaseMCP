// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies the selective Theme B revision of Neon Dreams and the protected material in the full score.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the before/after evidence for the lead revision of bars 25–40 in the 112-bar production.</summary>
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
