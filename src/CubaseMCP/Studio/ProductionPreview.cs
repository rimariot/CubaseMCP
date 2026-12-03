// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Prepara l’anteprima offline del Blueprint e verifica la conservazione dell’intro in modalità Co-Composer.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Protocol;

namespace CubaseMCP.Studio;

/// <summary>Prepara le anteprime simboliche accessibili nel piano a partire dalla partitura identificata.</summary>
internal static class ProductionPreview
{
   /// <summary>Calcola eventi e durata di ogni finestra di anteprima convalidata senza aprire MIDI o DAW.</summary>
   internal static JsonObject Create(MusicalDocument document, ProductionBlueprint blueprint, MusicalDocument? original = null)
   {
      var midi = DocumentReview.Preview(document, CancellationToken.None);
      var protectedIntro = original is null ? null : VerifyIntro(original, document, midi);
      var preflight = blueprint.Preflight(document);
      var json = MusicJsonContext.Default;
      var previews = new JsonArray();
      foreach (var stage in preflight["stages"]!.AsArray())
      {
         if ((string?)stage!["capability"] != CompositionTools.Preview || (string?)stage["preflightStatus"] != "validated") continue;
         var parts = stage["partIds"]!.AsArray().Select(id => (string)id!).ToHashSet(StringComparer.Ordinal);
         int start = (int)stage["startTick"]!, end = (int)stage["endTickExclusive"]!;
         var events = midi.Events.Where(note => parts.Contains(note.PartId)).ToArray();
         previews.Add((JsonNode)new JsonObject
         {
            ["stageId"] = (string)stage["id"]!, ["startTick"] = start, ["endTickExclusive"] = end,
            ["plannedDurationMs"] = document.DurationMilliseconds(start, end),
            ["events"] = JsonSerializer.SerializeToNode(events, json.MidiPreviewNoteArray)
         });
      }

      var report = new JsonObject
      {
         ["mode"] = original is null ? "assistant_offline" : "co_composer_offline",
         ["source"] = document.Source, ["ticksPerQuarter"] = midi.TicksPerQuarter,
         ["tempoMap"] = JsonSerializer.SerializeToNode(document.TempoMap, json.ImmutableArrayTempoChange),
         ["meterMap"] = JsonSerializer.SerializeToNode(document.MeterMap, json.ImmutableArrayMeterChange),
         ["keyMap"] = JsonSerializer.SerializeToNode(document.KeyMap, json.ImmutableArrayKeyChange),
         ["preflight"] = preflight, ["previews"] = previews,
         ["hostEvidence"] = new JsonObject { ["trackRouting"] = "not_observed", ["midiPlayback"] = "not_observed", ["audio"] = "not_measured" }
      };
      if (protectedIntro is not null) report["protectedIntro"] = protectedIntro;
      return report;
   }

   /// <summary>Confronta l'intera partitura di partenza con la stessa finestra della revisione proposta.</summary>
   private static JsonObject VerifyIntro(MusicalDocument original, MusicalDocument proposal, DocumentPreview midi)
   {
      var before = DocumentReview.Preview(original, CancellationToken.None);
      if (original.DocumentId != proposal.DocumentId || proposal.Revision <= original.Revision || original.Parts.IsEmpty)
         throw new ArgumentException("expected_extension_of_original_revision");

      int end = original.Parts.Max(part => part.EndTick);
      var voices = proposal.Voices.ToDictionary(voice => voice.Id);
      var protectedVoices = original.Parts.Select(part => part.VoiceId).ToHashSet(StringComparer.Ordinal);
      var parts = proposal.Parts.Where(part => part.StartTick < end).OrderBy(part => part.Id, StringComparer.Ordinal);
      if (!original.Parts.OrderBy(part => part.Id, StringComparer.Ordinal).SequenceEqual(parts) ||
         !original.Voices.Where(voice => protectedVoices.Contains(voice.Id)).All(voice => voices.TryGetValue(voice.Id, out var current) && current == voice) ||
         !original.TempoMap.TakeWhile(t => t.Tick < end).SequenceEqual(proposal.TempoMap.TakeWhile(t => t.Tick < end)) ||
         !original.MeterMap.TakeWhile(m => m.Tick < end).SequenceEqual(proposal.MeterMap.TakeWhile(m => m.Tick < end)) ||
         !original.KeyMap.TakeWhile(k => k.Tick < end).SequenceEqual(proposal.KeyMap.TakeWhile(k => k.Tick < end)) ||
         !before.Events.SequenceEqual(midi.Events.TakeWhile(note => note.Tick < end)))
         throw new ArgumentException("protected_intro_changed");
      if (midi.Events.Length == before.Events.Length) throw new ArgumentException("missing_continuation_events");

      return new() { ["documentId"] = original.DocumentId, ["revision"] = original.Revision,
         ["startTick"] = 0, ["endTickExclusive"] = end, ["matchingEvents"] = before.Events.Length };
   }
}
