// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Tests diatonic composition, routing checks and independent playback comparison.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Midi;
using System.Diagnostics;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks score generation, note timing, playback evidence and track identity.</summary>
public sealed class ComposerTests
{
   private static JsonObject Spec() => JsonNode.Parse("""
      {"root":60,"scale":"natural_minor","progression":[1,5],"tracks":[
         {"channel":1,"role":"chords","pattern":"X.......x.......","gateSteps":16,"velocity":80},
         {"channel":2,"role":"bass","pattern":"....x..........."}]}
      """)!.AsObject();

   /// <summary>Checks scale membership, diatonic harmony, rests, accents and overlapping gates.</summary>
   [Fact]
   public void BuildsMinorHarmonyAndBassOnOneGrid()
   {
      var score = Composition.Compile(Spec());
      Assert.Equal(new[] { 60, 63, 67 }, score.Notes.Where(n => n.Tick == 0).Select(n => n.Pitch));
      Assert.Equal(new[] { 67, 70, 74 }, score.Notes.Where(n => n.Tick == 1920).Select(n => n.Pitch));
      Assert.Equal(92, score.Notes[0].Velocity);
      Assert.Equal(960, score.Notes[0].Duration);
      Assert.Contains(new ScoreNote(480, 120, 2, 48, 88), score.Notes);
   }

   /// <summary>Rejects channel aliasing, unknown scale, rests-only patterns and unplayable pitches.</summary>
   [Theory]
   [InlineData("duplicate")]
   [InlineData("scale")]
   [InlineData("silent")]
   [InlineData("pitch")]
   public void InvalidScoresAreRejected(string error)
   {
      var spec = Spec();
      switch (error)
      {
         case "duplicate": spec["tracks"]![1]!["channel"] = 1; break;
         case "scale": spec["scale"] = "unknown"; break;
         case "silent": spec["tracks"]![1]!["pattern"] = "................"; break;
         case "pitch": spec["root"] = 127; break;
      }
      Assert.Throws<ArgumentException>(() => Composition.Compile(spec));
   }

   /// <summary>Checks timestamped Note On and zero-velocity Note Off against an independent score.</summary>
   [Theory]
   [InlineData(0, 0, true)]
   [InlineData(70, 0, false)]
   [InlineData(0, 1, false)]
   public void ComparesObservedTimingAndVelocity(int delay, int velocityDifference, bool matches)
   {
      var score = new Composition(1, [2], [new(0, 480, 2, 60, 90)]);
      TimedMessage[] capture = [new((uint)(0x91 | 60 << 8 | (90 + velocityDifference) << 16), (uint)(10 + delay)), new(0x3c91, 510)];
      var result = NoteReadback.Compare(score, capture, -10, 120);
      Assert.Equal(matches ? "verified" : "failed", (string?)result["status"]);
      Assert.Equal(1, (int?)result["observedCount"]);
      Assert.Equal("failed", (string?)NoteReadback.Compare(score, capture[..1], -10, 120)["status"]);
   }

   /// <summary>Checks conversion from the four musical fields supplied by Cubase.</summary>
   [Fact]
   public void ReadsCubaseBarBeatDisplay()
   {
      Assert.True(ComposerSession.TryTicks("2. 3. 2.  7", out int ticks));
      Assert.Equal(3007, ticks);
      Assert.False(ComposerSession.TryTicks("00:00:02.1", out _));
   }

   /// <summary>Checks that cancelling during a chord releases each held key on its original MIDI channel.</summary>
   [Fact]
   public void CancellationReleasesSoundingChordAndBass()
   {
      using var cancellation = new CancellationTokenSource();
      var wire = new List<uint>();
      var output = new ActiveNotes((channel, message) =>
      {
         Assert.Equal(channel, (int)(message & 15) + 1);
         wire.Add(message);
         if (wire.Count == 4) cancellation.Cancel();
         return 0;
      });
      var notes = new[] { new ScoreNote(0, 1920, 1, 60, 90), new(0, 1920, 1, 64, 90),
         new(0, 1920, 1, 67, 90), new(0, 1920, 2, 48, 104) };
      var score = new Composition(1, [1, 2], notes);
      Assert.Throws<OperationCanceledException>(() =>
         ComposerSession.Play(score, Stopwatch.GetTimestamp(), 1, output.Send, cancellation.Token));
      Assert.Equal(0u, output.Release());
      Assert.Equal(0u, output.Release());
      Assert.Equal(8, wire.Count);
      Assert.Equal(wire.Take(4).Select(on => (on & 0xff0f) | 0x80).Order(), wire.Skip(4).Order());
   }

   /// <summary>Rejects an incomplete bank, unrelated armed tracks and ambiguous playback routing.</summary>
   [Fact]
   public void RequiresExclusiveIdentifiedTargets()
   {
      var bank = JsonNode.Parse("""
         {"complete":true,"tracks":[{"channelId":"lead","armed":true,"midi":true,
         "routing":{"channel":"1","input":"CubaseMCP Notes 1","output":"CubaseMCP Playback"}},
         {"channelId":"other","armed":false,"midi":false}]}
         """)!.AsObject();
      var ids = new JsonArray((JsonNode?)"lead");
      bool Accepted(bool record = true) => ComposerSession.RoutesMatch(bank, ids, [1], record);
      Assert.True(Accepted());
      bank["complete"] = false;
      Assert.False(Accepted());
      bank["complete"] = true;
      var other = bank["tracks"]![1]!;
      other["armed"] = true;
      Assert.False(Accepted());
      other["armed"] = false;
      var lead = bank["tracks"]![0]!;
      Assert.False(Accepted(false));
      lead["armed"] = false;
      lead["monitor"] = true;
      Assert.False(Accepted(false));
      lead["monitor"] = false;
      other["midi"] = true;
      Assert.False(Accepted(false));
      other["routing"] = new JsonObject { ["output"] = NotePorts.Playback };
      Assert.False(Accepted(false));
      other["routing"]!["output"] = "Non collegato";
      Assert.True(Accepted(false));
   }
}
