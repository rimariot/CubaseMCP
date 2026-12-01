// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Rivede la densità del basso nella ripresa e collega ogni nota aggiunta alla nota sostituita.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using System.Text.Json.Serialization;
using CubaseMCP.Midi;

namespace CubaseMCP.Music;

/// <summary>Richiesta di sostituzioni per ID vincolata al documento e alla revisione di partenza.</summary>
internal sealed record DensityEdit(string DocumentId, int BaseRevision, ImmutableArray<DensityChange> Changes);

/// <summary>Nota da rimuovere e note che ne sviluppano la linea nella parte modificabile.</summary>
internal sealed record DensityChange(string RemoveId, ImmutableArray<MusicalNote> AddNotes);

/// <summary>Collega l'identità di una nota aggiunta alla sorgente nella revisione precedente.</summary>
[method: JsonConstructor]
internal readonly record struct DensityOrigin(string EventId, int SourceRevision, string SourceEventId);

internal sealed partial record ThemeArrangement
{
   /// <summary>Per ogni nota creata da una revisione di densità, identifica la nota sostituita nella revisione sorgente.</summary>
   [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
   public ImmutableArray<DensityOrigin> DensityOrigins { get; init; }

   /// <summary>Applica insieme le sostituzioni al basso della ripresa, conservando identità, origini e blocchi.</summary>
   internal ThemeArrangement ReviseDensity(DensityEdit edit)
   {
      Document.Validate();
      if (edit.DocumentId != Document.DocumentId || edit.BaseRevision != Document.Revision)
         throw new ArgumentException($"Expected density edit for '{Document.DocumentId}' revision {Document.Revision}.");
      if (edit.Changes.IsDefaultOrEmpty) throw new ArgumentException("Expected at least one density change.");

      var section = Form.Single(s => s.Id == "return");
      var parts = Document.Parts.ToDictionary(p => p.Id);
      var existing = Document.Notes.ToDictionary(n => n.Id);
      var removed = new HashSet<string>(StringComparer.Ordinal);
      var added = new SortedDictionary<string, (MusicalNote Note, string SourceId)>(StringComparer.Ordinal);
      foreach (var change in edit.Changes)
      {
         if (change?.RemoveId is null || !existing.TryGetValue(change.RemoveId, out var source))
            throw new ArgumentException($"Unknown source event '{change?.RemoveId}'.");
         RequireEditable(source);
         if (!removed.Add(source.Id)) throw new ArgumentException($"Duplicate removal '{source.Id}'.");
         if (change.AddNotes.IsDefault) throw new ArgumentException($"Missing replacement notes for '{source.Id}'.");
         foreach (var note in change.AddNotes)
         {
            if (string.IsNullOrWhiteSpace(note.Id)) throw new ArgumentException("Missing new event ID.");
            RequireEditable(note);
            if (existing.ContainsKey(note.Id) || !added.TryAdd(note.Id, (note, source.Id)))
               throw new ArgumentException($"New event ID '{note.Id}' is already in use.");
         }
      }

      var revised = WithRevisedNotes([.. Document.Notes.Where(n => !removed.Contains(n.Id)), .. added.Values.Select(a => a.Note)]);
      var origins = DensityOrigins.IsDefault ? ImmutableArray<DensityOrigin>.Empty : DensityOrigins;
      return revised with
      {
         DensityOrigins = [.. origins.Where(o => !removed.Contains(o.EventId)),
            .. added.Values.Select(a => new DensityOrigin(a.Note.Id, Document.Revision, a.SourceId))]
      };

      void RequireEditable(MusicalNote note)
      {
         if (note.PartId is null || !parts.TryGetValue(note.PartId, out var part))
            throw new ArgumentException($"Unknown part '{note.PartId}' for event '{note.Id}'.");
         if (part.VoiceId != "bass") throw new ArgumentException($"Event '{note.Id}' belongs to locked voice '{part.VoiceId}'.");
         if (part.Id != "return.bass" || part.StartTick != (section.FirstBar - 1) * Composition.Bar || part.EndTick != section.LastBar * Composition.Bar)
            throw new ArgumentException($"Event '{note.Id}' in part '{part.Id}' is outside editable section '{section.Id}'.");
      }
   }
}
