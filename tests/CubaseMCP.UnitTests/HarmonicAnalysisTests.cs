// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Verifies harmonic hypotheses, evidence attribution and ambiguity on Artist fixtures and short scores.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks key estimation and evidence-based progression analysis without Cubase or MIDI ports.</summary>
public sealed class HarmonicAnalysisTests
{
   private static MusicalDocument Fixture(string name)
   {
      using var file = typeof(HarmonicAnalysisTests).Assembly.GetManifestResourceStream("Music." + name + ".json")!;
      return MusicalDocument.Read(file);
   }

   private static MusicalDocument Score(params MusicalNote[] notes) => new(1, "example", 1, "Caso sintetico", 480,
      [new(0, 120)], [new(0, 4, 4)], [new(0, "C", "major")],
      [new("h", "chords", 1), new("b", "bass", 2), new("m", "melody", 3)],
      [new("h", "h", 0, 9000), new("b", "b", 0, 9000), new("m", "m", 0, 9000)], [.. notes]);

   private static HarmonyReport Phrase(MusicalDocument document) => HarmonicAnalysis.Analyze(document, 30720, 42240);
   private static string Json(HarmonyReport report) => JsonSerializer.Serialize(report, MusicJsonContext.Default.HarmonyReport);

   /// <summary>Resolves all forty IDs and the bass of each bar; changing velocity leaves the entire reading identical.</summary>
   [Fact]
   public void ReopenedPhraseHasFourSupportedChordsAndADominantReturn()
   {
      var doc = Fixture("phrase-r2");
      var report = Phrase(doc);
      var before = Phrase(Fixture("phrase-r1"));
      Assert.Equal(Json(report), Json(before with { Revision = 2 }));
      Assert.Equal("inferredFromMidi", report.ChordSpellingSource);
      var section = Assert.Single(report.Sections);
      Assert.Equal("declared", section.KeyStatus);
      var reading = Assert.Single(section.Readings);
      Assert.Equal(("C", "major"), (reading.Tonic, reading.Mode));
      Assert.Equal(new[] { "I", "IV", "V", "I" }, reading.Progression.Select(p => p.Roman));
      Assert.Equal(new long[] { 18, 19, 20, 21 }, reading.Progression.Select(p => p.Bar));
      Assert.Equal(new[] { false, false, false, true }, reading.Progression.Select(p => p.DominantToTonic));
      string[] roots = ["C", "F", "G", "C"], functions = ["tonic", "predominant", "dominant", "tonic"];
      int[] bass = [48, 53, 55, 48];
      for (int i = 0; i < reading.Progression.Length; i++)
      {
         var change = reading.Progression[i];
         var first = section.Frames[change.FirstFrame];
         Assert.Equal((i + 18L, 1, bass[i]), (first.Bar, first.Beat, first.BassPitch));
         Assert.Equal($"bass-{i * 4 + 1:D2}", Assert.Single(first.BassIds));
         var group = section.Frames[change.FirstFrame..(change.LastFrame + 1)];
         Assert.Equal(10, group.SelectMany(f => f.Notes).DistinctBy(n => n.Id).Count());
         foreach (var analysis in reading.Frames[change.FirstFrame..(change.LastFrame + 1)])
         {
            Assert.Equal("supported", analysis.Status);
            var chord = Assert.Single(analysis.Candidates);
            Assert.Equal((roots[i], "Major", 0, functions[i]), (chord.Root, chord.Quality, chord.Inversion, chord.Function));
         }
      }
      Assert.Equal(doc.Notes.Select(n => n.Id).Order(), section.Frames.SelectMany(f => f.Notes).Select(n => n.Id).Distinct().Order());
      Assert.Equal(Json(report), Json(Phrase(doc with { Notes = [.. doc.Notes.Reverse()], Parts = [.. doc.Parts.Reverse()] })));
   }

   /// <summary>Supports the estimated tonic with pitch coverage, opening and closing bass and the final fifth approach.</summary>
   [Theory]
   [InlineData(0, "C")]
   [InlineData(2, "D")]
   public void KeyEstimationSurvivesTranspositionAndReportsItsEvidence(int semitones, string tonic)
   {
      var doc = Fixture("phrase-r2");
      var moved = doc with { Notes = [.. doc.Notes.Select(n => n with { Pitch = n.Pitch + semitones })], KeyMap = [] };
      var section = Assert.Single(Phrase(moved).Sections);
      Assert.Equal("estimated", section.KeyStatus);
      Assert.Null(section.DeclaredKey);
      var first = section.Keys[0];
      Assert.Equal((tonic, "major", 28), (first.Tonic, first.Mode, first.Score));
      Assert.True(first.Score > section.Keys[1].Score);
      Assert.Equal(40, first.InScaleIds.Length);
      Assert.Empty(first.OutsideScaleIds);
      Assert.Contains("bass-01", first.OpeningTonicIds);
      Assert.Contains("bass-16", first.ClosingTonicIds);
      Assert.Contains("bass-12", first.ApproachFromFifthIds);
      Assert.Equal(section.Keys.Select(k => k.Score).OrderDescending(), section.Keys.Select(k => k.Score));
      var progression = Assert.Single(section.Readings).Progression;
      Assert.Equal(semitones == 0 ? ["C", "F", "G", "C"] : new[] { "D", "G", "A", "D" }, progression.Select(p => p.Root));
      Assert.Equal(new[] { "I", "IV", "V", "I" }, progression.Select(p => p.Roman));
      var declared = Assert.Single(Phrase(moved with { KeyMap = [new(0, tonic, "major")] }).Sections);
      Assert.Equal(progression, Assert.Single(declared.Readings).Progression);
      Assert.Equal(Json(Phrase(moved)), Json(Phrase(moved with { Notes = [.. moved.Notes.Reverse()] })));
   }

