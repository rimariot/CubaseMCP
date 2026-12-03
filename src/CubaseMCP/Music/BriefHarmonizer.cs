// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Armonizza una frase da brief con due progressioni di triadi e motiva ogni scelta sulla melodia.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;

namespace CubaseMCP.Music;

/// <summary>Gradi ammessi in ordine di preferenza e grado di chiusura obbligatorio.</summary>
internal sealed record HarmonicPalette(string Id, ImmutableArray<int> Degrees, int FinalDegree);

/// <summary>Richiesta di due armonizzazioni in un registro MIDI inclusivo, sotto la melodia.</summary>
internal sealed record HarmonizationBrief(int SchemaVersion, string Request, int MinPitch, int MaxPitch, int Velocity,
   ImmutableArray<HarmonicPalette> Alternatives);

/// <summary>Accordo scelto e durata delle note melodiche appartenenti alla triade nella battuta.</summary>
internal sealed record BarHarmony(string MelodyPartId, int Degree, string Root, string Quality, string Reason,
   int ChordToneTicks, int MelodyTicks, ImmutableArray<string> ChordToneEventIds);

/// <summary>Partitura indipendente di una proposta con le evidenze per battuta.</summary>
internal sealed record HarmonizedPhrase(string Id, MusicalDocument Document, ImmutableArray<BarHarmony> Bars);

/// <summary>Brief, melodia di riferimento e due realizzazioni simboliche complete.</summary>
internal sealed record HarmonizationResult(BriefComposition Melody, HarmonizationBrief Harmony, ImmutableArray<HarmonizedPhrase> Alternatives);

/// <summary>Realizza triadi diatoniche in stato fondamentale conservando la frase originale.</summary>
internal static partial class BriefHarmonizer
{
   /// <summary>Genera due partiture distinte dal medesimo tema e conserva le provenienze degli eventi melodici.</summary>
   internal static HarmonizationResult Compose(CompositionBrief melody, HarmonizationBrief harmony, CancellationToken token = default)
   {
      token.ThrowIfCancellationRequested();
      if (harmony.SchemaVersion != 1 || string.IsNullOrWhiteSpace(harmony.Request) ||
         harmony.MinPitch < 0 || harmony.MaxPitch > 127 || harmony.MinPitch > harmony.MaxPitch || harmony.Velocity is < 1 or > 127)
         throw new ArgumentException("Expected a v1 harmony brief with a request, MIDI register and velocity.");
      if (harmony.Alternatives.IsDefault || harmony.Alternatives.Length != 2)
         throw new ArgumentException("Expected two harmonic alternatives.");
      var ids = new HashSet<string>(StringComparer.Ordinal);
      foreach (var palette in harmony.Alternatives)
      {
         if (palette is null || string.IsNullOrWhiteSpace(palette.Id) || palette.Id != palette.Id.Trim() || !ids.Add(palette.Id) ||
            palette.Degrees.IsDefaultOrEmpty || palette.Degrees.Any(d => d is < 1 or > 7) ||
            palette.Degrees.Distinct().Count() != palette.Degrees.Length || !palette.Degrees.Contains(palette.FinalDegree))
            throw new ArgumentException("Expected distinct alternatives with ordered unique degrees in 1..7 and a final degree in the palette.");
      }

      var source = BriefComposer.Compose(melody, token);
      var scale = ReferenceScale(melody);
      var chords = harmony.Alternatives.SelectMany(p => p.Degrees).Distinct().ToDictionary(d => d, d => TertianChord.FromDegree(scale, d, 3));
      var notesByPart = source.Document.Notes.ToLookup(n => n.PartId);
      var proposals = harmony.Alternatives.Select(p => Realize(source.Document, notesByPart, chords, harmony, p, token)).ToImmutableArray();
      if (proposals[0].Bars.Select(b => b.Degree).SequenceEqual(proposals[1].Bars.Select(b => b.Degree)))
         throw new ArgumentException("The two palettes yield the same progression for this melody.");
      return new(source, harmony, proposals);
   }

