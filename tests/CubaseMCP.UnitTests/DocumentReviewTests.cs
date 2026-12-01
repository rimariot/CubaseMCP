// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Checks ID-based revision differences and absolute MIDI ordering for overlapping voices and parts.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Tests the two projections independently of the transport and array order.</summary>
public sealed class DocumentReviewTests
{
   private static MusicalDocument Score() => new(1, "score", 1, "Test", 480, [new(0, 120)], [new(0, 4, 4)], [],
      [new("top", "melody", 2), new("low", "bass", 1)], [new("a", "top", 480, 1440), new("b", "low", 0, 1440)],
      [new("z", "a", 0, 120, 67, 82), new("a", "a", 0, 60, 67, 72), new("m", "b", 480, 200, 60, 90),
       new("early", "b", 0, 960, 48, 65), new("f", "a", 0, 240, 65, 75)]);

   /// <summary>Resolves simultaneous notes across channels with a stable tie break down to the event ID.</summary>
   [Fact]
   public void PreviewPreservesEveryVoiceAndAbsoluteAttack()
   {
      var score = Score();
      var preview = DocumentReview.Preview(score, TestContext.Current.CancellationToken);
      Assert.Equal(new[] { "early", "m", "f", "a", "z" }, preview.Events.Select(n => n.EventId));
      Assert.Equal(new MidiPreviewNote("early", "b", "low", 1, 48, 65, 0, 960), preview.Events[0]);
      Assert.Equal(new MidiPreviewNote("a", "a", "top", 2, 67, 72, 480, 60), preview.Events[3]);
      Assert.Equal(preview.Events, DocumentReview.Preview(score with { Notes = [.. score.Notes.Reverse()] }, TestContext.Current.CancellationToken).Events);
   }

   /// <summary>Separates field edits, insertion, deletion and context from simple reordering of identified entities.</summary>
   [Fact]
   public void ComparisonResolvesIdsAndTracksContext()
   {
      var first = Score();
      var second = first with { Revision = 2, Notes = [.. first.Notes.Reverse()], Parts = [.. first.Parts.Reverse()], Voices = [.. first.Voices.Reverse()] };
      var same = DocumentReview.Compare(first, second, TestContext.Current.CancellationToken);
      Assert.Empty(same["events"]!.AsArray());
      Assert.Empty(same["documentChanges"]!.AsObject());
      var changed = second with { TempoMap = [new(0, 96)], Notes = [.. first.Notes[1..], new("added", "b", 0, 120, 64, 80)] };
      changed = changed with { Notes = changed.Notes.SetItem(0, changed.Notes[0] with { Velocity = 99 }) };
      var report = DocumentReview.Compare(first, changed, TestContext.Current.CancellationToken);
      Assert.Equal("tempoMap", Assert.Single(report["documentChanges"]!.AsObject()).Key);
      var events = report["events"]!.AsArray();
      Assert.Equal(new[] { "a", "added", "z" }, events.Select(e => (string?)e!["eventId"]));
      Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"velocity":{"before":72,"after":99}}"""), events[0]!["fields"]));
      Assert.Equal("added", (string?)events[1]!["kind"]);
      Assert.Equal(64, (int?)events[1]!["after"]!["pitch"]);
      Assert.Equal("removed", (string?)events[2]!["kind"]);
      Assert.Equal(67, (int?)events[2]!["before"]!["pitch"]);
      Assert.Throws<ArgumentException>(() => DocumentReview.Compare(changed, first, TestContext.Current.CancellationToken));
      Assert.Throws<ArgumentException>(() => DocumentReview.Compare(first, changed with { DocumentId = "other" }, TestContext.Current.CancellationToken));
   }
}