   /// <summary>Retains competing tonal readings and names the missing note in both major and minor completions.</summary>
   [Fact]
   public void TwoPitchesDoNotDetermineOneChordOrKey()
   {
      var doc = Fixture("phrase-dyad");
      var section = Assert.Single(Phrase(doc).Sections);
      Assert.Equal("ambiguous", section.KeyStatus);
      Assert.True(section.Readings.Length > 1);
      var reading = Assert.Single(section.Readings, r => r.Tonic == "C" && r.Mode == "major");
      var frame = Assert.Single(section.Frames);
      Assert.Equal(new[] { "chord-01", "chord-02" }, frame.Notes.Select(n => n.Id));
      Assert.Empty(reading.Progression);
      var result = Assert.Single(reading.Frames);
      Assert.Equal("ambiguous", result.Status);
      var c = Assert.Single(result.Candidates, c => c.Root == "C" && c.Quality == "Major");
      var a = Assert.Single(result.Candidates, c => c.Root == "A" && c.Quality == "Minor");
      Assert.Equal(("G", 0), (Assert.Single(c.MissingTones), c.Inversion));
      Assert.Equal(("A", 1), (Assert.Single(a.MissingTones), a.Inversion));
      Assert.True(c.Score > a.Score);
   }

   /// <summary>Uses the written key even when contrary evidence exists and recognizes a chromatic complete chord.</summary>
   [Fact]
   public void DeclaredKeyIsNotReplacedByABetterFittingEstimate()
   {
      var doc = Score(new("d", "h", 0, 480, 62, 70), new("f#", "h", 0, 480, 66, 70),
         new("a", "h", 0, 480, 69, 70), new("c", "b", 0, 480, 48, 70));
      var section = HarmonicAnalysis.Analyze(doc, 0, 480).Sections[0];
      Assert.Equal("declared", section.KeyStatus);
      Assert.Equal("f#", Assert.Single(Assert.Single(section.Keys).OutsideScaleIds));
      var chord = Assert.Single(section.Readings[0].Frames[0].Candidates);
      Assert.Equal(("D", "DominantSeventh", "C2", 3, false), (chord.Root, chord.Quality, chord.Bass, chord.Inversion, chord.Diatonic));
      Assert.Equal(new[] { "D", "F#", "A", "C" }, chord.Tones);
      Assert.Equal("undetermined", chord.Function);
   }

   /// <summary>A root-position preference cannot resolve a symmetric augmented triad or bridge an ambiguous passage.</summary>
   [Fact]
   public void UncertainFrameInterruptsTheDominantReturnWithinOneBar()
   {
      var doc = Score(new("g", "h", 0, 480, 55, 60), new("b", "h", 0, 480, 59, 60), new("d", "h", 0, 480, 62, 60),
         new("c+", "h", 480, 480, 60, 60), new("e+", "h", 480, 480, 64, 60), new("g#", "h", 480, 480, 68, 60),
         new("c", "h", 960, 480, 60, 60), new("e", "h", 960, 480, 64, 60), new("sol", "h", 960, 480, 67, 60));
      var section = HarmonicAnalysis.Analyze(doc, 0, 1440).Sections[0];
      var reading = section.Readings[0];
      Assert.Equal(new[] { 1, 2, 3 }, section.Frames.Select(f => f.Beat));
      Assert.Equal("ambiguous", reading.Frames[1].Status);
      Assert.Equal(3, reading.Frames[1].Candidates.Length);
      Assert.All(reading.Frames[1].Candidates, c => Assert.Equal("Augmented", c.Quality));
      Assert.Equal(new[] { "V", "I" }, reading.Progression.Select(p => p.Roman));
      Assert.False(reading.Progression[1].DominantToTonic);
   }

