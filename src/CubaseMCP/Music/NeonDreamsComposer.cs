// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Completa la forma Synthwave di Neon Dreams sviluppando le frasi della revisione di 32 battute.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using CubaseMCP.Midi;

namespace CubaseMCP.Music;

/// <summary>Compone la continuazione di Neon Dreams a partire dalle voci e dai motivi della r2.</summary>
internal static class NeonDreamsComposer
{
   /// <summary>Battute sorgente nell'ordine musicale scelto, organico, scarto di dinamica e trasposizione del lead.</summary>
   private sealed record Phrase(int[] Bars, string[] Voices, int VelocityDelta, int LeadSemitones = 0);

   /// <summary>Accentua il lead del tema B della r3 e porta la sua risposta nell'ottava superiore.</summary>
   internal static MusicalDocument ReviseThemeB(MusicalDocument original, CancellationToken token)
   {
      original.Validate();
      if (original.DocumentId != "neon-dreams-intro" || original.Revision != 3 ||
         original.MeterMap is not [{ Tick: 0, Numerator: 4, Denominator: 4 }] ||
         original.Parts.IsEmpty || original.Parts.Max(p => p.EndTick) != 112 * Composition.Bar)
         throw new ArgumentException("expected_neon_dreams_112_bar_r3");

      const int start = 24 * Composition.Bar, response = 32 * Composition.Bar, end = 40 * Composition.Bar;
      var lead = original.Parts.Where(p => p.VoiceId == "lead" && p.StartTick < end && p.EndTick > start)
         .OrderBy(p => p.StartTick).ToArray();
      if (lead is not [{ Id: "theme-b.lead", StartTick: start, EndTick: response }, { Id: "theme-b.33.lead", StartTick: response, EndTick: end }] ||
         lead.Any(part => !original.Notes.Any(note => note.PartId == part.Id)))
         throw new ArgumentException("expected_theme_b_lead_parts");

      var notes = original.Notes.ToBuilder();
      for (int i = 0; i < notes.Count; i++)
      {
         token.ThrowIfCancellationRequested();
         var note = notes[i];
         bool answer = note.PartId == lead[1].Id;
         if (!answer && note.PartId != lead[0].Id) continue;
         int accent = note.OffsetTick % Composition.Bar == 0 ? 8 : 4;
         notes[i] = note with { Pitch = note.Pitch + (answer ? 12 : 0), Velocity = Math.Min(127, note.Velocity + accent) };
      }
      var revised = original with { Revision = 4, Source = "Neon Dreams, revisione del lead nel tema B della r3.", Notes = notes.ToImmutable() };
      revised.Validate();
      return revised;
   }

