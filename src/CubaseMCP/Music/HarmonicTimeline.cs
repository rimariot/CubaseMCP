// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Ricostruisce le sonorità in una finestra di tick a partire da attacchi, rilasci e metrica del documento.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

namespace CubaseMCP.Music;

/// <summary>Riferimento alla nota originale, con voce logica e altezza osservata.</summary>
internal sealed record NoteEvidence(string Id, string VoiceId, int Pitch);

/// <summary>Nota di passaggio possibile e riferimenti ai due attacchi che sostengono il moto per grado.</summary>
internal sealed record PassingEvidence(NoteEvidence Note, string FromId, string ToId);

/// <summary>Attacchi ravvicinati e note tenute, valutati al tick comune indicato da SampleTick.</summary>
internal sealed record HarmonicFrame(int Tick, int SampleTick, long Bar, int Beat, int BassPitch, string[] BassIds,
   NoteEvidence[] Notes, PassingEvidence[] PossiblePassingNotes);

/// <summary>Proiezione metrica e verticale per l'analisi di una sezione a tonalità costante.</summary>
internal sealed class HarmonicTimeline
{
   /// <summary>Massima distanza dal primo attacco del gruppo a 480 tick per quarto.</summary>
   internal const int OnsetTolerance = 3;
   private sealed record Event(NoteEvidence Note, string PartId, int Start, int End, bool ShortOffbeat);
   private sealed record MeterSegment(MeterChange Meter, long FirstBar);
   private readonly Event[] events;
   private readonly MeterSegment[] meters;
   private readonly int whole;

   /// <summary>Convalida il documento, risolve le parti e prepara le posizioni assolute.</summary>
   internal HarmonicTimeline(MusicalDocument document)
   {
      var projected = document.ToScoreNotes();
      whole = 4 * document.TicksPerQuarter;
      meters = new MeterSegment[document.MeterMap.Length];
      long bar = 1;
      for (int i = 0; i < meters.Length; i++)
      {
         var meter = document.MeterMap[i];
         if (i > 0)
         {
            var previous = meters[i - 1].Meter;
            long elapsed = (long)(meter.Tick - previous.Tick) * previous.Denominator;
            long length = (long)whole * previous.Numerator;
            bar += (elapsed + length - 1) / length;
         }
         meters[i] = new(meter, bar);
      }
      var voices = document.Voices.ToDictionary(v => v.Id);
      var parts = document.Parts.ToDictionary(p => p.Id, p => voices[p.VoiceId]);
      events = document.Notes.Select(note =>
      {
         var voice = parts[note.PartId];
         var actual = projected[note.Id];
         bool weak = voice.Role is not ("chords" or "bass") && actual.Duration <= document.TicksPerQuarter / 4 &&
            !Position(actual.Tick).NearBeat;
         return new Event(new(note.Id, voice.Id, actual.Pitch), note.PartId, actual.Tick, actual.Tick + actual.Duration, weak);
      }).ToArray();
   }

   private (long Bar, int Beat, bool NearBeat) Position(int tick)
   {
      int low = 0, high = meters.Length - 1;
      while (low < high)
      {
         int mid = low + (high - low + 1) / 2;
         if (meters[mid].Meter.Tick <= tick) low = mid;
         else high = mid - 1;
      }
      var (meter, bar) = meters[low];
      long units = (long)(tick - meter.Tick) * meter.Denominator;
      long beats = units / whole;
      long phase = units % whole;
      return (bar + beats / meter.Numerator, (int)(beats % meter.Numerator) + 1,
         Math.Min(phase, whole - phase) <= (long)OnsetTolerance * meter.Denominator);
   }

   /// <summary>Campiona agli attacchi, all'ingresso della finestra e ai cambi di metrica con note tenute.</summary>
   internal HarmonicFrame[] Frames(int start, int end, CancellationToken cancellation = default)
   {
      var visible = events.Where(e => e.Start < end && e.End > start).ToArray();
      var neighbors = PassingNeighbors(visible);
      var attacks = visible.ToLookup(e => Math.Max(start, e.Start));
      var ticks = attacks.Select(g => g.Key).Concat(meters.Select(m => m.Meter.Tick).Where(t => t > start && t < end))
         .Distinct().Order().ToArray();
      var frames = new List<HarmonicFrame>();
      var active = new List<Event>();
      for (int i = 0; i < ticks.Length; i++)
      {
         cancellation.ThrowIfCancellationRequested();
         int first = ticks[i];
         active.RemoveAll(e => e.End <= first);
         active.AddRange(attacks[first]);
         if (active.Count == 0) continue;
         var position = Position(first);
         int release = active.Min(e => e.End);
         while (i + 1 < ticks.Length && ticks[i + 1] - first <= OnsetTolerance &&
            ticks[i + 1] < release && Position(ticks[i + 1]).Bar == position.Bar)
         {
            foreach (var note in attacks[ticks[++i]])
            {
               active.Add(note);
               release = Math.Min(release, note.End);
            }
         }
         var ordered = active.OrderBy(e => e.Note.Pitch).ThenBy(e => e.Note.Id, StringComparer.Ordinal).ToArray();
         int bass = ordered[0].Note.Pitch;
         bool Passing(Event e) => e.Note.Pitch > bass && neighbors.ContainsKey(e.Note.Id);
         frames.Add(new(first, ticks[i], position.Bar, position.Beat, bass,
            [.. ordered.Where(e => e.Note.Pitch == bass).Select(e => e.Note.Id)],
            [.. ordered.Where(e => !Passing(e)).Select(e => e.Note)],
            [.. ordered.Where(Passing).Select(e => neighbors[e.Note.Id])]));
      }
      return frames.ToArray();
   }

   private Dictionary<string, PassingEvidence> PassingNeighbors(Event[] visible)
   {
      var found = new Dictionary<string, PassingEvidence>(StringComparer.Ordinal);
      foreach (var part in visible.GroupBy(e => e.PartId))
      {
         if (!part.Any(e => e.ShortOffbeat)) continue;
         var groups = part.GroupBy(e => e.Start).OrderBy(g => g.Key).ToArray();
         for (int i = 1; i < groups.Length - 1; i++)
         {
            if (groups[i - 1].Count() != 1 || groups[i].Count() != 1 || groups[i + 1].Count() != 1) continue;
            var from = groups[i - 1].First();
            var note = groups[i].First();
            var to = groups[i + 1].First();
            if (!note.ShortOffbeat || note.Start - from.Start > whole / 4 || to.Start - note.Start > whole / 4) continue;
            if (from.End - note.Start > OnsetTolerance || note.End - to.Start > OnsetTolerance) continue;
            int first = note.Note.Pitch - from.Note.Pitch, second = to.Note.Pitch - note.Note.Pitch;
            if ((first is 1 or 2 && second is 1 or 2) || (first is -1 or -2 && second is -1 or -2))
               found.Add(note.Note.Id, new(note.Note, from.Note.Id, to.Note.Id));
         }
      }
      return found;
   }
}
