// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Misura e applica intervalli diatonici e cromatici preservando lo spelling e il registro.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Globalization;

namespace CubaseMCP.Music;

/// <summary>Lettere diatoniche ordinate dal Do al Si.</summary>
internal enum NoteLetter { C, D, E, F, G, A, B }

/// <summary>Nome di una nota, con alterazione in semitoni rispetto alla lettera naturale.</summary>
internal readonly record struct NoteName(NoteLetter Letter, int Accidental)
{
   /// <summary>Posizione cromatica della lettera naturale nell'ottava di Do.</summary>
   internal static int NaturalSemitone(NoteLetter letter) => letter switch
   {
      NoteLetter.C => 0, NoteLetter.D => 2, NoteLetter.E => 4, NoteLetter.F => 5,
      NoteLetter.G => 7, NoteLetter.A => 9, NoteLetter.B => 11, _ => throw new ArgumentOutOfRangeException(nameof(letter))
   };

   /// <summary>Scrive il nome con diesis o bemolli espliciti.</summary>
   public override string ToString() => Letter.ToString() + new string(Accidental < 0 ? 'b' : '#', Math.Abs(Accidental));
}

/// <summary>Spostamento orientato in passi di lettera e semitoni. L'unisono giusto è (0, 0).</summary>
internal readonly record struct MusicalInterval(int LetterSteps, int Semitones)
{
   /// <summary>Misura anche gli intervalli composti e le distanze enarmoniche fra due note scritte.</summary>
   internal static MusicalInterval Between(SpelledPitch from, SpelledPitch to) =>
      new(checked((int)(to.StaffPosition - from.StaffPosition)), to.Midi - from.Midi);

   /// <summary>Restituisce lo spostamento che riporta la nota alla posizione di partenza.</summary>
   internal MusicalInterval Reverse() => new(checked(-LetterSteps), checked(-Semitones));
}

/// <summary>Nota in temperamento equabile a dodici semitoni, con la convenzione di Artist Do3 = MIDI 60.</summary>
internal sealed record SpelledPitch
{
   /// <summary>Lettera e alterazione indicate dall'autore.</summary>
   internal NoteName Name { get; }
   /// <summary>Ottava della lettera scritta, anche quando l'alterazione supera il confine dell'ottava.</summary>
   internal int Octave { get; }
   /// <summary>Altezza MIDI compresa tra 0 e 127.</summary>
   internal int Midi { get; }
   /// <summary>Posizione sul rigo per calcolare la distanza in lettere.</summary>
   internal long StaffPosition => 7L * Octave + (int)Name.Letter;

   /// <summary>Costruisce la nota verificando il registro della sua realizzazione MIDI.</summary>
   internal SpelledPitch(NoteName name, int octave)
   {
      Name = name;
      Octave = octave;
      Midi = RequireMidi(12L * (octave + 2L) + NoteName.NaturalSemitone(name.Letter) + name.Accidental);
   }

   /// <summary>Legge una lettera A–G, eventuali alterazioni omogenee # o b e l'ottava con segno facoltativo.</summary>
   internal static SpelledPitch Parse(string text)
   {
      int letter = text.Length == 0 ? -1 : "CDEFGAB".IndexOf(text[0]);
      if (letter < 0) throw new ArgumentException("Expected a pitch such as C#3 or Db3.", nameof(text));
      int position = 1;
      int accidental = 0;
      if (position < text.Length && text[position] is '#' or 'b')
      {
         char sign = text[position];
         while (position < text.Length && text[position] == sign) position++;
         accidental = (position - 1) * (sign == '#' ? 1 : -1);
      }
      if (!int.TryParse(text.AsSpan(position), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int octave))
         throw new ArgumentException("Expected a signed octave after the note name.", nameof(text));
      return new(new((NoteLetter)letter, accidental), octave);
   }

   /// <summary>Applica entrambe le distanze e ricava l'alterazione necessaria per la lettera di arrivo.</summary>
   internal SpelledPitch Transpose(MusicalInterval interval)
   {
      int midi = RequireMidi((long)Midi + interval.Semitones);
      long position = StaffPosition + interval.LetterSteps;
      var letter = (NoteLetter)((position % 7 + 7) % 7);
      int octave = checked((int)((position - (int)letter) / 7));
      int accidental = checked((int)(midi - 12L * (octave + 2L) - NoteName.NaturalSemitone(letter)));
      return new(new(letter, accidental), octave);
   }

   private static int RequireMidi(long value) => value is >= 0 and <= 127 ? (int)value :
      throw new ArgumentOutOfRangeException(nameof(value), value, "pitch_out_of_range: MIDI pitch must be 0..127.");

   /// <summary>Scrive lo spelling seguito dall'ottava di Artist.</summary>
   public override string ToString() => Name.ToString() + Octave.ToString(CultureInfo.InvariantCulture);
}
