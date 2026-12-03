// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-12-03
// Rappresenta e valida le revisioni di un documento musicale e le loro coordinate MIDI.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using CubaseMCP.Midi;

namespace CubaseMCP.Music;

/// <summary>Tempo in BPM dal tick assoluto indicato fino al cambio successivo.</summary>
[method: JsonConstructor]
internal readonly record struct TempoChange(int Tick, decimal Bpm);

/// <summary>Indicazione di metrica a partire dal tick assoluto indicato.</summary>
[method: JsonConstructor]
internal readonly record struct MeterChange(int Tick, int Numerator, int Denominator);

/// <summary>Tonica e modo dichiarati dall'autore, con lo spelling originale.</summary>
[method: JsonConstructor]
internal readonly record struct KeyChange(int Tick, string Tonic, string Mode);

/// <summary>Voce logica identificata nel documento, con ruolo e canale della realizzazione MIDI.</summary>
[method: JsonConstructor]
internal readonly record struct MusicalVoice(string Id, string Role, int Channel);

/// <summary>Parte di una voce delimitata da tick assoluti, con estremo finale escluso.</summary>
[method: JsonConstructor]
internal readonly record struct MusicalPart(string Id, string VoiceId, int StartTick, int EndTick);

/// <summary>Evento identificabile fra revisioni, con attacco relativo alla parte.</summary>
[method: JsonConstructor]
internal readonly record struct MusicalNote(string Id, string PartId, int OffsetTick, int DurationTicks, int Pitch, int Velocity);

/// <summary>Revisione del documento musicale in tick, indipendente dalla sessione di Artist.</summary>
internal sealed record MusicalDocument(int SchemaVersion, string DocumentId, int Revision, string Source,
   int TicksPerQuarter, ImmutableArray<TempoChange> TempoMap, ImmutableArray<MeterChange> MeterMap,
   ImmutableArray<KeyChange> KeyMap, ImmutableArray<MusicalVoice> Voices, ImmutableArray<MusicalPart> Parts,
   ImmutableArray<MusicalNote> Notes)
{
   /// <summary>Legge e verifica l'intero documento prima di renderlo disponibile.</summary>
   internal static MusicalDocument Read(Stream input)
   {
      var document = JsonSerializer.Deserialize(input, MusicJsonContext.Default.MusicalDocument)
         ?? throw new JsonException("Missing musical document.");
      document.Validate();
      return document;
   }

   /// <summary>Controlla la revisione e la scrive in JSON UTF-8.</summary>
   internal void Write(Stream output)
   {
      Validate();
      JsonSerializer.Serialize(output, this, MusicJsonContext.Default.MusicalDocument);
   }

   /// <summary>Integra i tick della finestra sui tratti a tempo costante del documento convalidato.</summary>
   internal double DurationMilliseconds(int start, int end)
   {
      double elapsed = 0;
      for (int i = 0; i < TempoMap.Length && TempoMap[i].Tick < end; i++)
      {
         int next = i + 1 == TempoMap.Length ? end : Math.Min(end, TempoMap[i + 1].Tick);
         int ticks = next - Math.Max(start, TempoMap[i].Tick);
         if (ticks > 0) elapsed += ticks * 60_000.0 / TicksPerQuarter / (double)TempoMap[i].Bpm;
      }
      return elapsed;
   }

   /// <summary>Risolve parte e voce di ogni evento, conservando l'identità nella proiezione MIDI assoluta.</summary>
   internal Dictionary<string, ScoreNote> ToScoreNotes()
   {
      Validate();
      var parts = Parts.ToDictionary(part => part.Id);
      var voices = Voices.ToDictionary(voice => voice.Id);
      return Notes.ToDictionary(note => note.Id, note =>
      {
         var part = parts[note.PartId];
         return new ScoreNote(part.StartTick + note.OffsetTick, note.DurationTicks,
            voices[part.VoiceId].Channel, note.Pitch, note.Velocity);
      });
   }

   /// <summary>Verifica la versione, le mappe, l'identità dei riferimenti e i limiti degli eventi.</summary>
   internal void Validate()
   {
      Require(SchemaVersion == 1, "schemaVersion");
      Require(Text(DocumentId) && Revision > 0 && Text(Source), "documentId/revision/source");
      Require(TicksPerQuarter == Composition.Quarter, "ticksPerQuarter");
      Require(!TempoMap.IsDefaultOrEmpty && TempoMap[0].Tick == 0, "tempoMap");
      Require(!MeterMap.IsDefaultOrEmpty && MeterMap[0].Tick == 0, "meterMap");
      Require(!KeyMap.IsDefault, "keyMap");
      ValidateMap(TempoMap, change => change.Tick, change => change.Bpm > 0, "tempoMap");
      ValidateMap(MeterMap, change => change.Tick, change => change.Numerator > 0 &&
         int.IsPow2(change.Denominator), "meterMap");
      ValidateMap(KeyMap, change => change.Tick, change => Text(change.Tonic) && Text(change.Mode), "keyMap");
      Require(!Voices.IsDefault && !Parts.IsDefault && !Notes.IsDefault, "voices/parts/notes");
      var voiceIds = new HashSet<string>(StringComparer.Ordinal);
      foreach (var voice in Voices)
      {
         Require(Text(voice.Id) && voiceIds.Add(voice.Id), "voice.id");
         Require(Text(voice.Role) && voice.Channel is >= 1 and <= 16, "voice.role/channel");
      }
      var parts = new Dictionary<string, MusicalPart>(StringComparer.Ordinal);
      foreach (var part in Parts)
      {
         Require(Text(part.Id) && parts.TryAdd(part.Id, part), "part.id");
         Require(voiceIds.Contains(part.VoiceId), "part.voiceId");
         Require(part.StartTick >= 0 && part.EndTick > part.StartTick, "part.startTick/endTick");
      }
      var eventIds = new HashSet<string>(StringComparer.Ordinal);
      foreach (var note in Notes)
      {
         Require(Text(note.Id) && eventIds.Add(note.Id), "note.id");
         Require(Text(note.PartId), "note.partId");
         Require(parts.TryGetValue(note.PartId, out var part), "note.partId");
         Require(note.OffsetTick >= 0 && note.DurationTicks > 0 &&
            (long)part.StartTick + note.OffsetTick + note.DurationTicks <= part.EndTick, "note.offsetTick/durationTicks");
         Require(note.Pitch is >= 0 and <= 127 && note.Velocity is >= 1 and <= 127, "note.pitch/velocity");
      }
   }

   private static void ValidateMap<T>(ImmutableArray<T> entries, Func<T, int> tick, Func<T, bool> valid, string field)
   {
      int previous = -1;
      foreach (var entry in entries)
      {
         int start = tick(entry);
         Require(start > previous && valid(entry), field);
         previous = start;
      }
   }

   private static bool Text(string? value) => !string.IsNullOrWhiteSpace(value) && value.Trim() == value;

   private static void Require(bool condition, string field)
   {
      if (!condition) throw new JsonException("Invalid musical document field: " + field);
   }
}

