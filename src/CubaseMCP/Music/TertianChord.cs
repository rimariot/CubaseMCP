// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Costruisce e identifica triadi e settime per terze scritte, con basso e rivolto della disposizione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;

namespace CubaseMCP.Music;

/// <summary>Qualità delle triadi e degli accordi di settima riconosciuti dal motore.</summary>
internal enum ChordQuality
{
   Major, Minor, Augmented, Diminished, MajorSeventh, DominantSeventh, MinorSeventh,
   MinorMajorSeventh, HalfDiminishedSeventh, DiminishedSeventh, AugmentedMajorSeventh, AugmentedSeventh
}

/// <summary>Accordo per terze completo con fondamentale scritta e disposizione in ordine di altezza.</summary>
internal sealed class TertianChord
{
   /// <summary>Note della disposizione, inclusi i raddoppi.</summary>
   internal ImmutableArray<SpelledPitch> Tones { get; }
   /// <summary>Fondamentale indipendente dal registro e dal rivolto.</summary>
   internal NoteName Root { get; }
   /// <summary>Qualità ricavata dagli intervalli cromatici sopra la fondamentale.</summary>
   internal ChordQuality Quality { get; }
   /// <summary>Nota effettiva più grave della disposizione.</summary>
   internal SpelledPitch Bass => Tones[0];
   /// <summary>Zero per lo stato fondamentale, da uno a tre per il rivolto.</summary>
   internal int Inversion { get; }

   private TertianChord(ImmutableArray<SpelledPitch> tones, NoteName root, ChordQuality quality, int inversion) =>
      (Tones, Root, Quality, Inversion) = (tones, root, quality, inversion);

   /// <summary>Costruisce triade o settima su un grado della scala nella posizione richiesta.</summary>
   internal static TertianChord FromDegree(MusicalScale scale, int degree, int size, int inversion = 0)
   {
      if (degree is < 1 or > 7) throw new ArgumentOutOfRangeException(nameof(degree));
      if (size is not (3 or 4)) throw new ArgumentOutOfRangeException(nameof(size));
      if (inversion < 0 || inversion >= size) throw new ArgumentOutOfRangeException(nameof(inversion));
      var notes = new SpelledPitch[size];
      for (int member = 0; member < size; member++)
         notes[member] = scale.ToneAt(degree + 2 * member + (member < inversion ? 7 : 0));
      return Identify(notes);
   }

   /// <summary>Identifica terze scritte anche in posizione aperta, in ordine arbitrario e con raddoppi di ottava.</summary>
   internal static TertianChord Identify(IEnumerable<SpelledPitch> notes)
   {
      ImmutableArray<SpelledPitch> tones = [.. notes.OrderBy(note => note.Midi)];
      var members = tones.DistinctBy(note => note.Name).ToArray();
      if (members.Length is 3 or 4)
      {
         foreach (var root in members)
         {
            int Steps(SpelledPitch note) => ((int)note.Name.Letter - (int)root.Name.Letter + 7) % 7;
            int Semitones(SpelledPitch note) => ((note.Midi - root.Midi) % 12 + 12) % 12;
            var stack = members.OrderBy(Steps).ToArray();
            if (stack.Where((note, index) => Steps(note) != 2 * index).Any()) continue;
            int? seventh = stack.Length == 4 ? Semitones(stack[3]) : null;
            var quality = QualityOf(Semitones(stack[1]), Semitones(stack[2]), seventh);
            if (quality.HasValue)
               return new(tones, root.Name, quality.Value, Steps(tones[0]) / 2);
         }
      }
      throw new ArgumentException("Expected a complete supported tertian triad or seventh with consistent spelling.", nameof(notes));
   }

   /// <summary>Verifica l'appartenenza di tutte le note scritte alla scala dichiarata.</summary>
   internal bool IsDiatonicIn(MusicalScale scale) => Tones.All(note => scale.DegreeOf(note.Name).Alteration == 0);

   /// <summary>Trasporta tutte le note della disposizione, conservando registri relativi, spelling e rivolto.</summary>
   internal TertianChord Transpose(MusicalInterval interval) => Identify(Tones.Select(note => note.Transpose(interval)));

   private static ChordQuality? QualityOf(int third, int fifth, int? seventh) => (third, fifth, seventh) switch
   {
      (4, 7, null) => ChordQuality.Major, (3, 7, null) => ChordQuality.Minor,
      (3, 6, null) => ChordQuality.Diminished, (4, 8, null) => ChordQuality.Augmented,
      (4, 7, 11) => ChordQuality.MajorSeventh, (4, 7, 10) => ChordQuality.DominantSeventh,
      (3, 7, 10) => ChordQuality.MinorSeventh, (3, 7, 11) => ChordQuality.MinorMajorSeventh,
      (3, 6, 10) => ChordQuality.HalfDiminishedSeventh, (3, 6, 9) => ChordQuality.DiminishedSeventh,
      (4, 8, 11) => ChordQuality.AugmentedMajorSeventh, (4, 8, 10) => ChordQuality.AugmentedSeventh,
      _ => null
   };
}
