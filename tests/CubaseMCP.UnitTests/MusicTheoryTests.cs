// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Checks spelled intervals, scale degrees, chord quality and inversion against independent musical examples.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Exercises pitch spelling, inversion and reversible transposition without a DAW.</summary>
public sealed class MusicTheoryTests
{
   private static MusicalScale Scale(string tonic, string mode) => new(SpelledPitch.Parse(tonic), ScalePattern.Find(mode)!);
   private static TertianChord Identify(string tones) => TertianChord.Identify(tones.Split(' ').Select(SpelledPitch.Parse));
   private static string Spelling(IEnumerable<SpelledPitch> tones) => string.Join(" ", tones);

   /// <summary>Distinguishes staff distance from chromatic distance, including compound and descending intervals.</summary>
   [Theory]
   [InlineData("C3", "C#3", 0, 1)]
   [InlineData("C3", "Db3", 1, 1)]
   [InlineData("C#3", "Db3", 1, 0)]
   [InlineData("C3", "F#3", 3, 6)]
   [InlineData("C3", "Gb3", 4, 6)]
   [InlineData("B#2", "C3", 1, 0)]
   [InlineData("Cb3", "B2", -1, 0)]
   [InlineData("F#4", "D3", -9, -16)]
   public void IntervalRetainsBothWrittenAndSoundingDistance(string start, string end, int letters, int semitones)
   {
      var from = SpelledPitch.Parse(start);
      var to = SpelledPitch.Parse(end);
      var interval = MusicalInterval.Between(from, to);
      Assert.Equal(new(letters, semitones), interval);
      Assert.Equal(end, from.Transpose(interval).ToString());
      Assert.Equal(from, to.Transpose(interval.Reverse()));
      Assert.Equal(interval.Reverse(), MusicalInterval.Between(to, from));
   }

   /// <summary>Checks every MIDI starting pitch, exact spelling on return, and explicit range errors at either end.</summary>
   [Fact]
   public void DirectedTranspositionIsReversibleThroughoutMidiRange()
   {
      string[] names = ["C", "Db", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];
      MusicalInterval[] intervals = [new(0, 1), new(1, 0), new(2, 3), new(4, 7), new(8, 14), new(-3, -5), new(-7, -12)];
      for (int midi = 0; midi <= 127; midi++)
      {
         var pitch = SpelledPitch.Parse(names[midi % 12] + (midi / 12 - 2));
         Assert.Equal(midi, pitch.Midi);
         foreach (var interval in intervals)
         {
            int target = midi + interval.Semitones;
            if (target is < 0 or > 127)
               Assert.Contains("pitch_out_of_range", Assert.Throws<ArgumentOutOfRangeException>(() => pitch.Transpose(interval)).Message);
            else
            {
               var moved = pitch.Transpose(interval);
               Assert.Equal(target, moved.Midi);
               Assert.Equal(interval, MusicalInterval.Between(pitch, moved));
               Assert.Equal(pitch, moved.Transpose(interval.Reverse()));
            }
         }
      }
   }

   /// <summary>Preserves the supplied accidental in enharmonic keys and at an octave boundary.</summary>
   [Fact]
   public void EnharmonicKeysHaveDistinctSpellings()
   {
      var sharp = Scale("C#3", "major");
      var flat = Scale("Db3", "major");
      Assert.Equal(61, sharp.Tonic.Midi);
      Assert.NotEqual(sharp.Tonic.Name, flat.Tonic.Name);
      Assert.Equal("C#3 D#3 E#3 F#3 G#3 A#3 B#3", Spelling(sharp.Tones));
      Assert.Equal("Db3 Eb3 F3 Gb3 Ab3 Bb3 C4", Spelling(flat.Tones));
      Assert.Equal(sharp.Tones.Select(n => n.Midi), flat.Tones.Select(n => n.Midi));
      Assert.Equal(flat.Tones.ToArray(), sharp.Transpose(new(1, 0)).Tones.ToArray());
      var c = Scale("C3", "major");
      Assert.Equal(new ScaleDegree(1, 1), c.DegreeOf(sharp.Tonic.Name));
      Assert.Equal(new ScaleDegree(2, -1), c.DegreeOf(flat.Tonic.Name));
      Assert.Equal("F##3", SpelledPitch.Parse("E#3").Transpose(new(1, 2)).ToString());
   }

   /// <summary>Checks the raised leading tone of harmonic minor and the fixed jazz melodic minor in both directions.</summary>
   [Fact]
   public void MinorScalesSpellTheSixthAndSeventhExplicitly()
   {
      var harmonic = Scale("A3", "harmonic_minor");
      Assert.Equal("A3 B3 C4 D4 E4 F4 G#4", Spelling(harmonic.Tones));
      Assert.Equal("G#4", harmonic.ToneAt(7).ToString());
      var melodic = Scale("A3", "melodic_minor");
      Assert.Equal("A3 B3 C4 D4 E4 F#4 G#4", Spelling(melodic.Tones));
      Assert.Equal("A3 G#3 F#3 E3 D3 C3 B2 A2", Spelling(Enumerable.Range(0, 8).Select(i => melodic.ToneAt(1 - i))));
   }

