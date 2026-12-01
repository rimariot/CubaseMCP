// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Checks the four-section score, scoped velocity edits and the transition into the return section offline.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks every note, source and protected field of the 32-bar arrangement without devices.</summary>
public sealed class ThemeArrangementTests
{
   private static T Read<T>(string fixture, JsonTypeInfo<T> type)
   {
      using var file = typeof(ThemeArrangementTests).Assembly.GetManifestResourceStream($"Music.{fixture}.json")
         ?? throw new FileNotFoundException(fixture);
      return JsonSerializer.Deserialize(file, type)!;
   }

   private static readonly MusicJsonContext Json = MusicJsonContext.Default;
   private static ThemeArrangement Generate() => ThemeArrangement.Create(Read("two-bar-motif-r1", Json.MusicalDocument),
      Read("two-bar-motif-variation", Json.RhythmVariationQuery));

   /// <summary>Reconstructs 176 absolute MIDI events and all 128 melody origins from the independent source scores.</summary>
   [Fact]
   public void FourSectionsMatchTheWrittenScoreByEventId()
   {
      var arrangement = Generate();
      var saved = JsonSerializer.Serialize(arrangement, Json.ThemeArrangement);
      Assert.Equal(saved, JsonSerializer.Serialize(Generate(), Json.ThemeArrangement));
      arrangement = JsonSerializer.Deserialize(saved, Json.ThemeArrangement)!;
      var document = arrangement.Document;
      Assert.Equal(("four-section-theme", 1, 480), (document.DocumentId, document.Revision, document.TicksPerQuarter));
      Assert.Equal(new TempoChange(0, 120), Assert.Single(document.TempoMap));
      Assert.Equal(new MeterChange(0, 4, 4), Assert.Single(document.MeterMap));
      Assert.Equal(new KeyChange(0, "C", "major"), Assert.Single(document.KeyMap));
      Assert.Equal(new[] { new MusicalVoice("lead", "melody", 1), new("bass", "bass", 2), new("pad", "harmony", 3) }, document.Voices.ToArray());
      var preview = DocumentReview.Preview(document, TestContext.Current.CancellationToken).Events.ToDictionary(n => n.EventId);
      var origins = arrangement.MelodyOrigins.ToDictionary(o => o.EventId);
      Assert.Equal(176, preview.Count);
      Assert.Equal(128, origins.Count);
      Assert.Equal(61440, preview.Values.Max(n => n.Tick + n.DurationTicks));
      Assert.Equal(64000d, document.DurationMilliseconds(0, 61440));
      var parts = document.Parts.ToDictionary(p => p.Id);
      Assert.Equal(8, parts.Count);
      string[] sections = ["intro", "theme", "development", "return"];
      Assert.Equal(sections, arrangement.Sections.Select(s => s.Id));
      int[] densities = [4, 5, 8, 5];
      string[][] active = [["lead"], ["lead", "bass"], ["lead", "bass", "pad"], ["lead", "bass"]];
      var first = Read("two-bar-motif-r1", Json.MusicalDocument).Notes.ToDictionary(n => n.Id);
      var second = Read("two-bar-motif-r2", Json.MusicalDocument).Notes.ToDictionary(n => n.Id);
      int[] bass = [36, 41, 43, 36];
      int[][] chords = [[48, 52, 55], [48, 53, 57], [50, 55, 59], [48, 52, 55]];
      for (int section = 0; section < 4; section++)
      {
         string name = sections[section];
         Assert.Equal((section * 8 + 1, section * 8 + 8), (arrangement.Sections[section].FirstBar, arrangement.Sections[section].LastBar));
         Assert.Equal(active[section], arrangement.Sections[section].VoiceIds.ToArray());
         foreach (string voice in active[section])
            Assert.Equal(new MusicalPart($"{name}.{voice}", voice, section * 15360, (section + 1) * 15360), parts[$"{name}.{voice}"]);
         for (int bar = section * 8 + 1; bar <= section * 8 + 8; bar++)
         {
            int tick = (bar - 1) * 1920;
            int phase = (bar - 1) % 4;
            Assert.Equal(densities[section], preview.Values.Count(n => n.Tick >= tick && n.Tick < tick + 1920));
            for (int slot = 1; slot <= 4; slot++)
            {
               string id = $"b{bar:D2}.lead.{slot}";
               string sourceId = $"m{(phase % 2 * 4 + slot):D2}";
               var original = (phase < 2 ? first : second)[sourceId];
               Assert.Equal(new MidiPreviewNote(id, name + ".lead", "lead", 1, original.Pitch, original.Velocity,
                  tick + original.OffsetTick - phase % 2 * 1920, original.DurationTicks), preview[id]);
               var source = new PhraseEventOrigin((phase < 2 ? "proposal." : "response.") + sourceId,
                  "two-bar-motif", phase < 2 ? 1 : 2, sourceId);
               Assert.Equal(new ArrangementOrigin(id, (bar - 1) / 4 + 1, source), origins[id]);
            }
            if (bar >= 9)
            {
               string id = $"b{bar:D2}.bass.1";
               Assert.Equal(new MidiPreviewNote(id, name + ".bass", "bass", 2, bass[phase], 76, tick, 1920), preview[id]);
            }
            if (bar is >= 17 and <= 24)
               for (int slot = 1; slot <= 3; slot++)
               {
                  string id = $"b{bar:D2}.pad.{slot}";
                  Assert.Equal(new MidiPreviewNote(id, "development.pad", "pad", 3, chords[phase][slot - 1], 60, tick, 1920), preview[id]);
               }
         }
      }
   }

