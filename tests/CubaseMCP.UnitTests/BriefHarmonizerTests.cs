// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Checks the two Dorian harmonizations, preserved theme, durations, ties and register constraints.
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
}
