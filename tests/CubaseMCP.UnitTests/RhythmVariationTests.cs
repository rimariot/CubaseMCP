// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Checks the generated two-bar motif against the written score and exercises atomic boundary edits offline.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks rhythmic variations using embedded scores and the music domain alone.</summary>
public sealed class RhythmVariationTests
{
   private static Stream Fixture(string suffix) => typeof(RhythmVariationTests).Assembly
      .GetManifestResourceStream($"Music.two-bar-motif-{suffix}.json") ?? throw new FileNotFoundException(suffix);

   private static MusicalDocument ReadRevision(int revision)
   {
      using var file = Fixture($"r{revision}");
      return MusicalDocument.Read(file);
   }

   private static RhythmVariationQuery ReadQuery()
   {
      using var file = Fixture("variation");
      return JsonSerializer.Deserialize(file, MusicJsonContext.Default.RhythmVariationQuery)!;
   }

   private static byte[] Write(MusicalDocument document)
   {
      using var data = new MemoryStream();
      document.Write(data);
      return data.ToArray();
   }

   /// <summary>Compares every generated field with the independent score and checks the exact differences by event ID.</summary>
   [Fact]
   public void TwoBarMotifChangesOnlyTwoAttacksAndFourDurations()
   {
      var source = ReadRevision(1);
      byte[] original = Write(source);
      var result = RhythmVariation.Apply(source, ReadQuery());
      using var output = new MemoryStream(Write(result.Document));
      var revised = MusicalDocument.Read(output);
      Assert.Equal(Write(ReadRevision(2)), Write(revised));
      Assert.Equal(original, Write(source));

      var before = source.Notes.ToDictionary(note => note.Id);
      Assert.Equal(new[] { "m02", "m06" }, revised.Notes.Where(n => n.OffsetTick != before[n.Id].OffsetTick).Select(n => n.Id));
      Assert.Equal(new[] { "m01", "m02", "m05", "m06" }, revised.Notes.Where(n => n.DurationTicks != before[n.Id].DurationTicks).Select(n => n.Id));
      RhythmChange[] changes =
      [
         new("m01", null, new(480, 720)), new("m02", new(480, 720), new(480, 240)),
         new("m05", null, new(480, 720)), new("m06", new(2400, 2640), new(480, 240))
      ];
      Assert.Equal(changes, result.Changes.ToArray());
      foreach (var note in revised.Notes)
         Assert.Equal(before[note.Id] with { OffsetTick = note.OffsetTick, DurationTicks = note.DurationTicks }, note);

      foreach (var document in new[] { source, revised })
      {
         Assert.Equal(new MusicalVoice("lead", "melody", 1), Assert.Single(document.Voices));
         var part = Assert.Single(document.Parts);
         Assert.Equal(new MusicalPart("theme", "lead", 0, 3840), part);
         int next = 0;
         foreach (var note in document.Notes)
         {
            Assert.Equal(next, note.OffsetTick);
            next += note.DurationTicks;
         }
         Assert.Equal(1920, document.Notes[4].OffsetTick);
         Assert.Equal(part.EndTick, next);
         Assert.Equal(4000d, document.DurationMilliseconds(part.StartTick, part.EndTick));
      }
   }

   /// <summary>Produces identical serialized results from two independent reads and round-trips the source revision.</summary>
   [Fact]
   public void RepeatingTheRequestReproducesTheDocumentAndReport()
   {
      var source = ReadRevision(1);
      using var input = new MemoryStream(Write(source));
      var reloaded = MusicalDocument.Read(input);
      Assert.Equal(Write(source), Write(reloaded));
      var first = RhythmVariation.Apply(source, ReadQuery());
      var second = RhythmVariation.Apply(reloaded, ReadQuery());
      Assert.Equal(JsonSerializer.Serialize(first, MusicJsonContext.Default.RhythmVariationResult),
         JsonSerializer.Serialize(second, MusicJsonContext.Default.RhythmVariationResult));
   }

   /// <summary>Rejects invalid shifts and missing events even after a valid first pair, preserving the entire source.</summary>
   [Theory]
   [InlineData(480, "m05", "m06", "(m01, m02)", "duration")]
   [InlineData(240, "m05", "absent", "(m05, absent)", "Unknown second event")]
   [InlineData(240, "m05", "m07", "(m05, m07)", "contiguous")]
   [InlineData(240, "m01", "m02", "(m01, m02)", "more than once")]
   [InlineData(int.MinValue, "m05", "m06", "(m01, m02)", "duration")]
   public void InvalidPairsIdentifyTheCauseAndLeaveNoPartialRevision(int shift, string firstId, string secondId,
      string pair, string reason)
   {
      var source = ReadRevision(1);
      var original = Write(source);
      var query = new RhythmVariationQuery(shift, [new("m01", "m02"), new(firstId, secondId)]);
      var error = Assert.Throws<ArgumentException>(() => RhythmVariation.Apply(source, query));
      Assert.Contains(pair, error.Message);
      Assert.Contains(reason, error.Message);
      Assert.Equal(original, Write(source));
   }

   /// <summary>Resolves adjacent boundaries by ID on an unordered score and keeps a translated middle note's duration.</summary>
   [Fact]
   public void TwoBoundariesOfTheSameNoteCanMoveTogether()
   {
      var motif = ReadRevision(1);
      var source = motif with { Notes = [.. motif.Notes.Reverse()], Parts = [new("theme", "lead", 1920, 5760)] };
      var result = RhythmVariation.Apply(source, new(-120, [new("m02", "m03"), new("m01", "m02")]));
      Assert.Equal(source.Notes.Select(n => n.Id), result.Document.Notes.Select(n => n.Id));
      var notes = result.Document.ToScoreNotes();
      Assert.Equal((1920, 360), (notes["m01"].Tick, notes["m01"].Duration));
      Assert.Equal((2280, 480), (notes["m02"].Tick, notes["m02"].Duration));
      Assert.Equal((2760, 600), (notes["m03"].Tick, notes["m03"].Duration));
      Assert.Equal(new RhythmChange("m02", new(480, 360), null), Assert.Single(result.Changes, c => c.EventId == "m02"));
   }
}
