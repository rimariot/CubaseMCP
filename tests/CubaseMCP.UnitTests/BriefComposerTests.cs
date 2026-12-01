// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Checks the original Dorian phrase, its motif transformations, accents and register conflicts offline.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Compares a generated melody and its development with the independently scored brief.</summary>
public sealed class BriefComposerTests
{
   private static CompositionBrief ReadBrief()
   {
      using var file = typeof(BriefComposerTests).Assembly.GetManifestResourceStream("Music.curva-in-re-brief.json")
         ?? throw new FileNotFoundException("curva-in-re-brief.json");
      return JsonSerializer.Deserialize(file, MusicJsonContext.Default.CompositionBrief)!;
   }

   /// <summary>Checks all sixteen performed notes, including bar boundaries, exact pitches and offbeat accents.</summary>
   [Fact]
   public void DorianPhraseMatchesTheFourBarScore()
   {
      var composition = BriefComposer.Compose(ReadBrief(), TestContext.Current.CancellationToken);
      using var stream = new MemoryStream();
      composition.Document.Write(stream);
      stream.Position = 0;
      var document = MusicalDocument.Read(stream);
      Assert.Equal("curva-in-re", document.DocumentId);
      Assert.Equal(new TempoChange(0, 96), Assert.Single(document.TempoMap));
      Assert.Equal(new MeterChange(0, 3, 4), Assert.Single(document.MeterMap));
      Assert.Equal(new KeyChange(0, "D", "dorian"), Assert.Single(document.KeyMap));
      Assert.Equal(new MusicalVoice("lead", "melody", 1), Assert.Single(document.Voices));
      Assert.Equal(7500d, document.DurationMilliseconds(0, 5760));
      Assert.Equal(new[] { "theme", "sequence", "reprise", "retrograde" }, composition.Occurrences.Select(o => o.Role));
      int[] pitches = [62, 64, 65, 69, 64, 65, 67, 71, 62, 64, 65, 69, 69, 65, 64, 62];
      int[] attacks = [0, 480, 720, 960, 1440, 1920, 2280, 2400, 2880, 3360, 3600, 3840, 4320, 4800, 5040, 5280];
      int[] durations = [480, 240, 240, 480, 480, 360, 120, 480, 480, 240, 240, 480, 480, 240, 240, 480];
      int[] velocities = [96, 76, 76, 76, 76, 76, 96, 76, 96, 76, 76, 76, 96, 76, 76, 76];
      var score = document.ToScoreNotes();
      Assert.Equal(16, score.Count);
      Assert.Equal(4, document.Parts.Length);
      for (int bar = 0; bar < 4; bar++)
      {
         string partId = $"bar{bar + 1}";
         Assert.Equal(new MusicalPart(partId, "lead", 1440 * bar, 1440 * (bar + 1)), document.Parts[bar]);
         for (int slot = 0; slot < 4; slot++)
         {
            int i = bar * 4 + slot;
            var note = score[$"{partId}.n{slot + 1}"];
            Assert.Equal(new ScoreNote(attacks[i], durations[i], 1, pitches[i], velocities[i]), note);
            Assert.InRange(note.Pitch, composition.Brief.MinPitch, composition.Brief.MaxPitch);
         }
      }
   }

   /// <summary>Traces each event to the actual theme note and verifies every reported delta, including the exact reprise.</summary>
   [Fact]
   public void DevelopmentTracesTheSequenceRepriseAndRetrogradeToTheMotif()
   {
      var result = BriefComposer.Compose(ReadBrief(), TestContext.Current.CancellationToken);
      var notes = result.Document.Notes.ToDictionary(note => note.Id);
      for (int bar = 1; bar <= 4; bar++)
      {
         var occurrence = result.Occurrences[bar - 1];
         Assert.Equal(bar, occurrence.Bar);
         Assert.Equal(4, occurrence.Events.Length);
         for (int slot = 1; slot <= 4; slot++)
         {
            string id = $"bar{bar}.n{slot}";
            string sourceId = $"bar1.n{(bar == 4 ? 5 - slot : slot)}";
            var note = notes[id];
            var source = notes[sourceId];
            Assert.Equal(new MotifEventChange(id, sourceId, note.OffsetTick - source.OffsetTick,
               note.DurationTicks - source.DurationTicks, note.Pitch - source.Pitch, note.Velocity - source.Velocity),
               occurrence.Events[slot - 1]);
            if (bar == 3) Assert.Equal(source with { Id = id, PartId = "bar3" }, note);
         }
      }
      var sequence = result.Occurrences[1].Events;
      Assert.Equal(new[] { 2, 1, 2, 2 }, sequence.Select(e => e.PitchDelta));
      Assert.Equal(new[] { 0, 0, 120, 0 }, sequence.Select(e => e.OffsetTickDelta));
      Assert.Equal(new[] { 0, 120, -120, 0 }, sequence.Select(e => e.DurationTicksDelta));
      Assert.Equal(new[] { -20, 0, 20, 0 }, sequence.Select(e => e.VelocityDelta));
   }

   /// <summary>Reproduces the same report from independent reads and responds to a different form, register and accent profile.</summary>
   [Fact]
   public void RulesAreRepeatableAndFollowTheSuppliedBrief()
   {
      var type = MusicJsonContext.Default.BriefComposition;
      var brief = ReadBrief();
      var first = JsonSerializer.Serialize(BriefComposer.Compose(brief, TestContext.Current.CancellationToken), type);
      Assert.Equal(first, JsonSerializer.Serialize(BriefComposer.Compose(ReadBrief(), TestContext.Current.CancellationToken), type));
      var other = brief with
      {
         Tonic = "C3", MinPitch = 60, MaxPitch = 67, FinalMotifDegree = 4,
         Form = ["theme", "retrograde", "sequence"], Accents = new(2, 4, 60, 100)
      };
      var result = BriefComposer.Compose(other, TestContext.Current.CancellationToken);
      var score = result.Document.ToScoreNotes();
      Assert.Equal(12, score.Count);
      Assert.Equal(new ScoreNote(480, 240, 1, 62, 100), score["bar1.n2"]);
      Assert.Equal(new ScoreNote(1440, 480, 1, 65, 60), score["bar2.n1"]);
      Assert.Equal(new ScoreNote(3840, 480, 1, 67, 100), score["bar3.n4"]);
   }

   /// <summary>Rejects both an impossible tonic and a conflict reached only during development, identifying the event and required pitch.</summary>
   [Theory]
   [InlineData(62, 69, "bar2.n4", 71)]
   [InlineData(64, 71, "bar1.n1", 62)]
   public void IncompatibleRegisterIdentifiesTheRequiredPitch(int low, int high, string eventId, int pitch)
   {
      var brief = ReadBrief() with { MinPitch = low, MaxPitch = high };
      var error = Assert.Throws<ArgumentException>(() => BriefComposer.Compose(brief, TestContext.Current.CancellationToken));
      Assert.Contains(eventId, error.Message);
      Assert.Contains($"MIDI {pitch}", error.Message);
      Assert.Contains($"[{low}, {high}]", error.Message);
   }
}