/// <summary>Documento v1 e finestra semiaperta in tick assoluti per l'analisi armonica.</summary>
internal sealed record HarmonyArguments(MusicalDocument Document, int StartTick, int EndTick);

/// <summary>Documento v1 e vincoli per il confronto delle disposizioni.</summary>
internal sealed record VoicingArguments(MusicalDocument Document, VoiceLeadingQuery Query);

/// <summary>Brief in linea per comporre una frase con registro e accenti.</summary>
internal sealed record BriefArguments(CompositionBrief Brief);

/// <summary>Motivo e regola ritmica da sviluppare in proposta e risposta.</summary>
internal sealed record MotifArguments(MusicalDocument Motif, RhythmVariationQuery Variation);

/// <summary>Motivo da orchestrare e revisioni opzionali da applicare in ordine di velocity, transizione e densità.</summary>
internal sealed record ArrangementArguments(MusicalDocument Motif, RhythmVariationQuery Variation,
   VelocityEdit? VelocityEdit = null, bool Transition = false, DensityEdit? DensityEdit = null);

/// <summary>Revisioni ordinate del medesimo documento per il confronto.</summary>
internal sealed record RevisionArguments(MusicalDocument Before, MusicalDocument After);

/// <summary>Documento da proiettare in note MIDI assolute.</summary>
internal sealed record PreviewArguments(MusicalDocument Document);

/// <summary>Brief melodico e armonico inviati dal client per comporre due proposte.</summary>
internal sealed record HarmonizeArguments(CompositionBrief Melody, HarmonizationBrief Harmony);

/// <summary>Entrambe le proposte correnti e la revisione richiesta su una battuta.</summary>
internal sealed record ReviseHarmonyArguments(HarmonizationResult Proposals, HarmonyEdit Edit);

/// <summary>Rapporto in linea contenente le due revisioni da confrontare.</summary>
internal sealed record CompareHarmonizationsArguments(HarmonizationResult Proposals);

/// <summary>Metadati JSON generati in compilazione per leggere e scrivere lo schema su Native AOT.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
   GenerationMode = JsonSourceGenerationMode.Metadata, RespectRequiredConstructorParameters = true,
   RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
   AllowDuplicateProperties = false)]
[JsonSerializable(typeof(MusicalDocument))]
[JsonSerializable(typeof(HarmonyReport))]
[JsonSerializable(typeof(VoiceLeadingQuery))]
[JsonSerializable(typeof(VoiceLeadingReport))]
[JsonSerializable(typeof(HarmonyArguments))]
[JsonSerializable(typeof(VoicingArguments))]
[JsonSerializable(typeof(RhythmVariationQuery))]
[JsonSerializable(typeof(RhythmVariationResult))]
[JsonSerializable(typeof(AssembledPhrase))]
[JsonSerializable(typeof(CompositionBrief))]
[JsonSerializable(typeof(BriefComposition))]
[JsonSerializable(typeof(HarmonizationBrief))]
[JsonSerializable(typeof(HarmonizationResult))]
[JsonSerializable(typeof(HarmonyEdit))]
[JsonSerializable(typeof(HarmonyRubricReport))]
[JsonSerializable(typeof(HarmonizeArguments))]
[JsonSerializable(typeof(ReviseHarmonyArguments))]
[JsonSerializable(typeof(CompareHarmonizationsArguments))]
[JsonSerializable(typeof(BriefArguments))]
[JsonSerializable(typeof(MotifArguments))]
[JsonSerializable(typeof(ArrangementArguments))]
[JsonSerializable(typeof(RevisionArguments))]
[JsonSerializable(typeof(PreviewArguments))]
[JsonSerializable(typeof(DocumentPreview))]
[JsonSerializable(typeof(ThemeArrangement))]
[JsonSerializable(typeof(VelocityEdit))]
[JsonSerializable(typeof(DensityEdit))]
internal partial class MusicJsonContext : JsonSerializerContext;