   /// <summary>Restituisce la partitura r3 e le sezioni in battute inclusive, conservando integralmente le parti della r2.</summary>
   internal static (MusicalDocument Document, ImmutableArray<ArrangementSection> Sections) Compose(MusicalDocument original, CancellationToken token)
   {
      var source = DocumentReview.Preview(original, token);
      if (original.DocumentId != "neon-dreams-intro" || original.Revision != 2 ||
         original.TempoMap is not [{ Tick: 0, Bpm: 110 }] || original.MeterMap is not [{ Tick: 0, Numerator: 4, Denominator: 4 }] ||
         original.KeyMap is not [{ Tick: 0, Tonic: "A", Mode: "natural_minor" }] ||
         original.Parts.IsEmpty || original.Parts.Max(p => p.EndTick) != 32 * Composition.Bar)
         throw new ArgumentException("expected_neon_dreams_32_bar_r2");

      var byBar = source.Events.ToLookup(note => (note.Tick / Composition.Bar + 1, note.VoiceId));
      var parts = original.Parts.ToBuilder();
      var notes = original.Notes.ToBuilder();
      string[] trio = ["pad", "bass", "lead"];
      string[] quartet = [.. trio, "arp"];
      var sections = ImmutableArray.CreateBuilder<ArrangementSection>();
      sections.Add(new("intro", 1, 8, [.. trio]));
      sections.Add(new("theme-a", 9, 24, [.. quartet]));
      int nextBar = 33;

      // La prima metà di B occupa già le battute 25–32 della revisione protetta.
      AddSection("theme-b", 25, new Phrase([29, 30, 31, 32, 25, 26, 28, 32], trio, -3, -12));
      AddSection("theme-a2", nextBar,
         new([13, 14, 15, 16, 9, 10, 11, 12], trio, 2),
         new([17, 18, 19, 20, 21, 22, 23, 24], quartet, 4, 12));
      AddSection("theme-b2", nextBar,
         new([25, 26, 27, 28, 29, 30, 31, 32], quartet, 3),
         new([29, 30, 27, 28, 25, 26, 31, 32], quartet, 6, 12));
      AddSection("breakdown", nextBar,
         new([1, 2, 3, 4], ["pad"], -14),
         new([5, 6, 7, 8], ["pad", "bass"], -10));
      AddSection("finale", nextBar,
         new([9, 10, 11, 12, 21, 22, 23, 24], quartet, 6),
         new([25, 26, 27, 28, 29, 30, 31, 32], quartet, 9, 12),
         new([17, 18, 19, 20, 29, 30, 31, 32], quartet, 8));
      AddSection("outro", nextBar,
         new([25, 26, 27, 28], trio, -8, -12),
         new([29, 30], ["pad", "bass"], -16),
         new([31, 32], ["pad"], -24));

      var document = original with { Revision = 3, Source = "Neon Dreams, forma completa sviluppata dalla r2 in Autonomous Composer.",
         Parts = parts.ToImmutable(), Notes = notes.ToImmutable() };
      document.Validate();
      return (document, sections.ToImmutable());

      void AddSection(string sectionId, int firstBar, params Phrase[] phrases)
      {
         foreach (var phrase in phrases)
         {
            token.ThrowIfCancellationRequested();
            int startTick = (nextBar - 1) * Composition.Bar;
            int endTick = startTick + phrase.Bars.Length * Composition.Bar;
            foreach (string voice in phrase.Voices)
            {
               string partId = $"{sectionId}.{nextBar}.{voice}";
               parts.Add(new(partId, voice, startTick, endTick));
               for (int i = 0; i < phrase.Bars.Length; i++) AddBar(phrase, i, voice, partId);
            }
            nextBar += phrase.Bars.Length;
         }
         sections.Add(new(sectionId, firstBar, nextBar - 1, [.. phrases.SelectMany(phrase => phrase.Voices).Distinct()]));
      }

      void AddBar(Phrase phrase, int index, string voice, string partId)
      {
         int sourceBar = phrase.Bars[index];
         string eventPrefix = $"b{nextBar + index}.{voice}.";
         int offset = index * Composition.Bar;
         var material = byBar[(sourceBar, voice)];
         if (voice == "arp" && !material.Any())
         {
            var chord = byBar[(sourceBar, "pad")].Select(n => n.Pitch).Order().ToArray();
            if (chord.Length != 3) throw new ArgumentException($"expected_pad_triad_in_bar_{sourceBar}");
            // Otto crome sul disegno dell'arpeggiatore della r2, intonate alla triade corrente.
            ReadOnlySpan<int> degrees = [0, 1, 2, 1, 0, 2, 1, 2];
            for (int j = 0; j < degrees.Length; j++)
               notes.Add(new(eventPrefix + (j + 1), partId, offset + j * Composition.Quarter / 2,
                  150, chord[degrees[j]] + 12, (j % 4 == 0 ? 73 : 62) + phrase.VelocityDelta));
            return;
         }

         int slot = 0;
         foreach (var note in material)
            notes.Add(new(eventPrefix + ++slot, partId, offset + note.Tick % Composition.Bar, note.DurationTicks,
               note.Pitch + (voice == "lead" ? phrase.LeadSemitones : 0), Math.Clamp(note.Velocity + phrase.VelocityDelta, 1, 127)));
         if (slot == 0) throw new ArgumentException($"missing_{voice}_in_bar_{sourceBar}");
      }
   }
}
