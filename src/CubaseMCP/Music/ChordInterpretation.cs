// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Confronta le classi osservate con triadi e settime, ordina i completamenti e riassume la progressione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Numerics;

namespace CubaseMCP.Music;

/// <summary>Ipotesi sul gruppo di eventi, con basso scritto, grado, funzione condizionale e membri mancanti.</summary>
internal sealed record ChordHypothesis(string Root, string Quality, string Bass, int Inversion, ScaleDegree Degree,
   string Roman, string Function, bool Diatonic, string[] Tones, string[] MissingTones, int Score);

/// <summary>Ipotesi ordinate per il gruppo di eventi con lo stesso indice nella sezione.</summary>
internal sealed record ChordReading(int FrameIndex, string Status, ChordHypothesis[] Candidates);

/// <summary>Successione di letture complete concordi, con indici inclusivi dei gruppi che la sostengono.</summary>
internal sealed record HarmonicChange(int FirstFrame, int LastFrame, long Bar, string Root, string Roman, bool DominantToTonic);

/// <summary>Interpreta osservazioni MIDI prive di spelling nel contesto di una singola ipotesi tonale.</summary>
internal static class ChordInterpretation
{
   private sealed record Template(ChordShape Shape, SpelledPitch[] Members, int Mask, bool Diatonic, ScaleDegree Degree);

   /// <summary>Produce una lettura per ogni attacco e comprime le ripetizioni armoniche suffragate dagli eventi.</summary>
   internal static TonalReading Read(string tonic, string mode, MusicalScale scale, HarmonicFrame[] frames, CancellationToken cancellation)
   {
      var vocabulary = Templates(scale).ToArray();
      var readings = new List<ChordReading>();
      var changes = new List<HarmonicChange>();
      ChordHypothesis? previous = null;
      for (int i = 0; i < frames.Length; i++)
      {
         cancellation.ThrowIfCancellationRequested();
         var frame = frames[i];
         var candidates = Match(vocabulary, frame);
         bool supported = candidates.Length > 0 && candidates[0].MissingTones.Length == 0 &&
            (candidates.Length == 1 || candidates[0].Diatonic && !candidates[1].Diatonic);
         readings.Add(new(i, supported ? "supported" : candidates.Length > 0 ? "ambiguous" : "indeterminate", candidates));
         if (!supported)
         {
            previous = null;
            continue;
         }
         var chord = candidates[0];
         if (previous?.Root == chord.Root && previous.Quality == chord.Quality)
            changes[^1] = changes[^1] with { LastFrame = i };
         else
         {
            bool resolution = previous?.Degree.Number == 5 && previous.Function == "dominant" &&
               chord.Function == "tonic" && frame.Bar - frames[i - 1].Bar <= 1;
            changes.Add(new(i, i, frame.Bar, chord.Root, chord.Roman, resolution));
         }
         previous = chord;
      }
      return new(tonic, mode, [.. readings], [.. changes]);
   }

   private static IEnumerable<Template> Templates(MusicalScale scale)
   {
      bool preferSharps = scale.Tones.Sum(t => t.Name.Accidental) > 0;
      for (int pc = 0; pc < 12; pc++)
      {
         // La lettera diatonica prevale. Per una fondamentale cromatica si altera il grado vicino.
         var closest = scale.Tones.Select(t => (Tone: t, Delta: (pc - t.Midi % 12 + 18) % 12 - 6))
            .OrderBy(x => Math.Abs(x.Delta)).ThenBy(x => Math.Abs(x.Tone.Name.Accidental + x.Delta))
            .ThenBy(x => preferSharps ? -x.Delta : x.Delta).First();
         var root = closest.Tone.Transpose(new(0, closest.Delta));
         foreach (var shape in ChordShape.All)
         {
            var members = new List<SpelledPitch> { root, root.Transpose(new(2, shape.Third)), root.Transpose(new(4, shape.Fifth)) };
            if (shape.Seventh is int seventh) members.Add(root.Transpose(new(6, seventh)));
            int mask = members.Aggregate(0, (m, n) => m | 1 << (n.Midi % 12));
            yield return new(shape, [.. members], mask, members.All(n => scale.DegreeOf(n.Name).Alteration == 0), scale.DegreeOf(root.Name));
         }
      }
   }

   private static ChordHypothesis[] Match(Template[] vocabulary, HarmonicFrame frame)
   {
      int mask = HarmonicAnalysis.PitchMask(frame.Notes);
      int count = BitOperations.PopCount((uint)mask);
      if (count is < 2 or > 4) return [];
      var matches = vocabulary.Where(t => (t.Mask & mask) == mask && t.Members.Length - count <= 1).ToArray();
      bool exact = matches.Any(t => t.Mask == mask);
      var candidates = new List<ChordHypothesis>();
      foreach (var t in matches)
      {
         if (exact && t.Mask != mask) continue;
         int inversion = Array.FindIndex(t.Members, n => n.Midi % 12 == frame.BassPitch % 12);
         var bassMember = t.Members[inversion];
         int octave = bassMember.Octave + (frame.BassPitch - bassMember.Midi) / 12;
         int score = (exact ? 8 : 0) + (t.Diatonic ? 2 : 0) + (inversion == 0 ? 1 : 0);
         string function = (t.Diatonic, t.Degree.Number) switch
         {
            (true, 1) => "tonic", (true, 2 or 4) => "predominant",
            (true, 5) when t.Shape.Third == 4 => "dominant",
            (true, 7) when t.Shape.Fifth == 6 => "dominant", _ => "undetermined"
         };
         candidates.Add(new(t.Members[0].Name.ToString(), t.Shape.Quality.ToString(), new SpelledPitch(bassMember.Name, octave).ToString(),
            inversion, t.Degree, Roman(t), function, t.Diatonic, [.. t.Members.Select(n => n.Name.ToString())],
            [.. t.Members.Where(n => (mask & (1 << (n.Midi % 12))) == 0).Select(n => n.Name.ToString())], score));
      }
      return [.. candidates.OrderByDescending(c => c.Score).ThenBy(c => c.Root, StringComparer.Ordinal).ThenBy(c => c.Quality, StringComparer.Ordinal)];
   }

   private static string Roman(Template t)
   {
      string[] numbers = ["I", "II", "III", "IV", "V", "VI", "VII"];
      string number = numbers[t.Degree.Number - 1];
      string prefix = new(t.Degree.Alteration < 0 ? 'b' : '#', Math.Abs(t.Degree.Alteration));
      string suffix = t.Shape.Quality switch
      {
         ChordQuality.Diminished => "°", ChordQuality.Augmented => "+",
         ChordQuality.HalfDiminishedSeventh => "ø7", ChordQuality.DiminishedSeventh => "°7",
         ChordQuality.MinorMajorSeventh or ChordQuality.MajorSeventh => "maj7",
         ChordQuality.AugmentedMajorSeventh => "+maj7", ChordQuality.AugmentedSeventh => "+7",
         _ => t.Shape.Seventh.HasValue ? "7" : ""
      };
      return prefix + (t.Shape.Third == 3 ? number.ToLowerInvariant() : number) + suffix;
   }
}
