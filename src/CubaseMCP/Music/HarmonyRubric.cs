// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Confronta le armonizzazioni simboliche misurando la melodia, le triadi e i movimenti tra battute.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

namespace CubaseMCP.Music;

/// <summary>Misure di una battuta ricavate dagli eventi, con le altezze ordinate dal basso verso l'acuto.</summary>
internal sealed record RubricBar(string MelodyPartId, int Degree, string Root, string Quality, int[] Pitches, long ChordToneTicks, long MelodyTicks,
   string[] ChordToneEventIds, int MelodyGapSemitones);

/// <summary>Riscontri tecnici di una revisione, compresi i vincoli del brief e il moto delle voci in semitoni.</summary>
internal sealed record HarmonyAssessment(string Id, string DocumentId, int Revision, int MelodyNotes, int MatchingMelodyNotes,
   bool MelodyPreserved, long ChordToneTicks, long MelodyTicks, decimal ChordTonePercent, int LowestPitch, int HighestPitch,
   bool WithinRegister, int MinimumMelodyGapSemitones, long TotalMotionSemitones, int LargestLeapSemitones,
   int DistinctDegrees, bool DegreesInPalette, int RequiredFinalDegree, bool FinalDegreeMatches, RubricBar[] Bars);

/// <summary>Confronto delle due revisioni con il medesimo riferimento melodico e il registro richiesto.</summary>
internal sealed record HarmonyRubricReport(string MelodyDocumentId, int MelodyRevision, string Tonic, string Mode, int ReferenceMelodyNotes,
   int MinPitch, int MaxPitch, HarmonyAssessment[] Alternatives)
{
   /// <summary>Il giudizio musicale è riservato all'ascolto del musicista.</summary>
   public string MusicalPreference => "requires_listening";
}

/// <summary>Misura le partiture effettive del rapporto di armonizzazione nell'ordine delle proposte.</summary>
internal static class HarmonyRubric
{
   /// <summary>Legge le due partiture e ricava le misure dagli eventi delle revisioni presenti nel rapporto.</summary>
   internal static HarmonyRubricReport Compare(HarmonizationResult source, CancellationToken token = default)
   {
      token.ThrowIfCancellationRequested();
      var brief = source.Harmony;
      if (brief.SchemaVersion != 1 || brief.MinPitch < 0 || brief.MaxPitch > 127 || brief.MinPitch > brief.MaxPitch ||
         brief.Alternatives.IsDefault || brief.Alternatives.Length != 2 || brief.Alternatives.Any(p => p is null ||
            string.IsNullOrWhiteSpace(p.Id) || p.Degrees.IsDefaultOrEmpty || p.Degrees.Any(d => d is < 1 or > 7) || !p.Degrees.Contains(p.FinalDegree)))
         throw new ArgumentException("Expected a v1 harmony brief with two palettes and a valid register.");
      var palettes = brief.Alternatives.ToDictionary(p => p.Id);
      if (source.Alternatives.IsDefault || source.Alternatives.Length != 2 || source.Alternatives.Any(p => p is null) ||
         !palettes.Keys.ToHashSet().SetEquals(source.Alternatives.Select(p => p.Id)))
         throw new ArgumentException("Expected the two distinct proposals named in the brief.");

      var melody = source.Melody.Document;
      var reference = DocumentReview.Preview(melody, token).Events.ToDictionary(n => n.EventId);
      var scale = BriefHarmonizer.ReferenceScale(source.Melody.Brief);
      if (melody.DocumentId != source.Melody.Brief.Id || melody.Voices is not [{ Id: "lead" }] || melody.Parts.IsEmpty ||
         melody.KeyMap is not [var key] || key.Tonic != scale.Tonic.Name.ToString() || key.Mode != source.Melody.Brief.Mode)
         throw new ArgumentException("Expected the single-key lead score identified by the melody brief.");

      var triads = Enumerable.Range(1, 7).Select(degree => TertianChord.FromDegree(scale, degree, 3)).ToArray();
      var parts = melody.Parts.OrderBy(p => p.StartTick).ToArray();
      var expectedParts = parts.Concat(parts.Select(p => p with { Id = p.Id + ".harmony", VoiceId = "harmony" })).ToHashSet();
      var results = source.Alternatives.Select(phrase =>
      {
         var doc = phrase.Document;
         var events = DocumentReview.Preview(doc, token).Events;
         if (doc.DocumentId != $"{melody.DocumentId}.{phrase.Id}" || !expectedParts.SetEquals(doc.Parts) ||
            !doc.MeterMap.SequenceEqual(melody.MeterMap) || !doc.TempoMap.SequenceEqual(melody.TempoMap) || !doc.KeyMap.SequenceEqual(melody.KeyMap))
            throw new ArgumentException($"Incompatible score or timeline for '{phrase.Id}'.");
         var byPart = events.ToLookup(n => n.PartId);
         var bars = parts.Select(p => MeasureBar(p, byPart, triads, token)).ToArray();
         int matching = events.Count(n => reference.TryGetValue(n.EventId, out var original) && original == n);
         int melodyNotes = events.Count(n => n.VoiceId == "lead");
         return Assess(phrase, palettes[phrase.Id], brief, bars, matching, melodyNotes, reference.Count);
      }).ToArray();
      return new(melody.DocumentId, melody.Revision, key.Tonic, key.Mode, reference.Count, brief.MinPitch, brief.MaxPitch, results);
   }

