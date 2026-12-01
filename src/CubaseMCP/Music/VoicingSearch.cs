// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Cerca le due disposizioni meno costose conservando classi, raddoppi e vincoli del documento.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

namespace CubaseMCP.Music;

/// <summary>Ricerca finita delle assegnazioni di altezze alle linee identificate nella sonorità di arrivo.</summary>
internal static class VoicingSearch
{
   private sealed record Slot(int Index, int[] Pitches, int ClassMask);

   /// <summary>Applica prima i vincoli inderogabili e poi ordina le alternative ammissibili per costo stilistico.</summary>
   internal static void Apply(VoiceLeading.Link[] links, Dictionary<string, VoiceRegister> registers, VoiceLeadingReport report, CancellationToken cancellation)
   {
      var problems = new List<VoicingConflict>();
      int floor = 0;
      if (report.Query.LockedBassVoiceId is { } bass)
      {
         var bassLines = links.Where(l => l.From.VoiceId == bass).ToArray();
         if (bassLines.Length != 1) problems.Add(new("expectedOneLockedBassLine", bass));
         else
         {
            var line = bassLines[0];
            if (line.From.Pitch != report.From.Min(e => e.Pitch)) problems.Add(new("lockedVoiceAboveSourceBass", bass, line.From.Id));
            floor = line.To.Pitch;
         }
      }
      var activeVoices = links.Select(l => l.From.VoiceId).ToHashSet(StringComparer.Ordinal);
      foreach (string voice in registers.Keys.Order(StringComparer.Ordinal))
         if (!activeVoices.Contains(voice)) problems.Add(new("registerVoiceInactive", voice));

      int[] remaining = new int[12];
      var movable = new List<int>();
      for (int i = 0; i < links.Length; i++)
      {
         var (from, to) = links[i];
         registers.TryGetValue(from.VoiceId, out var range);
         if (range != null && (from.Pitch < range.MinPitch || from.Pitch > range.MaxPitch))
            problems.Add(new("sourceOutsideRegister", from.VoiceId, from.Id));
         if (range != null && from.Id != to.Id && from.VoiceId != report.Query.LockedBassVoiceId)
         {
            movable.Add(i);
            remaining[to.Pitch % 12]++;
         }
         else
         {
            if (range != null && (to.Pitch < range.MinPitch || to.Pitch > range.MaxPitch))
               problems.Add(new("fixedTargetOutsideRegister", to.VoiceId, to.Id));
            if (to.Pitch < floor) problems.Add(new("fixedTargetBelowLockedBass", to.VoiceId, to.Id));
         }
      }
      var slots = new List<Slot>();
      foreach (int i in movable)
      {
         var link = links[i];
         var range = registers[link.To.VoiceId];
         var pitches = Enumerable.Range(range.MinPitch, range.MaxPitch - range.MinPitch + 1)
            .Where(p => p >= floor && remaining[p % 12] > 0)
            .OrderBy(p => Math.Abs(p - link.From.Pitch)).ThenBy(p => p).ToArray();
         if (pitches.Length == 0) problems.Add(new("noTargetPitchInRegister", range.VoiceId, link.To.Id));
         slots.Add(new(i, pitches, pitches.Aggregate(0, (mask, p) => mask | 1 << (p % 12))));
      }
      if (problems.Count == 0 && MissingCapacity(slots, remaining, links) is { } conflict) problems.Add(conflict);
      if (problems.Count > 0)
      {
         report.Conflicts = [.. problems];
         report.Status = "incompatible";
         return;
      }
      if (registers.Count == 0)
      {
         report.Status = "observed";
         return;
      }
      Rank(links, [.. slots.OrderBy(s => s.Pitches.Length).ThenBy(s => s.Index)], remaining, report, cancellation);
   }

