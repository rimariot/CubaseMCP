// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Checks versioned musical documents against the source score and two independent Artist playbacks.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies musical revisions, part-relative timing and captured MIDI without opening any ports.</summary>
public sealed class MusicalDocumentTests
{
   private static Stream Fixture(string file) => typeof(MusicalDocumentTests).Assembly
      .GetManifestResourceStream("Music." + file + ".json") ?? throw new FileNotFoundException(file);

   private static MusicalDocument ReadRevision(int revision)
   {
      using var file = Fixture($"phrase-r{revision}");
      return MusicalDocument.Read(file);
   }

   private static MusicalDocument ReadJson(JsonNode json)
   {
      using var input = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
      return MusicalDocument.Read(input);
   }

   /// <summary>Preserves every JSON field, identifier and part boundary through serialization.</summary>
   [Theory]
   [InlineData(1)]
   [InlineData(2)]
   public void RoundTripPreservesTheEditorDocument(int revision)
   {
      using var source = Fixture($"phrase-r{revision}");
      var expected = JsonNode.Parse(source);
      var document = ReadRevision(revision);
      using var output = new MemoryStream();
      document.Write(output);
      output.Position = 0;
      Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(output)));
      output.Position = 0;
      var reloaded = MusicalDocument.Read(output);
      Assert.Equal(revision, reloaded.Revision);
      Assert.Equal(480, reloaded.TicksPerQuarter);
      Assert.Equal(new TempoChange(0, 120), Assert.Single(reloaded.TempoMap));
      Assert.Equal(new MeterChange(0, 4, 4), Assert.Single(reloaded.MeterMap));
      Assert.Equal(new KeyChange(0, "C", "major"), Assert.Single(reloaded.KeyMap));
      Assert.Equal(2, reloaded.Voices.Length);
      Assert.Equal(2, reloaded.Parts.Length);
      foreach (var part in reloaded.Parts)
      {
         Assert.Equal((16 * Composition.Bar, 22 * Composition.Bar), (part.StartTick, part.EndTick));
         var voice = Assert.Single(reloaded.Voices, v => v.Id == part.VoiceId);
         Assert.Equal(voice.Channel == 1 ? "chords" : "bass", voice.Role);
         Assert.Equal(voice.Channel == 1 ? 24 : 16, reloaded.Notes.Count(n => n.PartId == part.Id));
      }
   }

   /// <summary>Matches stable event identities across revisions and checks every musical field exactly.</summary>
   [Fact]
   public void OnlyTheFirstBassVelocityChanges()
   {
      var before = ReadRevision(1);
      var after = ReadRevision(2);
      Assert.Equal(before.DocumentId, after.DocumentId);
      Assert.Equal(before.SchemaVersion, after.SchemaVersion);
      Assert.Equal(before.TicksPerQuarter, after.TicksPerQuarter);
      Assert.Equal(before.TempoMap.ToArray(), after.TempoMap.ToArray());
      Assert.Equal(before.MeterMap.ToArray(), after.MeterMap.ToArray());
      Assert.Equal(before.KeyMap.ToArray(), after.KeyMap.ToArray());
      Assert.Equal(before.Voices.ToArray(), after.Voices.ToArray());
      Assert.Equal(before.Parts.ToArray(), after.Parts.ToArray());
      var revised = after.Notes.ToDictionary(note => note.Id);
      Assert.Equal(40, before.Notes.Length);
      Assert.Equal(before.Notes.Length, revised.Count);
      var changed = Assert.Single(before.Notes, note => revised[note.Id] != note);
      var originalBass = before.ToScoreNotes().Where(item => item.Value.Channel == 2).MinBy(item => item.Value.Tick);
      Assert.Equal(originalBass.Key, changed.Id);
      Assert.Equal(new ScoreNote(17 * Composition.Bar + 2, 239, 2, 48, 104), originalBass.Value);
      Assert.Equal(changed with { Velocity = 96 }, revised[changed.Id]);
   }

   /// <summary>Checks all pitches, accents and timings against the composed score and the actual MIDI observations.</summary>
   [Theory]
   [InlineData(1)]
   [InlineData(2)]
   public void EveryNoteMatchesTheScoreAndTheRecordedPlayback(int revision)
   {
      var document = ReadRevision(revision);
      var score = Composition.Compile(JsonNode.Parse("""
         {"root":60,"scale":"major","progression":[1,4,5,1],"tracks":[
            {"channel":1,"role":"chords","pattern":"X.......x.......","gateSteps":6,"velocity":78},
            {"channel":2,"role":"bass","pattern":"X...x.....x.x...","gateSteps":2,"velocity":92}]}
         """));
      using var file = Fixture("artist-playback");
      var takes = JsonNode.Parse(file)!["takes"]!.AsArray();
      var take = Assert.Single(takes, t => (int)t!["revision"]! == revision)!;
      Assert.Equal(18, (int)take["startBar"]!);
      Assert.Equal(120, (int)take["bpm"]!);
      Assert.Equal(60, (int)take["toleranceMs"]!);
      Assert.False((bool)take["notesTruncated"]!);
      Assert.Equal(0, (int)take["unmatchedOn"]!);
      Assert.Equal(0, (int)take["unmatchedOff"]!);
      var observations = take["notes"]!.AsArray().OrderBy(n => (int)n!["channel"]!)
         .ThenBy(n => (int)n!["pitch"]!).ThenBy(n => (double)n!["startMs"]!).ToArray();
      var editor = document.ToScoreNotes().Values.OrderBy(n => n.Channel).ThenBy(n => n.Pitch).ThenBy(n => n.Tick).ToArray();
      var grid = score.Notes.OrderBy(n => n.Channel).ThenBy(n => n.Pitch).ThenBy(n => n.Tick).ToArray();
      Assert.Equal(40, grid.Length);
      Assert.Equal(grid.Length, editor.Length);
      Assert.Equal(editor.Length, observations.Length);
      int origin = ((int)take["startBar"]! - 1) * Composition.Bar;
      double msPerTick = 60000.0 / (int)take["bpm"]! / document.TicksPerQuarter;
      for (int i = 0; i < editor.Length; i++)
      {
         var note = editor[i];
         var expected = grid[i];
         var observed = observations[i]!;
         int velocity = revision == 2 && expected.Channel == 2 && expected.Tick == 0 ? 96 : expected.Velocity;
         Assert.Equal((expected.Channel, expected.Pitch, velocity), (note.Channel, note.Pitch, note.Velocity));
         Assert.InRange(Math.Abs(note.Tick - origin - expected.Tick), 0, 2);
         Assert.InRange(Math.Abs(note.Duration - expected.Duration), 0, 2);
         Assert.Equal((note.Channel, note.Pitch, note.Velocity),
            ((int)observed["channel"]!, (int)observed["pitch"]!, (int)observed["velocity"]!));
         double tolerance = (double)take["toleranceMs"]!;
         Assert.InRange(Math.Abs((note.Tick - origin) * msPerTick - (double)observed["startMs"]!), 0, tolerance);
         Assert.InRange(Math.Abs(note.Duration * msPerTick - (double)observed["durationMs"]!), 0, tolerance);
      }
   }

   /// <summary>Rejects unsupported schemas, broken identities, malformed maps and notes outside their part.</summary>
   [Theory]
   [InlineData("schemaVersion", "2")]
   [InlineData("revision", "0")]
   [InlineData("ticksPerQuarter", "96")]
   [InlineData("parts.0.voiceId", "\"absent\"")]
   [InlineData("notes.0.partId", "\"absent\"")]
   [InlineData("notes.1.id", "\"chord-01\"")]
   [InlineData("notes.0.durationTicks", "0")]
   [InlineData("notes.0.durationTicks", "-1")]
   [InlineData("notes.0.durationTicks", "2147483647")]
   [InlineData("notes.0.offsetTick", "11520")]
   [InlineData("notes.0.offsetTick", "-1")]
   [InlineData("notes.0.velocity", "128")]
   [InlineData("notes.0.pitch", "null")]
   [InlineData("tempoMap.0.tick", "1")]
   [InlineData("meterMap.0.denominator", "3")]
   [InlineData("keyMap", """[{"tick":4,"tonic":"D","mode":"major"},{"tick":3,"tonic":"C","mode":"major"}]""")]
   public void InvalidDocumentsAreRejected(string path, string value)
   {
      using var file = Fixture("phrase-r2");
      var document = JsonNode.Parse(file)!;
      string[] segments = path.Split('.');
      JsonNode parent = segments.Length == 1 ? document : document[segments[0]]![int.Parse(segments[1])]!;
      parent[segments[^1]] = JsonNode.Parse(value);
      Assert.Throws<JsonException>(() => ReadJson(document));
   }

   /// <summary>Requires explicit pitch even though MIDI zero is valid, and accepts a release at the exclusive part end.</summary>
   [Fact]
   public void BoundaryReleaseAndMissingPitchAreDistinct()
   {
      using var file = Fixture("phrase-r2");
      var document = JsonNode.Parse(file)!;
      var note = document["notes"]![0]!.AsObject();
      note["offsetTick"] = 11519;
      note["durationTicks"] = 1;
      note["pitch"] = 0;
      document["keyMap"] = new JsonArray();
      Assert.Equal(42239, ReadJson(document).ToScoreNotes()["chord-01"].Tick);
      note.Remove("pitch");
      Assert.Throws<JsonException>(() => ReadJson(document));
   }

   /// <summary>Retains later map entries and translates local notes when their part moves on the timeline.</summary>
   [Fact]
   public void MovingAPartPreservesOffsetsAndMapPositions()
   {
      var source = ReadRevision(2);
      var bass = Assert.Single(source.Parts, p => p.VoiceId == "bass");
      int atBar20 = 19 * Composition.Bar;
      var moved = source with
      {
         Revision = 3,
         Source = "Caso sintetico di traslazione della parte di basso",
         TempoMap = source.TempoMap.Add(new(atBar20, 90)),
         MeterMap = source.MeterMap.Add(new(atBar20, 3, 4)),
         KeyMap = source.KeyMap.Add(new(atBar20, "Bb", "major")),
         Parts = source.Parts.Replace(bass, bass with { StartTick = bass.StartTick + 480, EndTick = bass.EndTick + 480 })
      };
      using var file = new MemoryStream();
      moved.Write(file);
      file.Position = 0;
      var read = MusicalDocument.Read(file);
      Assert.Equal(new TempoChange(atBar20, 90), read.TempoMap[1]);
      Assert.Equal(new MeterChange(atBar20, 3, 4), read.MeterMap[1]);
      Assert.Equal(new KeyChange(atBar20, "Bb", "major"), read.KeyMap[1]);
      Assert.Equal(source.Notes.ToArray(), read.Notes.ToArray());
      var actual = read.ToScoreNotes();
      foreach (var (id, note) in source.ToScoreNotes())
      {
         int shift = note.Channel == 2 ? 480 : 0;
         Assert.Equal(note with { Tick = note.Tick + shift }, actual[id]);
      }
   }
}
