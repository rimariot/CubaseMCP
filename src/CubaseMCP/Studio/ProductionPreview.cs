// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Riunisce la verifica del Blueprint e le anteprime delle parti in un rapporto Assistant offline.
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
   internal static JsonObject Create(MusicalDocument document, ProductionBlueprint blueprint)
   {
      var preflight = blueprint.Preflight(document);
      var midi = DocumentReview.Preview(document, CancellationToken.None);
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

      return new()
      {
         ["mode"] = "assistant_offline", ["source"] = document.Source, ["ticksPerQuarter"] = midi.TicksPerQuarter,
         ["tempoMap"] = JsonSerializer.SerializeToNode(document.TempoMap, json.ImmutableArrayTempoChange),
         ["meterMap"] = JsonSerializer.SerializeToNode(document.MeterMap, json.ImmutableArrayMeterChange),
         ["keyMap"] = JsonSerializer.SerializeToNode(document.KeyMap, json.ImmutableArrayKeyChange),
         ["preflight"] = preflight, ["previews"] = previews,
         ["hostEvidence"] = new JsonObject { ["trackRouting"] = "not_observed", ["midiPlayback"] = "not_observed", ["audio"] = "not_measured" }
      };
   }
}