   /// <summary>Checks each composer's degree and every note of its closed triad against known semitone offsets.</summary>
   [Theory]
   [InlineData("major", "0 2 4 5 7 9 11", true)]
   [InlineData("natural_minor", "0 2 3 5 7 8 10", true)]
   [InlineData("dorian", "0 2 3 5 7 9 10", true)]
   [InlineData("mixolydian", "0 2 4 5 7 9 10", true)]
   [InlineData("harmonic_minor", "0 2 3 5 7 8 11", false)]
   [InlineData("melodic_minor", "0 2 3 5 7 9 11", false)]
   public void CompilerAndScaleRealizeTheExpectedDegrees(string mode, string offsets, bool published)
   {
      int[] steps = offsets.Split(' ').Select(int.Parse).ToArray();
      var scale = Scale("C3", mode);
      var input = JsonNode.Parse("""
         {"root":60,"progression":[1,2,3,4,5,6,7],"tracks":[{"channel":1,"role":"chords",
         "pattern":"X...............","velocity":78,"gateSteps":6}]}
         """)!;
      input["scale"] = mode;
      var expected = new List<ScoreNote>();
      for (int degree = 0; degree < 7; degree++)
      {
         var triad = TertianChord.FromDegree(scale, degree + 1, 3);
         int[] pitches = [.. new[] { degree, degree + 2, degree + 4 }.Select(i => 60 + steps[i % 7] + 12 * (i / 7))];
         Assert.Equal(pitches, triad.Tones.Select(note => note.Midi));
         Assert.Equal(new ScaleDegree(degree + 1, 0), scale.DegreeOf(triad.Root));
         Assert.True(triad.IsDiatonicIn(scale));
         expected.AddRange(pitches.Select(pitch => new ScoreNote(degree * 1920, 720, 1, pitch, 90)));
      }
      Assert.Equal(expected, Composition.Compile(input).Notes);
      if (published) Assert.Equal(expected, Composition.Compile(input, ComposerSchema.ScaleNames).Notes);
      else Assert.Throws<ArgumentException>(() => Composition.Compile(input, ComposerSchema.ScaleNames));
   }

   /// <summary>Finds the same written root in open, reordered and doubled voicings using the lowest sounding note.</summary>
   [Theory]
   [InlineData("C3 E3 G3", "C", "Major", "C3", 0)]
   [InlineData("E3 G3 C4", "C", "Major", "E3", 1)]
   [InlineData("E4 C4 G2 G3", "C", "Major", "G2", 2)]
   [InlineData("Ab3 C4 F4", "F", "Minor", "Ab3", 1)]
   [InlineData("E3 G#3 C4", "C", "Augmented", "E3", 1)]
   [InlineData("D4 F4 B4", "B", "Diminished", "D4", 1)]
   [InlineData("E3 G3 B3 C4", "C", "MajorSeventh", "E3", 1)]
   [InlineData("F3 B3 D4 G4", "G", "DominantSeventh", "F3", 3)]
   [InlineData("F3 A3 C4 D4", "D", "MinorSeventh", "F3", 1)]
   [InlineData("A3 C4 E4 G#4", "A", "MinorMajorSeventh", "A3", 0)]
   [InlineData("F3 A3 B3 D4", "B", "HalfDiminishedSeventh", "F3", 2)]
   [InlineData("D3 F3 Ab3 B3", "B", "DiminishedSeventh", "D3", 1)]
   [InlineData("C3 E3 G#3 B3", "C", "AugmentedMajorSeventh", "C3", 0)]
   [InlineData("C3 E3 G#3 Bb3", "C", "AugmentedSeventh", "C3", 0)]
   public void IdentifiesSpelledChordsAndInversions(string notes, string root, string quality, string bass, int inversion)
   {
      var chord = Identify(notes);
      Assert.Equal(root, chord.Root.ToString());
      Assert.Equal(quality, chord.Quality.ToString());
      Assert.Equal(bass, chord.Bass.ToString());
      Assert.Equal(inversion, chord.Inversion);
      Assert.Equal(notes.Split(' ').Length, chord.Tones.Length);
   }

