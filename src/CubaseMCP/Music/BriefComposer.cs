// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Realizza in tre quarti un motivo da un brief e riconduce ogni nota sviluppata alla sua origine.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using CubaseMCP.Midi;

namespace CubaseMCP.Music;

/// <summary>Indici di nota da accentare (da 1 a 4) e livelli MIDI del profilo espressivo.</summary>
internal sealed record BriefAccents(int ThemeNote, int SequenceNote, int BaseVelocity, int AccentVelocity);

/// <summary>Richiesta musicale con tonica in ottava Artist, registro inclusivo e una funzione per battuta.</summary>
internal sealed record CompositionBrief(string Id, string Request, string Tonic, string Mode, int FinalMotifDegree,
   int MinPitch, int MaxPitch, decimal Bpm, ImmutableArray<string> Form, BriefAccents Accents);

/// <summary>Differenze rispetto alla nota del tema, con tempi relativi alla rispettiva battuta.</summary>
internal sealed record MotifEventChange(string EventId, string MotifEventId, int OffsetTickDelta, int DurationTicksDelta,
   int PitchDelta, int VelocityDelta);

/// <summary>Funzione della battuta e trasformazioni effettive degli eventi nell'ordine di esecuzione.</summary>
internal sealed record MotifOccurrence(int Bar, string Role, ImmutableArray<MotifEventChange> Events);

/// <summary>Frase in notazione v1, brief originale e sviluppo del motivo per battuta.</summary>
internal sealed record BriefComposition(MusicalDocument Document, CompositionBrief Brief, ImmutableArray<MotifOccurrence> Occurrences);

/// <summary>Compone un tema di quattro note e ne sviluppa ritmo, altezze e accenti secondo la forma richiesta.</summary>
internal static class BriefComposer
{
   private const int Quarter = Composition.Quarter;
   private const int BarTicks = 3 * Quarter;

   /// <summary>Costruisce ogni occorrenza dal tema e rifiuta l'intera frase se un'altezza viola il registro.</summary>
   internal static BriefComposition Compose(CompositionBrief brief, CancellationToken cancellation = default)
   {
      if (brief.MinPitch < 0 || brief.MaxPitch > 127 || brief.MinPitch > brief.MaxPitch)
         throw new ArgumentException("Expected an inclusive MIDI register within 0..127.");
      if (brief.Form.IsDefaultOrEmpty || brief.Form.Length > int.MaxValue / BarTicks || brief.Form[0] != "theme" ||
         brief.Form.Any(role => role is not ("theme" or "sequence" or "reprise" or "retrograde")))
         throw new ArgumentException("Expected a form starting with theme and using theme, sequence, reprise or retrograde.");
      if (brief.FinalMotifDegree is < 1 or > 8 || brief.Bpm <= 0)
         throw new ArgumentException("Expected finalMotifDegree in 1..8 and a positive tempo.");
      var accents = brief.Accents;
      if (accents.ThemeNote is < 1 or > 4 || accents.SequenceNote is < 1 or > 4 ||
         accents.BaseVelocity < 1 || accents.AccentVelocity > 127 || accents.BaseVelocity >= accents.AccentVelocity)
         throw new ArgumentException("Expected accent note indices in 1..4 and velocities 1 <= base < accent <= 127.");
      var tonic = SpelledPitch.Parse(brief.Tonic);
      var scale = ScalePattern.Find(brief.Mode) ?? throw new ArgumentException($"Unknown scale '{brief.Mode}'.");
      int[] degrees = [1, 2, 3, brief.FinalMotifDegree];
      int[] durations = [Quarter, Quarter / 2, Quarter / 2, Quarter];

      int Pitch(int degree, string id)
      {
         int pitch = tonic.Midi + scale.SemitonesAt(degree - 1);
         if (pitch < brief.MinPitch || pitch > brief.MaxPitch)
            throw new ArgumentException($"{id} requires MIDI {pitch} (degree {degree}), outside register [{brief.MinPitch}, {brief.MaxPitch}].");
         return pitch;
      }

      var theme = ImmutableArray.CreateBuilder<MusicalNote>(degrees.Length);
      int offset = 0;
      for (int i = 0; i < degrees.Length; i++)
      {
         string id = $"bar1.n{i + 1}";
         theme.Add(new(id, "bar1", offset, durations[i], Pitch(degrees[i], id),
            i + 1 == accents.ThemeNote ? accents.AccentVelocity : accents.BaseVelocity));
         offset += durations[i];
      }
      var motif = new MusicalDocument(1, brief.Id, 1, brief.Request, Quarter, [new(0, brief.Bpm)], [new(0, 3, 4)],
         [new(0, tonic.Name.ToString(), brief.Mode)], [new("lead", "melody", 1)], [new("bar1", "lead", 0, BarTicks)],
         theme.MoveToImmutable());
      motif.Validate();
      var sequenceRhythm = brief.Form.Contains("sequence")
         ? RhythmVariation.Apply(motif, new(Quarter / 4, [new(motif.Notes[1].Id, motif.Notes[2].Id)])).Document.Notes
         : motif.Notes;

      var notes = ImmutableArray.CreateBuilder<MusicalNote>(brief.Form.Length * degrees.Length);
      var parts = ImmutableArray.CreateBuilder<MusicalPart>(brief.Form.Length);
      var occurrences = ImmutableArray.CreateBuilder<MotifOccurrence>(brief.Form.Length);
      for (int bar = 0; bar < brief.Form.Length; bar++)
      {
         cancellation.ThrowIfCancellationRequested();
         string role = brief.Form[bar];
         string partId = $"bar{bar + 1}";
         bool isSequence = role == "sequence";
         var rhythm = isSequence ? sequenceRhythm : motif.Notes;
         int accentNote = isSequence ? accents.SequenceNote : accents.ThemeNote;
         parts.Add(new(partId, "lead", bar * BarTicks, (bar + 1) * BarTicks));
         var events = ImmutableArray.CreateBuilder<MotifEventChange>(degrees.Length);
         for (int i = 0; i < degrees.Length; i++)
         {
            int sourceIndex = role == "retrograde" ? degrees.Length - 1 - i : i;
            var source = motif.Notes[sourceIndex];
            var slot = rhythm[i];
            string id = $"{partId}.n{i + 1}";
            int pitch = isSequence ? Pitch(degrees[i] + 1, id) : source.Pitch;
            int velocity = i + 1 == accentNote ? accents.AccentVelocity : accents.BaseVelocity;
            notes.Add(new(id, partId, slot.OffsetTick, slot.DurationTicks, pitch, velocity));
            events.Add(new(id, source.Id, slot.OffsetTick - source.OffsetTick, slot.DurationTicks - source.DurationTicks,
               pitch - source.Pitch, velocity - source.Velocity));
         }
         occurrences.Add(new(bar + 1, role, events.MoveToImmutable()));
      }
      return new(motif with { Parts = parts.MoveToImmutable(), Notes = notes.MoveToImmutable() }, brief, occurrences.MoveToImmutable());
   }
}
