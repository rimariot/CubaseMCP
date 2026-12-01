// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Verifies the four-bar phrase, its event origins and a response-only edit against the motif scores.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the proposal and response using only embedded scores and the offline music engine.</summary>
public sealed class PhraseAssemblyTests
{
   private static Stream Fixture(string suffix) => typeof(PhraseAssemblyTests).Assembly
      .GetManifestResourceStream($"Music.two-bar-motif-{suffix}.json") ?? throw new FileNotFoundException(suffix);

   private static MusicalDocument ReadRevision(int revision)
   {
      using var file = Fixture($"r{revision}");
      return MusicalDocument.Read(file);
   }

   /// <summary>Resolves each serialized event to its exact source revision and verifies its score at the absolute position.</summary>
   [Fact]
   public void FourBarsContainAllSixteenEventsWithTheirOrigins()
   {
      var motif = ReadRevision(1);
      using var queryFile = Fixture("variation");
      var query = JsonSerializer.Deserialize(queryFile, MusicJsonContext.Default.RhythmVariationQuery)!;
      var variant = RhythmVariation.Apply(motif, query).Document;
      var result = PhraseAssembly.Create(motif, variant);
      var type = MusicJsonContext.Default.AssembledPhrase;
      var phrase = JsonSerializer.Deserialize(JsonSerializer.Serialize(result, type), type)!;
      var document = phrase.Document;
      var score = document.ToScoreNotes();
      var origins = phrase.Origins.ToDictionary(origin => origin.EventId);
      Assert.Equal(16, score.Count);
      Assert.Equal(16, origins.Count);
      Assert.Equal(1, document.Revision);
      Assert.NotEqual(motif.DocumentId, document.DocumentId);
      Assert.Equal(motif.TempoMap.ToArray(), document.TempoMap.ToArray());
      Assert.Equal(motif.MeterMap.ToArray(), document.MeterMap.ToArray());
      Assert.Equal(motif.KeyMap.ToArray(), document.KeyMap.ToArray());
      Assert.Equal(new[] { new MusicalPart("proposal", "lead", 0, 3840), new MusicalPart("response", "lead", 3840, 7680) },
         document.Parts.ToArray());
      Assert.Equal(8000d, document.DurationMilliseconds(0, 7680));

      var expectedResponse = ReadRevision(2);
      var notes = document.Notes.ToDictionary(note => note.Id);
      foreach (var (part, source, start) in new[] { ("proposal", motif, 0), ("response", expectedResponse, 3840) })
      {
         var originalScore = source.ToScoreNotes();
         for (int i = 1; i <= 8; i++)
         {
            string sourceId = $"m{i:00}";
            string id = $"{part}.{sourceId}";
            Assert.Equal(part, notes[id].PartId);
            Assert.Equal(new PhraseEventOrigin(id, "two-bar-motif", source.Revision, sourceId), origins[id]);
            var expected = originalScore[sourceId];
            Assert.Equal(expected with { Tick = start + expected.Tick }, score[id]);
         }
      }
      Assert.Equal(3840, score["response.m01"].Tick);
      Assert.Equal(7680, score["response.m08"].Tick + score["response.m08"].Duration);
   }

   /// <summary>Revises the response in the assembled score, checking all sixteen IDs and both sides of the edited boundary.</summary>
   [Fact]
   public void RevisingTheResponsePreservesEveryProposalEventById()
   {
      var phrase = PhraseAssembly.Create(ReadRevision(1), ReadRevision(2));
      var before = phrase.Document.ToScoreNotes();
      var revision = RhythmVariation.Apply(phrase.Document, new(-120, [new("response.m01", "response.m02")]));
      var after = revision.Document.ToScoreNotes();
      Assert.Equal(phrase.Document.DocumentId, revision.Document.DocumentId);
      Assert.Equal(2, revision.Document.Revision);
      Assert.Equal(16, after.Count);
      Assert.Equal(new[] { "response.m01", "response.m02" }, revision.Changes.Select(change => change.EventId));
      var revisedNotes = revision.Document.Notes.ToDictionary(note => note.Id);
      foreach (var note in phrase.Document.Notes.Where(note => note.PartId == "proposal"))
         Assert.Equal(note, revisedNotes[note.Id]);
      foreach (var origin in phrase.Origins)
      {
         var note = before[origin.EventId];
         var expected = origin.EventId switch
         {
            "response.m01" => note with { Duration = 600 },
            "response.m02" => note with { Tick = 4440, Duration = 360 },
            _ => note
         };
         Assert.Equal(expected, after[origin.EventId]);
      }
   }

   /// <summary>Links a reordered later source revision by identity and normalizes a translated motif to the phrase start.</summary>
   [Fact]
   public void OriginsFollowIdsAndTheActualSourceRevision()
   {
      var motif = ReadRevision(1);
      motif = motif with { Parts = [new("theme", "lead", 1920, 5760)] };
      var variant = ReadRevision(2) with { Parts = motif.Parts };
      var later = RhythmVariation.Apply(variant, new(-120, [new("m01", "m02")])).Document;
      var phrase = PhraseAssembly.Create(motif, later with { Notes = [.. later.Notes.Reverse()] });
      var score = phrase.Document.ToScoreNotes();
      var origins = phrase.Origins.ToDictionary(origin => origin.EventId);
      foreach (var note in later.Notes)
      {
         string id = "response." + note.Id;
         Assert.Equal(new PhraseEventOrigin(id, later.DocumentId, 3, note.Id), origins[id]);
         Assert.Equal(3840 + note.OffsetTick, score[id].Tick);
         Assert.Equal(note.DurationTicks, score[id].Duration);
      }
      Assert.Equal(0, score["proposal.m01"].Tick);
   }

   /// <summary>Rejects unrelated documents, stale revisions and source IDs that cannot describe the rhythmic response.</summary>
   [Theory]
   [InlineData("document")]
   [InlineData("revision")]
   [InlineData("id")]
   [InlineData("pitch")]
   public void IncompatibleSourcesCannotProduceAPhrase(string field)
   {
      var motif = ReadRevision(1);
      var variant = ReadRevision(2);
      var first = variant.Notes[0];
      variant = field switch
      {
         "document" => variant with { DocumentId = "other" },
         "revision" => variant with { Revision = 1 },
         "id" => variant with { Notes = variant.Notes.SetItem(0, first with { Id = "missing" }) },
         "pitch" => variant with { Notes = variant.Notes.SetItem(0, first with { Pitch = first.Pitch + 1 }) },
         _ => throw new ArgumentOutOfRangeException(nameof(field))
      };
      Assert.Throws<ArgumentException>(() => PhraseAssembly.Create(motif, variant));
   }
}
