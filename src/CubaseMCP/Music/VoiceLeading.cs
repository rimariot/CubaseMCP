// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Collega eventi per identità di voce e misura i moti fra due disposizioni del documento.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;

namespace CubaseMCP.Music;

/// <summary>Registro inclusivo assegnato a una voce per la transizione.</summary>
internal sealed record VoiceRegister(string VoiceId, int MinPitch, int MaxPitch);

/// <summary>Due istanti assoluti, profilo stilistico e vincoli per le disposizioni di arrivo.</summary>
internal sealed record VoiceLeadingQuery(int FromTick, int ToTick, string Profile, string? LockedBassVoiceId = null,
   ImmutableArray<VoiceRegister> Registers = default, int ChoiceLimit = 100_000);

/// <summary>Pesi del costo, espresso come somma di termini non negativi.</summary>
internal sealed record VoiceLeadingProfile(string Name, int PerSemitone, int PerMovingVoice, int PerCrossing, int PerParallelFifth)
{
   /// <summary>Restituisce i pesi pubblicati del profilo richiesto.</summary>
   internal static VoiceLeadingProfile Named(string name) => name switch
   {
      "contrapuntal" => new(name, 1, 2, 6, 12),
      "parallel-friendly" => new(name, 1, 2, 6, 0),
      _ => throw new ArgumentException("Unknown voice-leading profile: " + name)
   };
}

/// <summary>Evento con identità, realizzazione MIDI e bordi assoluti semiaperti.</summary>
internal sealed record VoiceEvent(string Id, string PartId, string VoiceId, int Channel, int Pitch, int StartTick, int EndTick, int Velocity);

/// <summary>Eventi della stessa voce logica che richiedono un'identità di linea ulteriore o un ingresso o un'uscita.</summary>
internal sealed record UnresolvedVoices(string VoiceId, string Reason, string[] FromEventIds, string[] ToEventIds,
   string[]? OverlappingIds = null);

/// <summary>Moto di una linea con distanza orientata ed estremi del registro attraversato.</summary>
internal sealed record VoiceMotion(VoiceEvent From, VoiceEvent To, int Semitones, int LowestPitch, int HighestPitch);

/// <summary>Fatti osservati per una coppia di linee, riferiti agli ID di arrivo. Gli intervalli sono orientati.</summary>
internal sealed record PairMotion(string FirstEventId, string SecondEventId, int FromInterval, int ToInterval,
   string Motion, bool Crossing, bool ParallelFifth);

/// <summary>Contributi al costo stilistico, confrontabili fra disposizioni valutate con gli stessi pesi.</summary>
internal sealed record VoicingCost(long Travel, long MovingVoices, long Crossings, long ParallelFifths)
{
   /// <summary>Somma da minimizzare per il profilo attivo.</summary>
   public long Total => Travel + MovingVoices + Crossings + ParallelFifths;
}

/// <summary>Misure per una disposizione completa e confronto degli eventi del basso con l'originale.</summary>
internal sealed record VoicingEvaluation(VoiceMotion[] Lines, PairMotion[] Pairs, int CommonNotes, long TotalSemitones,
   int FromSpan, int ToSpan, int CrossingCount, int ParallelFifthCount, bool IsWritten, bool? LockedBassPreserved, VoicingCost Cost);

/// <summary>Vincolo incompatibile e riferimenti alla voce o all'evento coinvolti quando disponibili.</summary>
internal sealed record VoicingConflict(string Reason, string? VoiceId = null, string? EventId = null,
   int[]? PitchClasses = null, int? RequiredSlots = null, string[]? EligibleEventIds = null);

/// <summary>Stato della ricerca delle due migliori disposizioni e limite di lavoro effettivo.</summary>
internal sealed record VoicingSearchInfo(int ExaminedChoices, int ChoiceLimit, bool Complete);

/// <summary>Giudizio sulle alternative. Il vantaggio è il costo della seconda meno quello della prima per ciascun criterio.</summary>
internal sealed record VoicingPreference(string Outcome, VoicingCost? AdvantageOverSecond);