   /// <summary>Checks the full serialized revision and the independent document diff for exactly six changed velocities.</summary>
   [Fact]
   public void OnlySixPadVelocitiesChangeAcrossTheTwoRevisions()
   {
      var first = Generate();
      var original = JsonSerializer.Serialize(first, Json.ThemeArrangement);
      Assert.Equal(new VelocityScope("pad", 23, 24), first.EditableVelocity);
      var request = Read("four-section-pad-velocity", Json.VelocityEdit);
      var second = first.ReviseVelocity(request);
      var diff = DocumentReview.Compare(first.Document, second.Document, TestContext.Current.CancellationToken);
      Assert.Empty(diff["documentChanges"]!.AsObject());
      var edits = diff["events"]!.AsArray();
      string[] targets = ["b23.pad.1", "b23.pad.2", "b23.pad.3", "b24.pad.1", "b24.pad.2", "b24.pad.3"];
      Assert.Equal(targets, edits.Select(e => (string?)e!["eventId"]));
      foreach (var edit in edits)
      {
         Assert.Equal("modified", (string?)edit!["kind"]);
         Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""{"velocity":{"before":60,"after":68}}"""), edit["fields"]));
      }
      var expected = JsonNode.Parse(original)!;
      expected["document"]!["revision"] = 2;
      foreach (var note in expected["document"]!["notes"]!.AsArray())
         if (targets.Contains((string)note!["id"]!)) note["velocity"] = 68;
      Assert.True(JsonNode.DeepEquals(expected, JsonSerializer.SerializeToNode(second, Json.ThemeArrangement)));
      Assert.Equal(original, JsonSerializer.Serialize(first, Json.ThemeArrangement));
      Assert.Same(second, second.ReviseVelocity(request));
   }

   /// <summary>A valid pad edit followed by a locked bass edit rejects the whole batch and retains the original revision.</summary>
   [Fact]
   public void LockedBassRejectsEvenThePrecedingValidPadEdit()
   {
      var first = Generate();
      var original = JsonSerializer.Serialize(first, Json.ThemeArrangement);
      var request = Read("four-section-locked-bass", Json.VelocityEdit);
      Assert.Equal(new[] { "b23.pad.1", "b23.bass.1" }, request.EventIds.ToArray());
      var error = Assert.Throws<ArgumentException>(() => first.ReviseVelocity(request));
      Assert.Contains("b23.bass.1", error.Message);
      Assert.Contains("locked voice 'bass'", error.Message);
      Assert.Equal(original, JsonSerializer.Serialize(first, Json.ThemeArrangement));
   }

   /// <summary>Rejects pad notes before the editable range even when the requested velocity already matches.</summary>
   [Fact]
   public void MatchingVelocityDoesNotBypassTheBarScope()
   {
      var first = Generate();
      var error = Assert.Throws<ArgumentException>(() => first.ReviseVelocity(new(60, ["b22.pad.3"])));
      Assert.Contains("b22.pad.3", error.Message);
      Assert.Contains("23..24", error.Message);
   }

   /// <summary>Reads the transition back in absolute ticks and checks the sounding voices on both sides of the return.</summary>
   [Theory]
   [InlineData(false, 2, 60)]
   [InlineData(true, 3, 68)]
   public void ReturnTransitionMatchesTheScoreAtTick46080(bool usePadRevision, int revision, int padVelocity)
   {
      var source = Generate();
      if (usePadRevision) source = source.ReviseVelocity(Read("four-section-pad-velocity", Json.VelocityEdit));
      var transition = source.ApplyReturnTransition();
      var saved = JsonSerializer.Serialize(transition, Json.ThemeArrangement);
      var restored = JsonSerializer.Deserialize(saved, Json.ThemeArrangement)!;
      Assert.Equal(revision, restored.Document.Revision);
      var preview = DocumentReview.Preview(restored.Document, TestContext.Current.CancellationToken).Events;
      var byId = preview.ToDictionary(n => n.EventId);
      Assert.Equal(178, byId.Count);
      Assert.Equal(new MidiPreviewNote("b24.bass.1", "development.bass", "bass", 2, 36, 76, 44160, 960), byId["b24.bass.1"]);
      Assert.Equal(new MidiPreviewNote("b24.bass.2", "development.bass", "bass", 2, 38, 76, 45120, 480), byId["b24.bass.2"]);
      Assert.Equal(new MidiPreviewNote("b24.bass.3", "development.bass", "bass", 2, 43, 76, 45600, 480), byId["b24.bass.3"]);
      Assert.Equal(new MidiPreviewNote("b25.bass.1", "return.bass", "bass", 2, 36, 76, 46080, 1920), byId["b25.bass.1"]);
      int[] pitches = [48, 52, 55];
      for (int i = 0; i < pitches.Length; i++)
      {
         string id = $"b24.pad.{i + 1}";
         Assert.Equal(new MidiPreviewNote(id, "development.pad", "pad", 3, pitches[i], padVelocity, 44160, 1440), byId[id]);
      }

      string[] SoundingAt(int tick) => [.. preview.Where(n => n.Tick <= tick && tick < n.Tick + n.DurationTicks)
         .Select(n => n.EventId).Order(StringComparer.Ordinal)];
      Assert.Equal(new[] { "b24.bass.2", "b24.lead.3", "b24.pad.1", "b24.pad.2", "b24.pad.3" }, SoundingAt(45599));
      Assert.Equal(new[] { "b24.bass.3", "b24.lead.4" }, SoundingAt(45600));
      Assert.Equal(new[] { "b24.bass.3", "b24.lead.4" }, SoundingAt(46079));
      Assert.Equal(new[] { "b25.bass.1", "b25.lead.1" }, SoundingAt(46080));
      Assert.Equal(61440, preview.Max(n => n.Tick + n.DurationTicks));
      Assert.Same(restored, restored.ApplyReturnTransition());
   }

   /// <summary>Compares all 128 melody events and their origins and accounts for every difference from revision two.</summary>
   [Fact]
   public void ReturnTransitionPreservesTheMelodyAndOnlyEditsBar24Accompaniment()
   {
      var source = Generate().ReviseVelocity(Read("four-section-pad-velocity", Json.VelocityEdit));
      string original = JsonSerializer.Serialize(source, Json.ThemeArrangement);
      var result = source.ApplyReturnTransition();
      var token = TestContext.Current.CancellationToken;
      MidiPreviewNote[] Melody(MusicalDocument document) => [.. DocumentReview.Preview(document, token).Events
         .Where(note => note.VoiceId == "lead").OrderBy(note => note.EventId, StringComparer.Ordinal)];
      var melody = Melody(source.Document);
      Assert.Equal(128, melody.Length);
      Assert.Equal(melody, Melody(result.Document));
      Assert.Equal(source.MelodyOrigins.ToArray(), result.MelodyOrigins.ToArray());
      Assert.Equal(source.Sections, result.Sections);
      Assert.Equal(source.EditableVelocity, result.EditableVelocity);

      var diff = DocumentReview.Compare(source.Document, result.Document, token);
      Assert.Empty(diff["documentChanges"]!.AsObject());
      var events = diff["events"]!.AsArray();
      Assert.Equal(new[] { "b24.bass.1", "b24.bass.2", "b24.bass.3", "b24.pad.1", "b24.pad.2", "b24.pad.3" },
         events.Select(e => (string?)e!["eventId"]));
      Assert.Equal(new[] { "modified", "added", "added", "modified", "modified", "modified" }, events.Select(e => (string?)e!["kind"]));
      foreach (var e in events.Where(e => (string?)e!["kind"] == "modified"))
      {
         var field = Assert.Single(e!["fields"]!.AsObject());
         Assert.Equal("durationTicks", field.Key);
         Assert.Equal(1920, (int)field.Value!["before"]!);
         Assert.Equal((string?)e["eventId"] == "b24.bass.1" ? 960 : 1440, (int)field.Value["after"]!);
      }
      Assert.Equal(original, JsonSerializer.Serialize(source, Json.ThemeArrangement));
   }
}