   private static RubricBar MeasureBar(MusicalPart part, ILookup<string, MidiPreviewNote> events, TertianChord[] triads, CancellationToken token)
   {
      token.ThrowIfCancellationRequested();
      var lead = events[part.Id].ToArray();
      var chord = events[part.Id + ".harmony"].ToArray();
      if (lead.Length == 0 || chord.Length != 3 || chord.Any(n => n.Tick != part.StartTick || n.DurationTicks != part.EndTick - part.StartTick))
         throw new ArgumentException($"Expected melody notes and a sustained triad in '{part.Id}'.");
      int[] pitches = [.. chord.Select(n => n.Pitch).Order()];
      var classes = pitches.Select(p => p % 12).ToHashSet();
      int index = Array.FindIndex(triads, t => t.Bass.Midi % 12 == pitches[0] % 12 && classes.SetEquals(t.Tones.Select(n => n.Midi % 12)));
      if (index < 0) throw new ArgumentException($"Expected a diatonic root-position triad in '{part.Id}'.");
      var matches = lead.Where(n => classes.Contains(n.Pitch % 12)).ToArray();
      return new(part.Id, index + 1, triads[index].Root.ToString(), triads[index].Quality.ToString(), pitches,
         matches.Sum(n => (long)n.DurationTicks), lead.Sum(n => (long)n.DurationTicks), [.. matches.Select(n => n.EventId)],
         lead.Min(n => n.Pitch) - pitches[^1]);
   }

   private static HarmonyAssessment Assess(HarmonizedPhrase phrase, HarmonicPalette palette, HarmonizationBrief brief,
      RubricBar[] bars, int matching, int melodyNotes, int expectedNotes)
   {
      long motion = 0;
      int largestLeap = 0;
      for (int i = 1; i < bars.Length; i++)
         for (int voice = 0; voice < 3; voice++)
         {
            int distance = Math.Abs(bars[i].Pitches[voice] - bars[i - 1].Pitches[voice]);
            motion += distance;
            largestLeap = Math.Max(largestLeap, distance);
         }
      long covered = bars.Sum(b => b.ChordToneTicks), total = bars.Sum(b => b.MelodyTicks);
      int low = bars.Min(b => b.Pitches[0]), high = bars.Max(b => b.Pitches[^1]);
      return new(phrase.Id, phrase.Document.DocumentId, phrase.Document.Revision, melodyNotes, matching,
         matching == expectedNotes && matching == melodyNotes, covered, total, Math.Round(100m * covered / total, 2),
         low, high, low >= brief.MinPitch && high <= brief.MaxPitch, bars.Min(b => b.MelodyGapSemitones), motion, largestLeap,
         bars.Select(b => b.Degree).Distinct().Count(), bars.All(b => palette.Degrees.Contains(b.Degree)),
         palette.FinalDegree, bars[^1].Degree == palette.FinalDegree, bars);
   }
}
