// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Checks the Dorian harmonizations, scoped revisions, preserved notes and register constraints.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies two independently scored readings of the same four-bar melody.</summary>
public sealed class BriefHarmonizerTests
{
   private static T Read<T>(string name, JsonTypeInfo<T> type)
   {
      using var file = typeof(BriefHarmonizerTests).Assembly.GetManifestResourceStream("Music.curva-in-re-" + name + ".json")!;
      return JsonSerializer.Deserialize(file, type)!;
   }

   private static CompositionBrief Melody() => Read("brief", MusicJsonContext.Default.CompositionBrief);
   private static HarmonizationBrief Harmony() => Read("harmony", MusicJsonContext.Default.HarmonizationBrief);

   private static HarmonyEdit Edit() => Read("harmony-edit", MusicJsonContext.Default.HarmonyEdit);

   /// <summary>Recreates the tonic r1 and open r2 pair from the versioned melody, harmony and edit fixtures.</summary>
   internal static HarmonizationResult RevisedCurvaInRe(CancellationToken token) =>
      BriefHarmonizer.Revise(BriefHarmonizer.Compose(Melody(), Harmony(), token), Edit());

   /// <summary>Checks every sounding triad against a reference score, including attacks, length, velocity and channel.</summary>
   [Theory]
   [InlineData(0, "tonica", new[] { 1, 2, 1, 1 }, new[] { 1200, 1080, 1200, 1200 },
      new[] { 38, 41, 45, 40, 43, 47, 38, 41, 45, 38, 41, 45 })]
   [InlineData(1, "aperta", new[] { 3, 4, 3, 4 }, new[] { 720, 600, 720, 480 },
      new[] { 41, 45, 48, 43, 47, 50, 41, 45, 48, 43, 47, 50 })]
   public void TwoProgressionsPreserveThePerformedMelody(int index, string id, int[] degrees, int[] ticks, int[] pitches)
   {
      var token = TestContext.Current.CancellationToken;
      var theme = BriefComposer.Compose(Melody(), token).Document;
      var result = BriefHarmonizer.Compose(Melody(), Harmony(), token).Alternatives[index];
      Assert.Equal(id, result.Id);
      Assert.Equal(theme.DocumentId + "." + id, result.Document.DocumentId);
      var preview = DocumentReview.Preview(result.Document, token);
      Assert.Equal(DocumentReview.Preview(theme, token).Events, preview.Events.Where(e => e.VoiceId == "lead"));
      Assert.Equal(theme.TempoMap, result.Document.TempoMap);
      Assert.Equal(theme.KeyMap, result.Document.KeyMap);
      Assert.Equal(theme.MeterMap, result.Document.MeterMap);
      Assert.Equal(degrees, result.Bars.Select(b => b.Degree));
      Assert.Equal(ticks, result.Bars.Select(b => b.ChordToneTicks));
      var accompaniment = preview.Events.Where(e => e.VoiceId == "harmony").ToArray();
      Assert.Equal(28, preview.Events.Length);
      Assert.Equal(pitches, accompaniment.Select(e => e.Pitch));
      for (int bar = 0; bar < 4; bar++)
      {
         var evidence = result.Bars[bar];
         Assert.Equal(bar == 3 ? "final_degree" : "chord_tone_duration", evidence.Reason);
         Assert.Equal(1440, evidence.MelodyTicks);
         var chord = accompaniment.Skip(3 * bar).Take(3).ToArray();
         Assert.All(chord, n => Assert.Equal((bar * 1440, 1440, 2, 58), (n.Tick, n.DurationTicks, n.Channel, n.Velocity)));
         var melody = theme.Notes.Where(n => n.PartId == evidence.MelodyPartId);
         Assert.True(chord.Max(n => n.Pitch) < melody.Min(n => n.Pitch));
         Assert.Equal(melody.Where(n => chord.Any(t => t.Pitch % 12 == n.Pitch % 12)).Select(n => n.Id), evidence.ChordToneEventIds);
      }
   }

   /// <summary>Swapping two equally supported degrees changes only their tied bar and preserves the requested ending.</summary>
   [Fact]
   public void OrderedPaletteBreaksTiesAndFinalDegreeOverridesDuration()
   {
      var brief = Harmony();
      var reverse = brief.Alternatives[1] with { Degrees = [7, 3, 4] };
      var result = BriefHarmonizer.Compose(Melody(), brief with { Alternatives = [brief.Alternatives[0], reverse] }, TestContext.Current.CancellationToken);
      var bars = result.Alternatives[1].Bars;
      Assert.Equal(new[] { 3, 7, 3, 4 }, bars.Select(b => b.Degree));
      Assert.Equal(new[] { "bar2.n1", "bar2.n3" }, bars[1].ChordToneEventIds);
      Assert.Equal(("G", "Major", 480), (bars[^1].Root, bars[^1].Quality, bars[^1].ChordToneTicks));
   }

