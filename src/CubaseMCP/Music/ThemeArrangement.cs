// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Orchestra una frase in quattro sezioni, prepara la ripresa e applica revisioni circoscritte di velocity.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using CubaseMCP.Midi;

namespace CubaseMCP.Music;

/// <summary>Sezione della forma con battute inclusive numerate da uno e voci attive.</summary>
internal sealed record ArrangementSection(string Id, int FirstBar, int LastBar, ImmutableArray<string> VoiceIds);

/// <summary>Nota melodica collegata all'occorrenza della frase e all'evento del motivo sorgente.</summary>
internal sealed record ArrangementOrigin(string EventId, int PhraseOccurrence, PhraseEventOrigin Origin);

/// <summary>Voce e battute inclusive sulle quali è ammessa la revisione di velocity.</summary>
internal sealed record VelocityScope(string VoiceId, int FirstBar, int LastBar);

/// <summary>Valore MIDI da assegnare agli eventi indicati in un'unica revisione.</summary>
internal sealed record VelocityEdit(int Velocity, ImmutableArray<string> EventIds);

/// <summary>Arrangiamento simbolico con la forma, la provenienza melodica e il perimetro di revisione.</summary>
internal sealed partial record ThemeArrangement(MusicalDocument Document, ImmutableArray<ArrangementSection> Sections,
   ImmutableArray<ArrangementOrigin> MelodyOrigins, VelocityScope EditableVelocity)
{
   private static readonly ImmutableArray<ArrangementSection> Form =
   [
      new("intro", 1, 8, ["lead"]), new("theme", 9, 16, ["lead", "bass"]),
      new("development", 17, 24, ["lead", "bass", "pad"]), new("return", 25, 32, ["lead", "bass"])
   ];
   private static readonly int[] BassLine = [36, 41, 43, 36];
   private static readonly int[][] PadChords = [[48, 52, 55], [48, 53, 57], [50, 55, 59], [48, 52, 55]];

   /// <summary>Ripete la proposta e la risposta in quattro sezioni con gli ingressi di basso e pad previsti dal brief.</summary>
   internal static ThemeArrangement Create(MusicalDocument motif, RhythmVariationQuery variation)
   {
      var variant = RhythmVariation.Apply(motif, variation).Document;
      var phrase = PhraseAssembly.Create(motif, variant);
      if (phrase.Document.Parts[0].EndTick != 2 * Composition.Bar || motif.MeterMap[0] != new MeterChange(0, 4, 4) ||
         motif.KeyMap is not [{ Tick: 0, Tonic: "C", Mode: "major" }])
         throw new ArgumentException("Expected a two-bar motif in 4/4 and C major.");

      var melodyByBar = DocumentReview.Preview(phrase.Document, default).Events.ToLookup(note => note.Tick / Composition.Bar);
      var sourceById = phrase.Origins.ToDictionary(origin => origin.EventId);
      var notes = ImmutableArray.CreateBuilder<MusicalNote>();
      var parts = ImmutableArray.CreateBuilder<MusicalPart>();
      var origins = ImmutableArray.CreateBuilder<ArrangementOrigin>();
      foreach (var section in Form)
      {
         foreach (string voice in section.VoiceIds)
            parts.Add(new($"{section.Id}.{voice}", voice, (section.FirstBar - 1) * Composition.Bar, section.LastBar * Composition.Bar));
         for (int bar = section.FirstBar; bar <= section.LastBar; bar++)
         {
            int phase = (bar - 1) % 4;
            int offset = (bar - section.FirstBar) * Composition.Bar;
            string barId = $"b{bar:D2}";
            int slot = 0;
            foreach (var note in melodyByBar[phase])
            {
               string id = $"{barId}.lead.{++slot}";
               notes.Add(new(id, $"{section.Id}.lead", offset + note.Tick % Composition.Bar, note.DurationTicks, note.Pitch, note.Velocity));
               origins.Add(new(id, (bar - 1) / 4 + 1, sourceById[note.EventId]));
            }
            if (section.VoiceIds.Contains("bass"))
               notes.Add(new($"{barId}.bass.1", $"{section.Id}.bass", offset, Composition.Bar, BassLine[phase], 76));
            if (section.VoiceIds.Contains("pad"))
               for (int i = 0; i < PadChords[phase].Length; i++)
                  notes.Add(new($"{barId}.pad.{i + 1}", $"{section.Id}.pad", offset, Composition.Bar, PadChords[phase][i], 60));
         }
      }

      var document = motif with
      {
         DocumentId = "four-section-theme", Revision = 1, Source = $"Arrangiamento in quattro sezioni del motivo {motif.DocumentId}.",
         Voices = [new("lead", "melody", 1), new("bass", "bass", 2), new("pad", "harmony", 3)],
         Parts = parts.ToImmutable(), Notes = notes.ToImmutable()
      };
      document.Validate();
      return new(document, Form, origins.ToImmutable(), new("pad", 23, 24));
   }

   /// <summary>Verifica tutti gli ID contro la parte e la voce effettive prima di creare la revisione.</summary>
   internal ThemeArrangement ReviseVelocity(VelocityEdit edit)
   {
      if (edit.Velocity is < 1 or > 127 || edit.EventIds.IsDefaultOrEmpty)
         throw new ArgumentException("Expected event IDs and a velocity in 1..127.");
      var parts = Document.Parts.ToDictionary(part => part.Id);
      var byId = Document.Notes.ToDictionary(note => note.Id);
      var targets = new HashSet<string>(StringComparer.Ordinal);
      foreach (string id in edit.EventIds)
      {
         if (id is null || !byId.TryGetValue(id, out var note)) throw new ArgumentException($"Unknown event '{id}'.");
         var part = parts[note.PartId];
         if (part.VoiceId != EditableVelocity.VoiceId)
            throw new ArgumentException($"Event '{id}' belongs to locked voice '{part.VoiceId}'.");
         int tick = part.StartTick + note.OffsetTick;
         if (tick < (EditableVelocity.FirstBar - 1) * Composition.Bar || tick + note.DurationTicks > EditableVelocity.LastBar * Composition.Bar)
            throw new ArgumentException($"Event '{id}' is outside editable bars {EditableVelocity.FirstBar}..{EditableVelocity.LastBar}.");
         if (note.Velocity != edit.Velocity) targets.Add(id);
      }
      if (targets.Count == 0) return this;
      return WithRevisedNotes([.. Document.Notes.Select(note => targets.Contains(note.Id) ? note with { Velocity = edit.Velocity } : note)]);
   }

   /// <summary>Prepara la ripresa con Do–Re–Sol al basso e libera l'ultimo quarto dal pad.</summary>
   internal ThemeArrangement ApplyReturnTransition()
   {
      var development = Sections.Single(section => section.Id == "development");
      int finalBarOffset = (development.LastBar - development.FirstBar) * Composition.Bar;
      string bassId = $"b{development.LastBar:D2}.bass";
      const int beat = Composition.Quarter;
      var notes = ImmutableArray.CreateBuilder<MusicalNote>();
      foreach (var note in Document.Notes)
      {
         if (note.OffsetTick == finalBarOffset && note.DurationTicks == Composition.Bar)
         {
            if (note.PartId == "development.bass" && note.Id == bassId + ".1")
            {
               notes.Add(note with { DurationTicks = 2 * beat });
               notes.Add(note with { Id = bassId + ".2", OffsetTick = finalBarOffset + 2 * beat, DurationTicks = beat, Pitch = 38 });
               notes.Add(note with { Id = bassId + ".3", OffsetTick = finalBarOffset + 3 * beat, DurationTicks = beat, Pitch = 43 });
               continue;
            }
            if (note.PartId == "development.pad")
            {
               notes.Add(note with { DurationTicks = 3 * beat });
               continue;
            }
         }
         notes.Add(note);
      }
      if (notes.SequenceEqual(Document.Notes)) return this;
      return WithRevisedNotes(notes.ToImmutable());
   }

   /// <summary>Convalida la nuova partitura e conserva forma, origini e vincoli di velocity.</summary>
   private ThemeArrangement WithRevisedNotes(ImmutableArray<MusicalNote> notes)
   {
      if (Document.Revision == int.MaxValue) throw new ArgumentException("No further document revision is representable.");
      var revised = Document with { Revision = Document.Revision + 1, Notes = notes };
      revised.Validate();
      return this with { Document = revised };
   }
}