   /// <summary>Ricostruisce la scala del brief in un registro di riferimento per le triadi diatoniche.</summary>
   internal static MusicalScale ReferenceScale(CompositionBrief melody)
   {
      var tonic = SpelledPitch.Parse(melody.Tonic);
      // Calcola le triadi in un'ottava centrale. Il registro effettivo viene scelto per battuta.
      var reference = new SpelledPitch(tonic.Name, tonic.Octave + 4 - tonic.Midi / 12);
      return new(reference, ScalePattern.Find(melody.Mode) ?? throw new ArgumentException("Unknown scale in melody brief."));
   }

   /// <summary>Riscontro armonico e altezze della triade ordinata dal basso verso l'acuto.</summary>
   private sealed record VoicedChord(BarHarmony Evidence, int[] Pitches);

   private static VoicedChord? VoiceChord(MusicalNote[] theme, HarmonizationBrief harmony, int degree, TertianChord chord, string reason)
   {
      int ceiling = Math.Min(harmony.MaxPitch, theme.Min(n => n.Pitch) - 1);
      // Posizione più acuta in stato fondamentale che rispetti sia il registro sia la melodia.
      int top = chord.Tones[^1].Midi;
      int targetTop = ceiling - ((ceiling - top) % 12 + 12) % 12;
      int shift = targetTop - top;
      if (chord.Bass.Midi + shift < harmony.MinPitch) return null;
      var matches = theme.Where(n => chord.Tones.Any(t => t.Midi % 12 == n.Pitch % 12)).ToArray();
      var evidence = new BarHarmony(theme[0].PartId, degree, chord.Root.ToString(), chord.Quality.ToString(), reason,
         matches.Sum(n => n.DurationTicks), theme.Sum(n => n.DurationTicks), [.. matches.Select(n => n.Id)]);
      return new(evidence, [.. chord.Tones.Select(t => t.Midi + shift)]);
   }

   private static HarmonizedPhrase Realize(MusicalDocument melody, ILookup<string, MusicalNote> notesByPart,
      Dictionary<int, TertianChord> chords, HarmonizationBrief harmony, HarmonicPalette palette, CancellationToken token)
   {
      var parts = melody.Parts.ToBuilder();
      var notes = melody.Notes.ToBuilder();
      var bars = ImmutableArray.CreateBuilder<BarHarmony>(melody.Parts.Length);
      foreach (var part in melody.Parts)
      {
         token.ThrowIfCancellationRequested();
         var theme = notesByPart[part.Id].ToArray();
         bool final = part == melody.Parts[^1];
         VoicedChord? best = null;
         foreach (int degree in palette.Degrees)
         {
            if (final && degree != palette.FinalDegree) continue;
            var candidate = VoiceChord(theme, harmony, degree, chords[degree], final ? "final_degree" : "chord_tone_duration");
            if (candidate is not null && (best is null || candidate.Evidence.ChordToneTicks > best.Evidence.ChordToneTicks))
               best = candidate;
         }
         if (best is null) throw new ArgumentException($"No admissible triad for {palette.Id} in {part.Id} within the requested register below the melody.");
         bars.Add(best.Evidence);
         string partId = part.Id + ".harmony";
         parts.Add(new(partId, "harmony", part.StartTick, part.EndTick));
         for (int i = 0; i < best.Pitches.Length; i++)
            notes.Add(new($"{partId}.n{i + 1}", partId, 0, part.EndTick - part.StartTick, best.Pitches[i], harmony.Velocity));
      }
      var document = melody with
      {
         DocumentId = $"{melody.DocumentId}.{palette.Id}", Source = $"{melody.Source} {harmony.Request} [{palette.Id}]",
         Voices = melody.Voices.Add(new("harmony", "harmony", 2)), Parts = parts.ToImmutable(), Notes = notes.ToImmutable()
      };
      document.Validate();
      return new(palette.Id, document, bars.MoveToImmutable());
   }
}