   /// <summary>Exercises the structured inputs in a different key and checks byte-for-byte repeatability.</summary>
   [Fact]
   public void TransposedBriefIsRepeatable()
   {
      var melody = Melody() with { Tonic = "C3", MinPitch = 60, MaxPitch = 69 };
      var harmony = Harmony() with { MinPitch = 34, MaxPitch = 53 };
      var token = TestContext.Current.CancellationToken;
      var report = BriefHarmonizer.Compose(melody, harmony, token);
      Assert.Equal("C", report.Alternatives[0].Bars[0].Root);
      Assert.Equal("F", report.Alternatives[1].Bars[^1].Root);
      var type = MusicJsonContext.Default.HarmonizationResult;
      Assert.Equal(JsonSerializer.Serialize(report, type), JsonSerializer.Serialize(BriefHarmonizer.Compose(melody, harmony, token), type));
   }

   /// <summary>With a wide register the upper chord tone still stays strictly below the lowest melody note in each bar.</summary>
   [Fact]
   public void UpperRegisterIsLimitedByTheActualMelody()
   {
      var result = BriefHarmonizer.Compose(Melody(), Harmony() with { MaxPitch = 127 }, TestContext.Current.CancellationToken);
      var score = result.Alternatives[0].Document;
      Assert.Equal(new[] { 50, 53, 57 }, score.Notes.Where(n => n.PartId == "bar1.harmony").Select(n => n.Pitch));
   }

   /// <summary>Excludes an unplayable tonic from open choices while enforcing the specified ending.</summary>
   [Fact]
   public void RegisterFiltersCandidatesButCannotReplaceTheFinalDegree()
   {
      var token = TestContext.Current.CancellationToken;
      var narrow = Harmony() with { MinPitch = 39, MaxPitch = 54 };
      var error = Assert.Throws<ArgumentException>(() => BriefHarmonizer.Compose(Melody(), narrow, token));
      Assert.Contains("tonica in bar4", error.Message);
      var alternate = narrow with { Alternatives = [narrow.Alternatives[0] with { FinalDegree = 2 }, narrow.Alternatives[1]] };
      var phrase = BriefHarmonizer.Compose(Melody(), alternate, token).Alternatives[0];
      Assert.All(phrase.Bars, bar => Assert.Equal(2, bar.Degree));
   }

   /// <summary>Rejects an impossible register and policies that cannot supply two valid, distinct alternatives.</summary>
   [Theory]
   [InlineData("register")]
   [InlineData("degree")]
   [InlineData("final")]
   [InlineData("duplicate_id")]
   [InlineData("same_music")]
   [InlineData("version")]
   public void RejectsIncompatibleBrief(string problem)
   {
      var brief = Harmony();
      var first = brief.Alternatives[0];
      var second = brief.Alternatives[1];
      brief = problem switch
      {
         "register" => brief with { MinPitch = 62, MaxPitch = 72 },
         "degree" => brief with { Alternatives = [first, second with { Degrees = [4, 8] }] },
         "final" => brief with { Alternatives = [first, second with { FinalDegree = 5 }] },
         "duplicate_id" => brief with { Alternatives = [first, second with { Id = first.Id }] },
         "same_music" => brief with { Alternatives = [first, first with { Id = second.Id }] },
         _ => brief with { SchemaVersion = 2 }
      };
      Assert.Throws<ArgumentException>(() => BriefHarmonizer.Compose(Melody(), brief, TestContext.Current.CancellationToken));
   }

   /// <summary>Checks every pitch change and traces the replacement triad to its sounding melody events.</summary>
   [Fact]
   public void RevisionChangesOnlyTheThreePitchesOfTheOpenSecondBar()
   {
      var token = TestContext.Current.CancellationToken;
      var source = BriefHarmonizer.Compose(Melody(), Harmony(), token);
      var before = source.Alternatives[1];
      var after = BriefHarmonizer.Revise(source, Edit()).Alternatives[1];
      var diff = DocumentReview.Compare(before.Document, after.Document, token);
      Assert.Equal("curva-in-re.aperta", (string?)diff["documentId"]);
      Assert.Equal((1, 2), ((int)diff["beforeRevision"]!, (int)diff["afterRevision"]!));
      Assert.Empty(diff["documentChanges"]!.AsObject());
      var changes = diff["events"]!.AsArray();
      Assert.Equal(new[] { "bar2.harmony.n1", "bar2.harmony.n2", "bar2.harmony.n3" }, changes.Select(e => (string?)e!["eventId"]));
      Assert.All(changes, e =>
      {
         Assert.Equal("modified", (string?)e!["kind"]);
         Assert.Equal("pitch", Assert.Single(e["fields"]!.AsObject()).Key);
      });
      Assert.Equal(new[] { 43, 47, 50 }, changes.Select(e => (int)e!["fields"]!["pitch"]!["before"]!));
      Assert.Equal(new[] { 48, 52, 55 }, changes.Select(e => (int)e!["fields"]!["pitch"]!["after"]!));
      Assert.Equal(new[] { 3, 7, 3, 4 }, after.Bars.Select(b => b.Degree));
      var bar = after.Bars[1];
      Assert.Equal(("bar2", "C", "Major", "requested_degree", 600, 1440),
         (bar.MelodyPartId, bar.Root, bar.Quality, bar.Reason, bar.ChordToneTicks, bar.MelodyTicks));
      Assert.Equal(new[] { "bar2.n1", "bar2.n3" }, bar.ChordToneEventIds);
   }

