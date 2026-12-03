// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Sostituisce la triade di una battuta in una proposta già armonizzata, conservando gli ID degli eventi.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

namespace CubaseMCP.Music;

/// <summary>Seleziona un documento, la sua revisione corrente, una battuta numerata da uno e il nuovo grado.</summary>
internal sealed record HarmonyEdit(string DocumentId, int BaseRevision, int Bar, int Degree);

internal static partial class BriefHarmonizer
{
   /// <summary>Rivede una sola triade del rapporto e aggiorna le evidenze armoniche della battuta interessata.</summary>
   internal static HarmonizationResult Revise(HarmonizationResult source, HarmonyEdit edit)
   {
      if (source.Alternatives.IsDefault || source.Alternatives.Length != 2 ||
         source.Alternatives.Any(p => p is null || p.Bars.IsDefaultOrEmpty || p.Bars.Any(b => b is null)) ||
         source.Alternatives.Where(p => p.Document.DocumentId == edit.DocumentId).ToArray() is not [var phrase])
         throw new ArgumentException("Expected a single matching document in the two harmonizations.");

      var doc = phrase.Document;
      doc.Validate();
      if (doc.Revision != edit.BaseRevision) throw new ArgumentException($"Expected revision {doc.Revision} for '{doc.DocumentId}'.");
      var melody = source.Melody.Document;
      melody.Validate();
      if (source.Harmony.SchemaVersion != 1 || doc.DocumentId != $"{melody.DocumentId}.{phrase.Id}" || source.Harmony.Alternatives.IsDefault ||
         source.Harmony.Alternatives.Where(p => p?.Id == phrase.Id).ToArray() is not [var palette])
         throw new ArgumentException("The selected document does not match the melody and palette.");
      if (edit.Bar < 1 || edit.Bar > melody.Parts.Length || phrase.Bars.Length != melody.Parts.Length)
         throw new ArgumentException("Expected a bar in the selected phrase.");
      if (edit.Degree is < 1 or > 7 || palette.Degrees.IsDefault || !palette.Degrees.Contains(edit.Degree) ||
         (edit.Bar == melody.Parts.Length && edit.Degree != palette.FinalDegree))
         throw new ArgumentException("The requested degree violates the palette or the required ending.");

      int barIndex = edit.Bar - 1;
      var part = melody.Parts[barIndex];
      var accompaniment = new MusicalPart(part.Id + ".harmony", "harmony", part.StartTick, part.EndTick);
      if (part.VoiceId != "lead" || phrase.Bars[barIndex].MelodyPartId != part.Id ||
         !doc.Parts.Contains(part) || !doc.Parts.Contains(accompaniment))
         throw new ArgumentException("Expected aligned melody and harmony parts in the selected bar.");
      var theme = melody.Notes.Where(n => n.PartId == part.Id).ToArray();
      var themeById = doc.Notes.Where(n => n.PartId == part.Id).ToDictionary(n => n.Id);
      var voices = doc.Notes.Where(n => n.PartId == accompaniment.Id).OrderBy(n => n.Pitch).ToArray();
      if (theme.Length == 0 || themeById.Count != theme.Length || theme.Any(n => !themeById.TryGetValue(n.Id, out var saved) || saved != n) ||
         voices.Length != 3 ||
         voices.Any(n => n.OffsetTick != 0 || n.DurationTicks != part.EndTick - part.StartTick))
         throw new ArgumentException("Expected the original melody and a sustained triad in the selected bar.");

      if (phrase.Bars[barIndex].Degree == edit.Degree) return source;
      if (doc.Revision == int.MaxValue) throw new ArgumentException("No further document revision is representable.");
      var chord = TertianChord.FromDegree(ReferenceScale(source.Melody.Brief), edit.Degree, 3);
      var replacement = VoiceChord(theme, source.Harmony, edit.Degree, chord, "requested_degree")
         ?? throw new ArgumentException($"The requested triad cannot fit below the melody in {part.Id}.");

      var bars = phrase.Bars.SetItem(barIndex, replacement.Evidence);
      int proposalIndex = source.Alternatives.IndexOf(phrase);
      if (bars.Select(b => b.Degree).SequenceEqual(source.Alternatives[1 - proposalIndex].Bars.Select(b => b.Degree)))
         throw new ArgumentException("The edit would make the two progressions identical.");

      var pitches = voices.Select((n, i) => (n.Id, Pitch: replacement.Pitches[i])).ToDictionary(n => n.Id, n => n.Pitch);
      var revised = doc with { Revision = doc.Revision + 1,
         Notes = [.. doc.Notes.Select(n => pitches.TryGetValue(n.Id, out int pitch) ? n with { Pitch = pitch } : n)] };
      revised.Validate();
      return source with { Alternatives = source.Alternatives.SetItem(proposalIndex, phrase with { Document = revised, Bars = bars }) };
   }
}
