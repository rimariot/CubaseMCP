// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-04
// Last-Modified: 2026-12-04
// Risolve in sola lettura le destinazioni MIDI del documento nel contesto osservato di Artist.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Music;

namespace CubaseMCP.Studio;

/// <summary>Prepara l'elenco delle tracce solo dopo aver verificato una destinazione univoca per ogni voce.</summary>
internal static class ProductionRouting
{
   /// <summary>Proietta l'intera fase di presa sul clock del sequencer, conservando i silenzi fino alla fine delle parti.</summary>
   internal static Composition CompileFullTake(MusicalDocument document, ProductionBlueprint plan)
   {
      plan.Preflight(document);
      if (document.MeterMap is not [{ Numerator: 4, Denominator: 4 }] || document.TempoMap is not [var tempo] ||
         tempo.Bpm is < 20 or > 360) throw new ArgumentException("fixed_4_4_and_tempo_required");
      var recordings = plan.Stages.Where(s => s.Capability == ComposerSession.Record).ToArray();
      var checks = plan.Stages.Where(s => s.Capability == ComposerSession.Passive).ToArray();
      var parts = document.Parts.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);
      if (recordings is not [var record] || checks is not [var verify] ||
         !parts.SetEquals(record.PartIds) || !parts.SetEquals(verify.PartIds)) throw new ArgumentException("full_take_scope_required");
      var notes = document.ToScoreNotes().Values.OrderBy(n => n.Tick).ThenBy(n => n.Channel).ThenBy(n => n.Pitch).ToArray();
      var voices = document.Parts.Select(p => p.VoiceId).ToHashSet(StringComparer.Ordinal);
      int[] channels = [.. document.Voices.Where(v => voices.Contains(v.Id)).Select(v => v.Channel).Order()];
      if (channels.Distinct().Count() != channels.Length || notes.Length == 0) throw new ArgumentException("distinct_voice_channels_and_notes_required");
      int end = document.Parts.Max(p => p.EndTick);
      return new(1 + (end - 1) / Composition.Bar, channels, notes);
   }

   /// <summary>Rilegge il banco dei target dopo inventario e trasporto. Le sole operazioni richieste sono letture MCP.</summary>
   internal static async Task<JsonObject> Inspect(MusicalDocument document, ProductionBlueprint plan, string expectedContext,
      Func<string, JsonObject, Task<JsonObject>> read)
   {
      plan.Preflight(document);
      if (string.IsNullOrWhiteSpace(expectedContext)) throw new ArgumentException("expected_mapping_context_required");
      var project = await read(ProjectDiscovery.Discover, new());
      var first = await read("midi_record_targets", new());
      var inventory = await read(TrackInventory.Name, new() { ["view"] = "tracks", ["context"] = expectedContext });
      var devices = await read("midi_list_devices", new());
      var transport = await read("transport_state", new());
      var last = await read("midi_record_targets", new());

      bool SameContext(JsonObject reply) => (string?)reply["context"] == expectedContext;
      string? uncertainty = null;
      if ((string?)project["status"] != "verified" || !SameContext(project) || !SameContext(first) || !SameContext(last) ||
         !SameContext(inventory) || !SameContext(transport)) uncertainty = "context_unverified";
      else if ((string?)first["status"] != "verified" || (string?)last["status"] != "verified" ||
         last["observed"]?["tracks"] is not JsonArray) uncertainty = "targets_unavailable";
      else if (!JsonNode.DeepEquals(first["observed"], last["observed"])) uncertainty = "targets_changed";
      else if ((bool?)last["observed"]?["complete"] != true) uncertainty = "target_bank_incomplete";

      var tracks = uncertainty is "context_unverified" or "targets_unavailable" or "targets_changed"
         ? new JsonArray() : last["observed"]?["tracks"] as JsonArray ?? [];
      var ids = new HashSet<string>(StringComparer.Ordinal);
      if (uncertainty is null && tracks.Any(t => t is not JsonObject || (string?)t["channelId"] is not { Length: > 0 } id ||
         !ids.Add(id) || (bool?)t["midi"] is not bool midi || (midi && string.IsNullOrWhiteSpace((string?)t["routing"]?["input"]))))
         uncertainty = "target_identity_or_input_unverified";

      var voices = new JsonArray();
      var targets = new JsonArray();
      var blockers = new JsonArray();
      var recording = plan.Stages.Where(stage => stage.Capability == ComposerSession.Record).ToArray();
      if (recording.Length != 1) blockers.Add((JsonNode?)"single_record_stage_required");
      var parts = recording.Length == 1 ? recording[0].PartIds.ToHashSet(StringComparer.Ordinal) : [];
      var activeVoices = document.Parts.Where(p => parts.Contains(p.Id)).Select(p => p.VoiceId).ToHashSet(StringComparer.Ordinal);
      var ordered = document.Voices.Where(v => activeVoices.Contains(v.Id)).OrderBy(v => v.Channel).ToArray();
      foreach (var voice in ordered)
      {
         string input = $"CubaseMCP Notes {voice.Channel}";
         string port = PortStatus(devices, "outputs", input);
         var candidates = tracks.Where(t => t is JsonObject && (bool?)t["midi"] == true &&
            (string?)t["routing"]?["input"] == input).ToArray();
         string? reason = uncertainty;
         if (reason is null)
         {
            if (ordered.Count(v => v.Channel == voice.Channel) != 1) reason = "shared_score_channel";
            else if (candidates.Length != 1) reason = candidates.Length == 0 ? "target_missing" : "target_ambiguous";
            else if (!ComposerSession.HasComposerRoute(candidates[0], voice.Channel)) reason = "output_or_channel_mismatch";
            else if (port != "verified") reason = "send_port_" + port;
         }
         var row = new JsonObject { ["voiceId"] = voice.Id, ["role"] = voice.Role, ["scoreChannel"] = voice.Channel,
            ["expectedInput"] = input, ["sendPortStatus"] = port, ["status"] = reason is null ? "verified" : "unresolved", ["reason"] = reason,
            ["candidates"] = new JsonArray(candidates.Select(t => t!.DeepClone()).ToArray()) };
         voices.Add((JsonNode)row);
         if (reason is null) targets.Add(candidates[0]!["channelId"]!.DeepClone());
      }

      if (ordered.Length == 0 || targets.Count != ordered.Length) blockers.Add((JsonNode?)"unresolved_destinations");
      else if (!ComposerSession.OtherTracksIsolated(tracks, [.. targets.Select(t => (string)t!)], true))
         blockers.Add((JsonNode?)"other_tracks_not_isolated");
      if (PortStatus(devices, "inputs", NotePorts.Playback) != "verified") blockers.Add((JsonNode?)"return_port_unverified");
      var state = transport["observed"];
      if ((string?)transport["status"] != "verified" || (bool?)state?["stopped"] != true ||
         (bool?)state?["recording"] != false || (bool?)state?["cycle"] != false) blockers.Add((JsonNode?)"transport_unverified");
      if (document.TempoMap is not [var tempo] || !JsonNode.DeepEquals(state?["bpm"], JsonValue.Create(tempo.Bpm)))
         blockers.Add((JsonNode?)"tempo_mismatch_or_unavailable");
      return new() { ["status"] = blockers.Count == 0 ? "prepared" : "blocked", ["scope"] = "read_only_midi_routing",
         ["checkedAtUtc"] = DateTimeOffset.UtcNow.ToString("O"), ["expectedContext"] = expectedContext,
         ["scoreTempoMap"] = JsonSerializer.SerializeToNode(document.TempoMap, MusicJsonContext.Default.ImmutableArrayTempoChange),
         ["musicalDocument"] = JsonSerializer.SerializeToNode(plan.MusicalDocument, BlueprintJsonContext.Default.BlueprintDocument),
         ["voices"] = voices, ["blockers"] = blockers, ["targets"] = blockers.Count == 0 ? targets : null,
         ["project"] = project.DeepClone(), ["inventory"] = inventory.DeepClone(), ["devices"] = devices.DeepClone(), ["transport"] = transport.DeepClone(),
         ["firstTargets"] = first.DeepClone(), ["lastTargets"] = last.DeepClone() };
   }

   private static string PortStatus(JsonObject devices, string direction, string name)
   {
      if (devices["errors"] is not JsonArray { Count: 0 } || devices[direction] is not JsonArray ports) return "unavailable";
      return ports.Count(p => (string?)p?["name"] == name) switch { 0 => "missing", 1 => "verified", _ => "ambiguous" };
   }
}