   /// <summary>Checks all seventh qualities and bass members of the six harmonized scales against known degree sequences.</summary>
   [Theory]
   [InlineData("major", "MajorSeventh MinorSeventh MinorSeventh MajorSeventh DominantSeventh MinorSeventh HalfDiminishedSeventh")]
   [InlineData("natural_minor", "MinorSeventh HalfDiminishedSeventh MajorSeventh MinorSeventh MinorSeventh MajorSeventh DominantSeventh")]
   [InlineData("dorian", "MinorSeventh MinorSeventh MajorSeventh DominantSeventh MinorSeventh HalfDiminishedSeventh MajorSeventh")]
   [InlineData("mixolydian", "DominantSeventh MinorSeventh HalfDiminishedSeventh MajorSeventh MinorSeventh MinorSeventh MajorSeventh")]
   [InlineData("harmonic_minor", "MinorMajorSeventh HalfDiminishedSeventh AugmentedMajorSeventh MinorSeventh DominantSeventh MajorSeventh DiminishedSeventh")]
   [InlineData("melodic_minor", "MinorMajorSeventh MinorSeventh AugmentedMajorSeventh DominantSeventh DominantSeventh HalfDiminishedSeventh HalfDiminishedSeventh")]
   public void SeventhQualitiesAreIndependentOfInversion(string mode, string expectedQualities)
   {
      var scale = Scale("A2", mode);
      string[] qualities = expectedQualities.Split(' ');
      for (int degree = 1; degree <= 7; degree++)
      {
         for (int inversion = 0; inversion < 4; inversion++)
         {
            var chord = TertianChord.FromDegree(scale, degree, 4, inversion);
            Assert.Equal(qualities[degree - 1], chord.Quality.ToString());
            Assert.Equal(scale.ToneAt(degree).Name, chord.Root);
            Assert.Equal(scale.ToneAt(degree + 2 * inversion), chord.Bass);
            Assert.Equal(inversion, chord.Inversion);
         }
      }
   }

   /// <summary>Builds all four dominant seventh voicings and transposes their actual bass, degree and spelling.</summary>
   [Theory]
   [InlineData(0, "G3 B3 D4 F4")]
   [InlineData(1, "B3 D4 F4 G4")]
   [InlineData(2, "D4 F4 G4 B4")]
   [InlineData(3, "F4 G4 B4 D5")]
   public void TransposedSeventhsKeepTheirDegreeQualityAndInversion(int inversion, string voicing)
   {
      var c = Scale("C3", "major");
      var interval = new MusicalInterval(1, 2);
      var d = c.Transpose(interval);
      var chord = TertianChord.FromDegree(c, 5, 4, inversion);
      Assert.Equal(voicing, Spelling(chord.Tones));
      var transposed = chord.Transpose(interval);
      Assert.Equal("A", transposed.Root.ToString());
      Assert.Equal(ChordQuality.DominantSeventh, transposed.Quality);
      Assert.Equal(inversion, transposed.Inversion);
      Assert.Equal(new ScaleDegree(5, 0), d.DegreeOf(transposed.Root));
      Assert.Equal(TertianChord.FromDegree(d, 5, 4, inversion).Tones.ToArray(), transposed.Tones.ToArray());
      Assert.Equal(chord.Tones.ToArray(), transposed.Transpose(interval.Reverse()).Tones.ToArray());
      Assert.Equal(c.Tones.ToArray(), d.Transpose(interval.Reverse()).Tones.ToArray());
   }

   /// <summary>Distinguishes a chromatically altered root from an in-key root with a borrowed chord tone.</summary>
   [Theory]
   [InlineData("Db3 F3 Ab3", 2, -1, false)]
   [InlineData("F3 Ab3 C4", 4, 0, false)]
   [InlineData("D3 F#3 A3 C4", 2, 0, false)]
   [InlineData("D3 F3 A3 C4", 2, 0, true)]
   public void DegreeAndDiatonicMembershipAreIndependent(string notes, int degree, int alteration, bool diatonic)
   {
      var c = Scale("C3", "major");
      var chord = Identify(notes);
      Assert.Equal(new ScaleDegree(degree, alteration), c.DegreeOf(chord.Root));
      Assert.Equal(diatonic, chord.IsDiatonicIn(c));
   }

   /// <summary>Refuses incomplete or inconsistently spelled harmony and out-of-range realizations.</summary>
   [Fact]
   public void InvalidHarmonyAndOutOfRegisterTranspositionsFail()
   {
      Assert.Throws<ArgumentException>(() => Identify("C3 E3"));
      Assert.Throws<ArgumentException>(() => Identify("C3 D#3 G3"));
      Assert.Throws<ArgumentException>(() => SpelledPitch.Parse("C#b3"));
      Assert.Throws<ArgumentOutOfRangeException>(() => SpelledPitch.Parse("Cb-2"));
      Assert.Throws<ArgumentOutOfRangeException>(() => SpelledPitch.Parse("G#8"));
      var scale = Scale("D7", "major");
      Assert.Throws<ArgumentOutOfRangeException>(() => scale.Transpose(new(7, 12)));
      Assert.Throws<ArgumentOutOfRangeException>(() => Identify("D7 F#7 A7").Transpose(new(7, 12)));
      Assert.Throws<ArgumentOutOfRangeException>(() => TertianChord.FromDegree(scale, 7, 4, 3));
      Assert.Throws<ArgumentOutOfRangeException>(() => TertianChord.FromDegree(scale, 0, 3));
      Assert.Throws<ArgumentOutOfRangeException>(() => TertianChord.FromDegree(scale, 1, 3, 3));
   }
}
