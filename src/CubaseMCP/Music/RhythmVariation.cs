// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Sposta i confini fra coppie di note contigue e descrive la nuova revisione per ID.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace CubaseMCP.Music;

/// <summary>Eventi che condividono un rilascio e un attacco, nell'ordine di esecuzione.</summary>
[method: JsonConstructor]
internal readonly record struct NotePair(string FirstId, string SecondId);

/// <summary>Spostamento con segno dei confini interni alle coppie specificate.</summary>
internal sealed record RhythmVariationQuery(int ShiftTicks, ImmutableArray<NotePair> Pairs);

/// <summary>Valore in tick di un campo prima e dopo la variazione.</summary>
internal sealed record TickChange(int Before, int After);

/// <summary>Campi temporali cambiati per uno specifico evento del documento.</summary>
internal sealed record RhythmChange(string EventId,
   [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TickChange? OffsetTick,
   [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TickChange? DurationTicks);

/// <summary>Revisione generata e modifiche elencate nell'ordine degli eventi sorgente.</summary>
internal sealed record RhythmVariationResult(MusicalDocument Document, ImmutableArray<RhythmChange> Changes);

/// <summary>Varia il ritmo di note identificate in un documento musicale v1.</summary>
internal static class RhythmVariation
{
   /// <summary>Sposta ciascun confine all'interno della coppia originale e conserva gli altri bordi.</summary>
   internal static RhythmVariationResult Apply(MusicalDocument source, RhythmVariationQuery query)
   {
      source.Validate();
      if (query.Pairs.IsDefaultOrEmpty || query.ShiftTicks == 0)
         throw new ArgumentException("Expected note pairs and a nonzero shiftTicks.");
      if (source.Revision == int.MaxValue) throw new ArgumentException("No further document revision is representable.");

      var byId = source.Notes.ToDictionary(note => note.Id, StringComparer.Ordinal);
      var attacks = new HashSet<string>(StringComparer.Ordinal);
      var releases = new HashSet<string>(StringComparer.Ordinal);
      int shift = query.ShiftTicks;
      foreach (var pair in query.Pairs)
      {
         ArgumentException Invalid(string reason) => new($"Pair ({pair.FirstId}, {pair.SecondId}): {reason}");
         if (pair.FirstId is null || !byId.TryGetValue(pair.FirstId, out var first))
            throw Invalid($"Unknown first event '{pair.FirstId}'.");
         if (pair.SecondId is null || !byId.TryGetValue(pair.SecondId, out var second))
            throw Invalid($"Unknown second event '{pair.SecondId}'.");
         if (first.PartId != second.PartId || first.OffsetTick + first.DurationTicks != second.OffsetTick)
            throw Invalid("Expected contiguous events in the same part.");
         if (shift <= -first.DurationTicks || shift >= second.DurationTicks)
            throw Invalid("Moving this boundary would leave a nonpositive duration.");
         if (!releases.Add(first.Id) || !attacks.Add(second.Id))
            throw Invalid("An event boundary was requested more than once.");
      }

      var notes = source.Notes.ToBuilder();
      var changes = ImmutableArray.CreateBuilder<RhythmChange>();
      for (int i = 0; i < notes.Count; i++)
      {
         var note = notes[i];
         int attackShift = attacks.Contains(note.Id) ? shift : 0;
         int releaseShift = releases.Contains(note.Id) ? shift : 0;
         if (attackShift == 0 && releaseShift == 0) continue;
         int offset = note.OffsetTick + attackShift;
         int duration = note.DurationTicks - attackShift + releaseShift;
         notes[i] = note with { OffsetTick = offset, DurationTicks = duration };
         changes.Add(new(note.Id, attackShift == 0 ? null : new(note.OffsetTick, offset),
            duration == note.DurationTicks ? null : new(note.DurationTicks, duration)));
      }
      var revised = source with { Revision = source.Revision + 1, Notes = notes.MoveToImmutable() };
      return new(revised, changes.ToImmutable());
   }
}