   /// <summary>Anchors the tolerance to the first onset and honors half-open windows and note releases.</summary>
   [Fact]
   public void NearbyAttacksCannotChainOrCrossARelease()
   {
      var doc = Score(new("c", "h", 100, 100, 60, 70), new("e", "h", 103, 97, 64, 70),
         new("g", "h", 106, 92, 67, 70), new("b", "h", 200, 1, 71, 70), new("d", "h", 201, 60, 74, 70));
      var section = HarmonicAnalysis.Analyze(doc, 100, 202).Sections[0];
      Assert.Equal(new[] { 100, 106, 200, 201 }, section.Frames.Select(f => f.Tick));
      Assert.Equal(103, section.Frames[0].SampleTick);
      Assert.Equal("ambiguous", section.Readings[0].Frames[0].Status);
      Assert.Equal("supported", section.Readings[0].Frames[1].Status);
      Assert.Equal("b", Assert.Single(section.Frames[2].Notes).Id);
      var held = HarmonicAnalysis.Analyze(doc, 198, 200).Sections[0].Frames;
      Assert.Equal(new[] { "c", "e" }, Assert.Single(held).Notes.Select(n => n.Id));
   }

   /// <summary>Attributes doublings to their individual events and sets aside a supported off-beat passing tone.</summary>
   [Fact]
   public void DoubledInvertedChordKeepsThePassingMotionAuditable()
   {
      var doc = Score(new("e", "b", 0, 480, 52, 50), new("c", "h", 0, 480, 60, 50),
         new("g", "h", 0, 480, 67, 50), new("mc", "m", 0, 120, 72, 50),
         new("md", "m", 120, 120, 74, 50), new("me", "m", 240, 240, 76, 50));
      var section = HarmonicAnalysis.Analyze(doc, 0, 480).Sections[0];
      var passing = Assert.Single(section.Frames[1].PossiblePassingNotes);
      Assert.Equal(("mc", "md", "me"), (passing.FromId, passing.Note.Id, passing.ToId));
      Assert.Equal("e", Assert.Single(section.Frames[1].BassIds));
      Assert.Equal(4, section.Frames[0].Notes.Length);
      var change = Assert.Single(section.Readings[0].Progression);
      Assert.Equal((0, 2, "I"), (change.FirstFrame, change.LastFrame, change.Roman));
      Assert.All(section.Readings[0].Frames, f => Assert.Equal(1, Assert.Single(f.Candidates).Inversion));
      // The window omits the resolving melodic E, so D must remain explicit in the vertical reading.
      var clipped = HarmonicAnalysis.Analyze(doc, 0, 240).Sections[0].Frames[1];
      Assert.Empty(clipped.PossiblePassingNotes);
      Assert.Contains(clipped.Notes, n => n.Id == "md");
   }

   /// <summary>Re-evaluates held notes at key and meter changes and locates bar three after one bar of 3/4.</summary>
   [Fact]
   public void HeldEvidenceRespectsMeterAndDeclaredKeyChanges()
   {
      var doc = Score(new("d", "h", 1900, 1600, 62, 64), new("f#", "h", 1900, 1600, 66, 64), new("a", "h", 1900, 1600, 69, 64))
         with { MeterMap = [new(0, 4, 4), new(1920, 3, 4)], KeyMap = [new(0, "C", "major"), new(3360, "G", "major")] };
      var sections = HarmonicAnalysis.Analyze(doc, 1900, 3500).Sections;
      Assert.Equal(2, sections.Length);
      Assert.Equal((1920, 2L, 1), (sections[0].Frames[1].Tick, sections[0].Frames[1].Bar, sections[0].Frames[1].Beat));
      var last = Assert.Single(sections[1].Frames);
      Assert.Equal((3360, 3L, 1), (last.Tick, last.Bar, last.Beat));
      Assert.Equal("II", Assert.Single(sections[0].Readings[0].Progression).Roman);
      Assert.Equal("V", Assert.Single(sections[1].Readings[0].Progression).Roman);
   }

   /// <summary>Leaves silence and isolated pitches undetermined and rejects invalid windows or unsupported declarations.</summary>
   [Fact]
   public void AbsenceOfEvidenceIsExplicit()
   {
      var doc = Score(new MusicalNote("one", "h", 0, 480, 60, 70)) with { KeyMap = [] };
      var silent = HarmonicAnalysis.Analyze(doc, 480, 481).Sections[0];
      Assert.Equal("indeterminate", silent.KeyStatus);
      Assert.Empty(silent.Frames);
      var only = HarmonicAnalysis.Analyze(doc, 0, 1).Sections[0];
      Assert.Equal("indeterminate", only.KeyStatus);
      Assert.Empty(only.Readings);
      Assert.Equal("one", Assert.Single(Assert.Single(only.Frames).Notes).Id);
      Assert.Throws<ArgumentException>(() => HarmonicAnalysis.Analyze(doc, 1, 1));
      Assert.Throws<ArgumentException>(() => HarmonicAnalysis.Analyze(doc, -1, 5));
      Assert.Throws<ArgumentException>(() => HarmonicAnalysis.Analyze(doc with { KeyMap = [new(0, "C", "unknown")] }, 0, 480));
   }
}