/// <summary>Confronto di sola lettura con prove di identità, disposizione scritta e alternative ammissibili ordinate.</summary>
internal sealed class VoiceLeadingReport(string documentId, int revision, VoiceLeadingQuery query, VoiceLeadingProfile profile,
   VoiceEvent[] from, VoiceEvent[] to, VoiceEvent[] lockedBassEvents)
{
   /// <summary>Identità stabile del documento osservato.</summary>
   public string DocumentId { get; } = documentId;
   /// <summary>Revisione del documento osservato.</summary>
   public int Revision { get; } = revision;
   /// <summary>Istanti campionati e vincoli richiesti.</summary>
   public VoiceLeadingQuery Query { get; } = query;
   /// <summary>Pesi effettivi del confronto.</summary>
   public VoiceLeadingProfile Profile { get; } = profile;
   /// <summary>Note in suono al primo istante.</summary>
   public VoiceEvent[] From { get; } = from;
   /// <summary>Note scritte in suono al secondo istante.</summary>
   public VoiceEvent[] To { get; } = to;
   /// <summary>Intera linea vincolata usata per la verifica di identità e tempi.</summary>
   public VoiceEvent[] LockedBassEvents { get; } = lockedBassEvents;
   /// <summary>Esito dell'analisi di identità, fattibilità e preferenza.</summary>
   public string Status { get; internal set; } = "insufficientEvidence";
   /// <summary>Accoppiamenti irrisolti prima del calcolo dei moti.</summary>
   public UnresolvedVoices[] Unresolved { get; internal set; } = [];
   /// <summary>Vincoli che impediscono una disposizione ammissibile.</summary>
   public VoicingConflict[] Conflicts { get; internal set; } = [];
   /// <summary>Valutazione delle altezze scritte nel documento.</summary>
   public VoicingEvaluation? Written { get; internal set; }
   /// <summary>Fino a due disposizioni ammissibili in ordine di costo.</summary>
   public VoicingEvaluation[] Alternatives { get; internal set; } = [];
   /// <summary>Completezza del confronto quando sono stati richiesti registri.</summary>
   public VoicingSearchInfo? Search { get; internal set; }
   /// <summary>Motivazione della preferenza, disponibile a graduatoria completa.</summary>
   public VoicingPreference? Preference { get; internal set; }
}

/// <summary>Conduzione delle voci in due istanti del documento v1, indipendente dal canale MIDI e dall'ordine in altezza.</summary>
internal static class VoiceLeading
{
   /// <summary>Corrispondenza stabilita con l'ID dell'evento tenuto o con l'unica linea nella voce logica.</summary>
   internal sealed record Link(VoiceEvent From, VoiceEvent To);

   /// <summary>Analizza la disposizione scritta e cerca alternative nei registri specificati dal chiamante.</summary>
   internal static VoiceLeadingReport Compare(MusicalDocument document, VoiceLeadingQuery query, CancellationToken cancellation = default)
   {
      if (query.FromTick < 0 || query.ToTick <= query.FromTick) throw new ArgumentException("Expected 0 <= fromTick < toTick.");
      if (query.ChoiceLimit < 1) throw new ArgumentException("Expected a positive choiceLimit.");
      var projected = document.ToScoreNotes();
      var profile = VoiceLeadingProfile.Named(query.Profile);
      var voices = document.Voices.Select(v => v.Id).ToHashSet(StringComparer.Ordinal);
      if (query.LockedBassVoiceId is { } id && !voices.Contains(id)) throw new ArgumentException("Unknown lockedBassVoiceId.");
      if (query.Registers.IsDefault) query = query with { Registers = [] };
      var registers = new Dictionary<string, VoiceRegister>(StringComparer.Ordinal);
      foreach (var range in query.Registers)
      {
         if (range == null || !voices.Contains(range.VoiceId) || range.MinPitch < 0 || range.MaxPitch > 127 ||
            range.MinPitch > range.MaxPitch || !registers.TryAdd(range.VoiceId, range))
            throw new ArgumentException("Expected unique known voices and inclusive MIDI registers in 0..127.");
      }

      var parts = document.Parts.ToDictionary(p => p.Id);
      var events = document.Notes.Select(n =>
      {
         var note = projected[n.Id];
         return new VoiceEvent(n.Id, n.PartId, parts[n.PartId].VoiceId, note.Channel, note.Pitch, note.Tick,
            note.Tick + note.Duration, note.Velocity);
      }).OrderBy(n => n.VoiceId, StringComparer.Ordinal).ThenBy(n => n.StartTick).ThenBy(n => n.Id, StringComparer.Ordinal).ToArray();
      VoiceEvent[] At(int tick) => [.. events.Where(n => n.StartTick <= tick && tick < n.EndTick)];
      var report = new VoiceLeadingReport(document.DocumentId, document.Revision, query, profile, At(query.FromTick),
         At(query.ToTick), [.. events.Where(e => e.VoiceId == query.LockedBassVoiceId)]);
      var links = new List<Link>();
      var unresolved = new List<UnresolvedVoices>();
      var left = report.From.ToLookup(e => e.VoiceId);
      var right = report.To.ToLookup(e => e.VoiceId);
      var interior = events.Where(e => e.StartTick <= query.ToTick && e.EndTick > query.FromTick &&
         !(e.StartTick <= query.FromTick && e.EndTick > query.ToTick)).ToLookup(e => e.VoiceId);
      foreach (string voice in left.Select(g => g.Key).Union(right.Select(g => g.Key)).Order(StringComparer.Ordinal))
      {
         cancellation.ThrowIfCancellationRequested();
         var arrivals = right[voice].ToDictionary(e => e.Id);
         var departed = new List<VoiceEvent>();
         foreach (var before in left[voice])
         {
            if (arrivals.Remove(before.Id, out var held)) links.Add(new(before, held));
            else departed.Add(before);
         }
         if (departed.Count == 1 && arrivals.Count == 1)
         {
            var arrival = arrivals.Values.Single();
            if (FirstOverlap(interior[voice]) is { } overlap)
               unresolved.Add(new(voice, "ambiguousPairing", [departed[0].Id], [arrival.Id], overlap));
            else links.Add(new(departed[0], arrival));
         }
         else if (departed.Count + arrivals.Count != 0)
         {
            string reason = departed.Count > 0 && arrivals.Count > 0 ? "ambiguousPairing" : "entryOrExit";
            unresolved.Add(new(voice, reason, [.. departed.Select(n => n.Id)], [.. arrivals.Keys.Order(StringComparer.Ordinal)]));
         }
      }
      report.Unresolved = [.. unresolved];
      if (unresolved.Count != 0 || links.Count == 0)
      {
         if (unresolved.Any(u => u.Reason == "ambiguousPairing")) report.Status = "ambiguous";
         return report;
      }
      var identified = links.ToArray();
      report.Written = Evaluate(identified, [.. identified.Select(l => l.To.Pitch)], report, cancellation);
      VoicingSearch.Apply(identified, registers, report, cancellation);
      return report;
   }

