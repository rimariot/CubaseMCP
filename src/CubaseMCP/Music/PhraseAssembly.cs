// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Assembla due occorrenze di un motivo e conserva l'origine di ogni nota della frase.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;

namespace CubaseMCP.Music;

/// <summary>Collega un evento della frase alla nota di una revisione precisa del motivo.</summary>
internal sealed record PhraseEventOrigin(string EventId, string SourceDocumentId, int SourceRevision, string SourceEventId);

/// <summary>Partitura v1 della frase e provenienza degli eventi, correlati per ID.</summary>
internal sealed record AssembledPhrase(MusicalDocument Document, ImmutableArray<PhraseEventOrigin> Origins);

/// <summary>Dispone un motivo e la sua variante ritmica come proposta e risposta consecutive.</summary>
internal static class PhraseAssembly
{
   /// <summary>Crea una frase dalla parte del motivo e dalla stessa parte in una revisione successiva.</summary>
   internal static AssembledPhrase Create(MusicalDocument motif, MusicalDocument variant)
   {
      motif.Validate();
      variant.Validate();
      if (variant.DocumentId != motif.DocumentId || variant.Revision <= motif.Revision)
         throw new ArgumentException("Expected a later revision of the same motif.");
      if (motif.Parts.Length != 1 || !motif.Parts.SequenceEqual(variant.Parts) || !motif.Voices.SequenceEqual(variant.Voices))
         throw new ArgumentException("Expected the same single part and voices in both revisions.");
      if (motif.TempoMap.Length != 1 || motif.MeterMap.Length != 1 || motif.KeyMap.Any(key => key.Tick != 0) ||
         !motif.TempoMap.SequenceEqual(variant.TempoMap) || !motif.MeterMap.SequenceEqual(variant.MeterMap) ||
         !motif.KeyMap.SequenceEqual(variant.KeyMap))
         throw new ArgumentException("Expected matching, constant tempo, meter and key maps.");

      var sourceNotes = motif.Notes.ToDictionary(note => note.Id, StringComparer.Ordinal);
      if (sourceNotes.Count == 0 || variant.Notes.Length != sourceNotes.Count)
         throw new ArgumentException("Expected the same nonempty set of motif events.");
      foreach (var note in variant.Notes)
         if (!sourceNotes.TryGetValue(note.Id, out var original) || note.Pitch != original.Pitch || note.Velocity != original.Velocity)
            throw new ArgumentException($"Expected a rhythmic variant of source event '{note.Id}' with the same pitch and velocity.");

      var part = motif.Parts[0];
      int length = part.EndTick - part.StartTick;
      if (length > int.MaxValue / 2) throw new ArgumentException("Phrase exceeds the representable tick range.");
      var notes = ImmutableArray.CreateBuilder<MusicalNote>();
      var origins = ImmutableArray.CreateBuilder<PhraseEventOrigin>();
      void AppendOccurrence(string partId, MusicalDocument source)
      {
         foreach (var note in source.Notes)
         {
            string id = $"{partId}.{note.Id}";
            notes.Add(note with { Id = id, PartId = partId });
            origins.Add(new(id, source.DocumentId, source.Revision, note.Id));
         }
      }

      AppendOccurrence("proposal", motif);
      AppendOccurrence("response", variant);
      var document = motif with
      {
         DocumentId = motif.DocumentId + "-phrase", Revision = 1,
         Source = $"Proposta e risposta dal motivo {motif.DocumentId}, revisioni {motif.Revision} e {variant.Revision}.",
         Parts = [new("proposal", part.VoiceId, 0, length), new("response", part.VoiceId, length, length * 2)],
         Notes = notes.ToImmutable()
      };
      return new(document, origins.ToImmutable());
   }
}
