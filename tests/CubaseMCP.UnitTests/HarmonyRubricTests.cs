// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies the technical comparison of the two scored harmonizations independently of listening preferences.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks score-derived evidence, constraints and the explicit deferral of musical preference to listening.</summary>
public sealed class HarmonyRubricTests
{
   /// <summary>Compares both revisions against hand-counted durations, registers, scale degrees and voice motion.</summary>
   [Theory]
   [InlineData("tonica", 1, new[] { 1, 2, 1, 1 }, new[] { 1200, 1080, 1200, 1200 }, 4680, 81.25, 38, 47, 17, 12, 2, 2)]
   [InlineData("aperta", 2, new[] { 3, 7, 3, 4 }, new[] { 720, 600, 720, 480 }, 2520, 43.75, 41, 55, 9, 48, 7, 3)]
   public void MeasuresBothCurvaInReScores(string id, int revision, int[] degrees, int[] coveredByBar, int covered, double percent,
      int low, int high, int gap, int motion, int leap, int distinct)
   {
      var token = TestContext.Current.CancellationToken;
      var report = HarmonyRubric.Compare(BriefHarmonizerTests.RevisedCurvaInRe(token), token);
      Assert.Equal(("D", "dorian"), (report.Tonic, report.Mode));
      Assert.Equal(("curva-in-re", 1, 16, 36, 55), (report.MelodyDocumentId, report.MelodyRevision, report.ReferenceMelodyNotes,
         report.MinPitch, report.MaxPitch));
      var row = Assert.Single(report.Alternatives, p => p.Id == id);
      Assert.Equal(("curva-in-re." + id, revision), (row.DocumentId, row.Revision));
      Assert.True(row.MelodyPreserved);
      Assert.Equal((16, 16), (row.MatchingMelodyNotes, row.MelodyNotes));
      Assert.True(row.WithinRegister && row.DegreesInPalette && row.FinalDegreeMatches);
      Assert.Equal(degrees[^1], row.RequiredFinalDegree);
      Assert.Equal(degrees, row.Bars.Select(b => b.Degree));
      Assert.Equal(coveredByBar.Select(i => (long)i), row.Bars.Select(b => b.ChordToneTicks));
      Assert.All(row.Bars, b => Assert.Equal(1440L, b.MelodyTicks));
      Assert.Equal(((long)covered, 5760L, (decimal)percent), (row.ChordToneTicks, row.MelodyTicks, row.ChordTonePercent));
      Assert.Equal((low, high, gap), (row.LowestPitch, row.HighestPitch, row.MinimumMelodyGapSemitones));
      Assert.Equal(((long)motion, leap, distinct), (row.TotalMotionSemitones, row.LargestLeapSemitones, row.DistinctDegrees));
   }

   /// <summary>Changing the second bar's actual pitches changes the inferred chord even when the saved explanation stays stale.</summary>
   [Fact]
   public void RecomputesFromSoundingNotesInsteadOfCachedBarEvidence()
   {
      var token = TestContext.Current.CancellationToken;
      var source = BriefHarmonizerTests.RevisedCurvaInRe(token);
      var open = source.Alternatives[1];
      var notes = open.Document.Notes.Select(n => n.PartId == "bar2.harmony" ? n with { Pitch = n.Pitch - 5 } : n);
      var edited = open with { Document = open.Document with { Notes = [.. notes] } };
      var row = HarmonyRubric.Compare(source with { Alternatives = source.Alternatives.SetItem(1, edited) }, token).Alternatives[1];
      Assert.Equal(7, open.Bars[1].Degree);
      Assert.Equal((4, "G", "Major"), (row.Bars[1].Degree, row.Bars[1].Root, row.Bars[1].Quality));
      Assert.Equal(new[] { "bar2.n3", "bar2.n4" }, row.Bars[1].ChordToneEventIds);
      Assert.Equal((600L, 18L), (row.Bars[1].ChordToneTicks, row.TotalMotionSemitones));
   }

   /// <summary>Verifies that melodic identity and brief constraints can fail independently of harmonic coverage.</summary>
   [Fact]
   public void ReportsChangedMelodyAndBreachedConstraints()
   {
      var token = TestContext.Current.CancellationToken;
      var source = BriefHarmonizerTests.RevisedCurvaInRe(token);
      var open = source.Alternatives[1];
      var notes = open.Document.Notes.Select(n => n.Id == "bar2.n1" ? n with { Velocity = 1 } : n);
      var edited = open with { Document = open.Document with { Notes = [.. notes] } };
      var brief = source.Harmony;
      var tightened = brief with { MaxPitch = 54, Alternatives = brief.Alternatives.SetItem(1,
         brief.Alternatives[1] with { Degrees = [3, 7], FinalDegree = 7 }) };
      var row = HarmonyRubric.Compare(source with { Harmony = tightened, Alternatives = source.Alternatives.SetItem(1, edited) }, token).Alternatives[1];
      Assert.Equal(15, row.MatchingMelodyNotes);
      Assert.False(row.MelodyPreserved);
      Assert.False(row.WithinRegister);
      Assert.False(row.DegreesInPalette);
      Assert.False(row.FinalDegreeMatches);
      Assert.Equal(43.75m, row.ChordTonePercent);
   }

   /// <summary>Preserves the input order and repeats the same report while leaving preference to the musician.</summary>
   [Fact]
   public void DoesNotRankTheAlternatives()
   {
      var token = TestContext.Current.CancellationToken;
      var source = BriefHarmonizerTests.RevisedCurvaInRe(token);
      var type = MusicJsonContext.Default.HarmonyRubricReport;
      var first = HarmonyRubric.Compare(source, token);
      Assert.Equal(JsonSerializer.Serialize(first, type), JsonSerializer.Serialize(HarmonyRubric.Compare(source, token), type));
      Assert.Equal("requires_listening", first.MusicalPreference);
      var reversed = HarmonyRubric.Compare(source with { Alternatives = [.. source.Alternatives.Reverse()] }, token);
      Assert.Equal(new[] { "aperta", "tonica" }, reversed.Alternatives.Select(a => a.Id));
      Assert.Equal(first.Alternatives.Select(a => a.ChordTonePercent).Reverse(), reversed.Alternatives.Select(a => a.ChordTonePercent));
      Assert.Equal("requires_listening", reversed.MusicalPreference);
   }

   /// <summary>Rejects incomparable timelines, ambiguous identities and an accompaniment outside the held-triad contract.</summary>
   [Theory]
   [InlineData("tempo")]
   [InlineData("duplicate")]
   [InlineData("short_chord")]
   [InlineData("non_diatonic")]
   public void RejectsIncompatibleScores(string problem)
   {
      var token = TestContext.Current.CancellationToken;
      var source = BriefHarmonizerTests.RevisedCurvaInRe(token);
      var open = source.Alternatives[1];
      var doc = open.Document;
      var changed = problem switch
      {
         "tempo" => open with { Document = doc with { TempoMap = [new(0, 120)] } },
         "duplicate" => source.Alternatives[0],
         "short_chord" => open with { Document = doc with { Notes = [.. doc.Notes.Select(n =>
            n.Id == "bar1.harmony.n1" ? n with { DurationTicks = 480 } : n)] } },
         _ => open with { Document = doc with { Notes = [.. doc.Notes.Select(n =>
            n.Id == "bar1.harmony.n1" ? n with { Pitch = n.Pitch + 1 } : n)] } }
      };
      Assert.Throws<ArgumentException>(() => HarmonyRubric.Compare(source with { Alternatives = source.Alternatives.SetItem(1, changed) }, token));
   }
}