   private static string[]? FirstOverlap(IEnumerable<VoiceEvent> ordered)
   {
      VoiceEvent? previous = null;
      foreach (var note in ordered)
      {
         if (previous != null && previous.EndTick > note.StartTick) return [previous.Id, note.Id];
         previous = note;
      }
      return null;
   }

   /// <summary>Misura gli spostamenti per identità e applica il profilo ai fatti osservati.</summary>
   internal static VoicingEvaluation Evaluate(Link[] links, int[] pitches, VoiceLeadingReport report, CancellationToken cancellation = default)
   {
      var lines = new VoiceMotion[links.Length];
      var pairs = new List<PairMotion>();
      bool written = true;
      long travel = 0;
      int common = 0, crossings = 0, fifths = 0;
      for (int i = 0; i < links.Length; i++)
      {
         cancellation.ThrowIfCancellationRequested();
         var (from, original) = links[i];
         var to = original with { Pitch = pitches[i] };
         int delta = to.Pitch - from.Pitch;
         written &= to == original;
         travel += Math.Abs(delta);
         if (delta == 0) common++;
         lines[i] = new(from, to, delta, Math.Min(from.Pitch, to.Pitch), Math.Max(from.Pitch, to.Pitch));
         for (int j = 0; j < i; j++)
         {
            var other = lines[j];
            int before = from.Pitch - other.From.Pitch, after = to.Pitch - other.To.Pitch;
            bool crossing = before * after < 0;
            string motion;
            if (delta == 0 && other.Semitones == 0) motion = "stationary";
            else if (delta == 0 || other.Semitones == 0) motion = "oblique";
            else if (Math.Sign(delta) != Math.Sign(other.Semitones)) motion = "contrary";
            else if (!crossing && before % 12 == after % 12) motion = "parallel";
            else motion = "similar";
            bool fifth = motion == "parallel" && Math.Abs(before) % 12 == 7;
            if (crossing) crossings++;
            if (fifth) fifths++;
            pairs.Add(new(other.To.Id, to.Id, before, after, motion, crossing, fifth));
         }
      }
      var profile = report.Profile;
      var cost = new VoicingCost(travel * profile.PerSemitone, (lines.Length - common) * (long)profile.PerMovingVoice,
         crossings * (long)profile.PerCrossing, fifths * (long)profile.PerParallelFifth);
      bool? bassPreserved = null;
      if (report.Query.LockedBassVoiceId != null)
      {
         var proposed = lines.ToDictionary(l => l.To.Id, l => l.To);
         bassPreserved = report.LockedBassEvents.All(e => proposed.GetValueOrDefault(e.Id, e) == e);
      }
      return new(lines, [.. pairs], common, travel, report.From.Max(e => e.Pitch) - report.From.Min(e => e.Pitch),
         pitches.Max() - pitches.Min(), crossings, fifths, written, bassPreserved, cost);
   }
}