   // Per il criterio di Hall, ogni sottoinsieme delle classi richieste deve trovare abbastanza eventi distinti.
   private static VoicingConflict? MissingCapacity(List<Slot> slots, int[] remaining, VoiceLeading.Link[] links)
   {
      int mask = 0;
      for (int pc = 0; pc < 12; pc++) if (remaining[pc] > 0) mask |= 1 << pc;
      for (int subset = mask; subset > 0; subset = (subset - 1) & mask)
      {
         int required = 0;
         for (int pc = 0; pc < 12; pc++) if ((subset & (1 << pc)) != 0) required += remaining[pc];
         if (slots.Count(s => (s.ClassMask & subset) != 0) >= required) continue;
         return new("insufficientRegisterCapacity", PitchClasses: [.. Enumerable.Range(0, 12).Where(pc => (subset & (1 << pc)) != 0)],
            RequiredSlots: required, EligibleEventIds: [.. slots.Where(s => (s.ClassMask & subset) != 0).Select(s => links[s.Index].To.Id)]);
      }
      return null;
   }

   private static void Rank(VoiceLeading.Link[] links, Slot[] slots, int[] remaining, VoiceLeadingReport report, CancellationToken cancellation)
   {
      int[] pitches = [.. links.Select(l => l.To.Pitch)];
      var best = new List<VoicingEvaluation>(2);
      var profile = report.Profile;
      long LineCost(int index, int pitch)
      {
         int delta = Math.Abs(pitch - links[index].From.Pitch);
         return delta == 0 ? 0 : (long)delta * profile.PerSemitone + profile.PerMovingVoice;
      }

      // Il minimo indipendente di ciascuna linea è un limite inferiore anche in presenza di incroci e parallele.
      long[] suffix = new long[slots.Length + 1], prefix = new long[slots.Length + 1];
      for (int d = slots.Length - 1; d >= 0; d--)
         suffix[d] = suffix[d + 1] + LineCost(slots[d].Index, slots[d].Pitches[0]);
      prefix[0] = links.Select((l, i) => LineCost(i, l.To.Pitch)).Sum() - slots.Sum(s => LineCost(s.Index, pitches[s.Index]));
      int[] next = new int[slots.Length];
      int examined = 0, depth = 0;
      while (depth >= 0)
      {
         cancellation.ThrowIfCancellationRequested();
         if (depth == slots.Length)
         {
            var candidate = VoiceLeading.Evaluate(links, pitches, report, cancellation);
            int position = best.FindIndex(c => candidate.Cost.Total < c.Cost.Total);
            if (position < 0) position = best.Count;
            if (position < 2)
            {
               best.Insert(position, candidate);
               if (best.Count > 2) best.RemoveAt(2);
            }
         }
         else if (next[depth] < slots[depth].Pitches.Length)
         {
            if (examined == report.Query.ChoiceLimit) break;
            examined++;
            var slot = slots[depth];
            int pitch = slot.Pitches[next[depth]++];
            long cost = prefix[depth] + LineCost(slot.Index, pitch);
            if (remaining[pitch % 12] == 0 || (best.Count == 2 && cost + suffix[depth + 1] >= best[1].Cost.Total)) continue;
            pitches[slot.Index] = pitch;
            remaining[pitch % 12]--;
            prefix[++depth] = cost;
            continue;
         }
         else next[depth] = 0;

         depth--;
         if (depth >= 0) remaining[pitches[slots[depth].Index] % 12]++;
      }
      report.Search = new(examined, report.Query.ChoiceLimit, depth < 0);
      report.Status = depth < 0 ? "ranked" : "searchIncomplete";
      report.Alternatives = [.. best];
      if (depth >= 0) return;
      if (best.Count == 1) report.Preference = new("onlyFeasible", null);
      else
      {
         var first = best[0].Cost;
         var second = best[1].Cost;
         var advantage = new VoicingCost(second.Travel - first.Travel, second.MovingVoices - first.MovingVoices,
            second.Crossings - first.Crossings, second.ParallelFifths - first.ParallelFifths);
         report.Preference = new(advantage.Total == 0 ? "equalCost" : "lowerCost", advantage);
      }
   }
}
