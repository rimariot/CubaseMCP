// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-12-01
// Condivide i profili delle sei scale con il compilatore e realizza i gradi con spelling esplicito.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;

namespace CubaseMCP.Music;

/// <summary>Profilo eptatonico in semitoni. La minore melodica usa la forma jazz in entrambe le direzioni.</summary>
internal sealed class ScalePattern
{
   private readonly ImmutableArray<int> semitones;
   private ScalePattern(ImmutableArray<int> semitones) => this.semitones = semitones;

   private static readonly Dictionary<string, ScalePattern> Patterns = new(StringComparer.Ordinal)
   {
      ["major"] = new([0, 2, 4, 5, 7, 9, 11]),
      ["natural_minor"] = new([0, 2, 3, 5, 7, 8, 10]),
      ["dorian"] = new([0, 2, 3, 5, 7, 9, 10]),
      ["mixolydian"] = new([0, 2, 4, 5, 7, 9, 10]),
      ["harmonic_minor"] = new([0, 2, 3, 5, 7, 8, 11]),
      ["melodic_minor"] = new([0, 2, 3, 5, 7, 9, 11])
   };

   /// <summary>Cerca il profilo usando il nome esatto dello spartito.</summary>
   internal static ScalePattern? Find(string name) => Patterns.GetValueOrDefault(name);

   /// <summary>Profili utilizzabili come ipotesi tonali.</summary>
   internal static IEnumerable<string> Names => Patterns.Keys;

   /// <summary>Distanza cromatica dalla tonica per un numero di passi di lettera anche negativo o composto.</summary>
   internal int SemitonesAt(int letterSteps)
   {
      int index = (letterSteps % 7 + 7) % 7;
      long octaves = ((long)letterSteps - index) / 7;
      return checked((int)(12 * octaves + semitones[index]));
   }
}

/// <summary>Grado da 1 a 7 e alterazione cromatica rispetto al grado scritto nella scala.</summary>
internal readonly record struct ScaleDegree(int Number, int Alteration);

/// <summary>Scala realizzata nel registro della tonica, con una lettera distinta per grado.</summary>
internal sealed class MusicalScale
{
   private readonly ScalePattern pattern;
   /// <summary>Tonica scritta, inclusa l'ottava di riferimento.</summary>
   internal SpelledPitch Tonic { get; }
   /// <summary>Le sette note a partire dalla tonica, in ordine crescente.</summary>
   internal ImmutableArray<SpelledPitch> Tones { get; }

   /// <summary>Realizza i sette gradi e ne verifica il registro MIDI.</summary>
   internal MusicalScale(SpelledPitch tonic, ScalePattern pattern)
   {
      Tonic = tonic;
      this.pattern = pattern;
      Tones = [.. Enumerable.Range(1, 7).Select(ToneAt)];
   }

   /// <summary>Realizza il grado richiesto. Il grado 1 è la tonica, 8 la sua ottava, 0 il grado precedente.</summary>
   internal SpelledPitch ToneAt(int degree)
   {
      int steps = checked(degree - 1);
      return Tonic.Transpose(new(steps, pattern.SemitonesAt(steps)));
   }

   /// <summary>Trova il grado anche per una nota cromatica, conservando la distinzione tra enarmonici.</summary>
   internal ScaleDegree DegreeOf(NoteName name)
   {
      int index = ((int)name.Letter - (int)Tonic.Name.Letter + 7) % 7;
      return new(index + 1, checked(name.Accidental - Tones[index].Name.Accidental));
   }

   /// <summary>Trasporta l'intera scala e verifica il registro di tutti e sette i gradi.</summary>
   internal MusicalScale Transpose(MusicalInterval interval) => new(Tonic.Transpose(interval), pattern);
}
