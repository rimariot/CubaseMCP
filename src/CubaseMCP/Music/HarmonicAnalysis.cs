// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Confronta ipotesi tonali su una finestra del documento e collega ogni lettura agli eventi osservati.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Numerics;

namespace CubaseMCP.Music;

/// <summary>Ipotesi tonale con punteggio, copertura e riferimenti ai bassi che hanno contribuito al punteggio.</summary>
internal sealed record KeyHypothesis(string Tonic, string Mode, int Score, string[] InScaleIds, string[] OutsideScaleIds,
   string[] OpeningTonicIds, string[] ClosingTonicIds, string[] ApproachFromFifthIds);

/// <summary>Lettura degli accordi condizionata alla tonica e al modo indicati.</summary>
internal sealed record TonalReading(string Tonic, string Mode, ChordReading[] Frames, HarmonicChange[] Progression);

/// <summary>Sezione della finestra con dichiarazione originale facoltativa, stime ordinate e osservazioni comuni.</summary>
internal sealed record HarmonicSection(int StartTick, int EndTick, KeyChange? DeclaredKey, string KeyStatus,
   KeyHypothesis[] Keys, HarmonicFrame[] Frames, TonalReading[] Readings);

/// <summary>Analisi di una revisione immutabile nella finestra semiaperta indicata.</summary>
internal sealed record HarmonyReport(string DocumentId, int Revision, int StartTick, int EndTick, int OnsetToleranceTicks,
   string ChordSpellingSource, HarmonicSection[] Sections);

/// <summary>Analizza il documento con la tonalità dichiarata o con un confronto fra toniche e profili conosciuti.</summary>
internal static class HarmonicAnalysis
{
   private sealed record KeyScore(string Tonic, string Mode, MusicalScale Scale, int Mask, int Score);
   private static readonly string[] Tonics = ["C", "Db", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];

   /// <summary>Restituisce indizi, ipotesi e cambi armonici con riferimenti agli ID del documento.</summary>
   internal static HarmonyReport Analyze(MusicalDocument document, int start, int end, CancellationToken cancellation = default)
   {
      if (start < 0 || end <= start) throw new ArgumentException("Expected 0 <= startTick < endTick.");
      var timeline = new HarmonicTimeline(document);
      var sections = new List<HarmonicSection>();
      int from = start;
      KeyChange? declared = null;
      foreach (var change in document.KeyMap)
      {
         if (change.Tick >= end) break;
         if (change.Tick > start)
         {
            sections.Add(AnalyzeSection(from, change.Tick, declared, timeline.Frames(from, change.Tick, cancellation), cancellation));
            from = change.Tick;
         }
         declared = change;
      }
      sections.Add(AnalyzeSection(from, end, declared, timeline.Frames(from, end, cancellation), cancellation));
      return new(document.DocumentId, document.Revision, start, end, HarmonicTimeline.OnsetTolerance, "inferredFromMidi", [.. sections]);
   }

   private static HarmonicSection AnalyzeSection(int start, int end, KeyChange? declared, HarmonicFrame[] frames, CancellationToken cancellation)
   {
      var notes = frames.SelectMany(f => f.Notes).DistinctBy(n => n.Id).OrderBy(n => n.Id, StringComparer.Ordinal).ToArray();
      int observed = PitchMask(notes);
      int count = BitOperations.PopCount((uint)observed);
      if (declared is null && count < 2) return new(start, end, null, "indeterminate", [], frames, []);
      var closing = frames.LastOrDefault();
      var opening = frames.FirstOrDefault();
      var approach = closing == null ? null : frames.LastOrDefault(f => f.BassPitch % 12 != closing.BassPitch % 12);

      KeyScore Evaluate(string tonic, string mode)
      {
         var pattern = ScalePattern.Find(mode) ?? throw new ArgumentException("Unsupported key mode: " + mode);
         if (tonic.Length == 0 || tonic.Skip(1).Any(c => c is not ('#' or 'b')))
            throw new ArgumentException("Expected a key tonic without an octave.");
         var scale = new MusicalScale(SpelledPitch.Parse(tonic + "3"), pattern);
         int mask = scale.Tones.Aggregate(0, (m, n) => m | 1 << (n.Midi % 12));
         int inside = BitOperations.PopCount((uint)(observed & mask));
         int root = scale.Tonic.Midi % 12;
         int score = 3 * inside - 4 * (count - inside);
         if (opening?.BassPitch % 12 == root) score += 2;
         if (closing?.BassPitch % 12 == root)
         {
            score += 3;
            if (approach?.BassPitch % 12 == (root + 7) % 12) score += 2;
         }
         return new(tonic, mode, scale, mask, score);
      }

      var ranked = declared is { } key ? [Evaluate(key.Tonic, key.Mode)] :
         (from tonic in Tonics from mode in ScalePattern.Names select Evaluate(tonic, mode))
         .OrderByDescending(k => k.Score).ThenBy(k => k.Tonic, StringComparer.Ordinal).ThenBy(k => k.Mode, StringComparer.Ordinal).ToArray();
      int cutoff = ranked[Math.Min(2, ranked.Length - 1)].Score;
      KeyHypothesis Explain(KeyScore k)
      {
         int root = k.Scale.Tonic.Midi % 12;
         return new(k.Tonic, k.Mode, k.Score,
            [.. notes.Where(n => (k.Mask & (1 << (n.Pitch % 12))) != 0).Select(n => n.Id)],
            [.. notes.Where(n => (k.Mask & (1 << (n.Pitch % 12))) == 0).Select(n => n.Id)],
            opening != null && opening.BassPitch % 12 == root ? opening.BassIds : [],
            closing != null && closing.BassPitch % 12 == root ? closing.BassIds : [],
            closing?.BassPitch % 12 == root && approach != null && approach.BassPitch % 12 == (root + 7) % 12 ? approach.BassIds : []);
      }
      var best = ranked.TakeWhile(k => k.Score == ranked[0].Score).ToArray();
      string status = declared.HasValue ? "declared" : best.Length == 1 && count >= 3 ? "estimated" : "ambiguous";
      return new(start, end, declared, status, [.. ranked.TakeWhile(k => k.Score >= cutoff).Select(Explain)], frames,
         [.. best.Select(k => ChordInterpretation.Read(k.Tonic, k.Mode, k.Scale, frames, cancellation))]);
   }

   /// <summary>Restituisce le classi cromatiche presenti. I raddoppi mantengono gli ID e pesano una volta.</summary>
   internal static int PitchMask(IEnumerable<NoteEvidence> notes) => notes.Aggregate(0, (mask, n) => mask | 1 << (n.Pitch % 12));
}