   /// <summary>Compares all performed melody notes, all three protected bars and the other complete alternative.</summary>
   [Fact]
   public void RevisionPreservesTheMelodyProtectedBarsAndTonicProposal()
   {
      var token = TestContext.Current.CancellationToken;
      var json = MusicJsonContext.Default;
      string baseline = JsonSerializer.Serialize(BriefHarmonizer.Compose(Melody(), Harmony(), token), json.HarmonizationResult);
      var source = JsonSerializer.Deserialize(baseline, json.HarmonizationResult)!;
      var result = BriefHarmonizer.Revise(source, Edit());
      Assert.Equal(baseline, JsonSerializer.Serialize(source, json.HarmonizationResult));
      Assert.Equal(JsonSerializer.Serialize(source.Alternatives[0], json.HarmonizedPhrase),
         JsonSerializer.Serialize(result.Alternatives[0], json.HarmonizedPhrase));
      var before = source.Alternatives[1];
      var after = result.Alternatives[1];
      var originalTheme = DocumentReview.Preview(source.Melody.Document, token).Events;
      var priorEvents = DocumentReview.Preview(before.Document, token).Events;
      var revisedEvents = DocumentReview.Preview(after.Document, token).Events;
      Assert.Equal(16, originalTheme.Length);
      Assert.Equal(originalTheme, revisedEvents.Where(n => n.VoiceId == "lead"));
      // Finestra semiaperta della seconda battuta in 3/4 a 480 PPQ.
      var protectedEvents = priorEvents.Where(n => n.Tick < 1440 || n.Tick >= 2880).ToArray();
      Assert.Equal(21, protectedEvents.Length);
      Assert.Equal(protectedEvents, revisedEvents.Where(n => n.Tick < 1440 || n.Tick >= 2880));
      Assert.Equal(before.Bars.Where(b => b.MelodyPartId != "bar2"), after.Bars.Where(b => b.MelodyPartId != "bar2"));
   }

   /// <summary>Checks revision binding, an already applied choice and a follow-up that keeps the earlier change.</summary>
   [Fact]
   public void SubsequentEditsUseTheSelectedCurrentScore()
   {
      var token = TestContext.Current.CancellationToken;
      var first = RevisedCurvaInRe(token);
      Assert.Throws<ArgumentException>(() => BriefHarmonizer.Revise(first, Edit()));
      var current = Edit() with { BaseRevision = 2 };
      Assert.Same(first, BriefHarmonizer.Revise(first, current));
      var next = BriefHarmonizer.Revise(first, current with { Bar = 1, Degree = 4 });
      Assert.Equal(3, next.Alternatives[1].Document.Revision);
      Assert.Equal(new[] { 4, 7, 3, 4 }, next.Alternatives[1].Bars.Select(b => b.Degree));
      var tonic = BriefHarmonizer.Revise(next, new("curva-in-re.tonica", 1, 2, 1));
      Assert.Equal(2, tonic.Alternatives[0].Document.Revision);
      Assert.Same(next.Alternatives[1], tonic.Alternatives[1]);
   }

   /// <summary>Rejects edits outside the selected score, bar, palette or cadence.</summary>
   [Theory]
   [InlineData("curva-in-re", 2, 7)]
   [InlineData("curva-in-re.aperta", 0, 7)]
   [InlineData("curva-in-re.aperta", 5, 7)]
   [InlineData("curva-in-re.aperta", 2, 2)]
   [InlineData("curva-in-re.aperta", 4, 7)]
   public void RevisionRejectsUnknownOrLockedTargets(string documentId, int bar, int degree)
   {
      var source = BriefHarmonizer.Compose(Melody(), Harmony(), TestContext.Current.CancellationToken);
      Assert.Throws<ArgumentException>(() => BriefHarmonizer.Revise(source, new(documentId, 1, bar, degree)));
   }

   /// <summary>Checks the register on the requested degree even when the previous chord fits.</summary>
   [Fact]
   public void RevisionRejectsAnUnplayableReplacement()
   {
      var source = BriefHarmonizer.Compose(Melody(), Harmony() with { MinPitch = 38, MaxPitch = 54 }, TestContext.Current.CancellationToken);
      Assert.Throws<ArgumentException>(() => BriefHarmonizer.Revise(source, Edit()));
   }
}
