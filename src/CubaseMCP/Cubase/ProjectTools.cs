// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Definisce e valida i contratti MCP di progetto, trasporto, MixConsole e plugin VST.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Cubase;

/// <summary>Descrive un comando e i parametri richiesti dal bridge di progetto.</summary>
internal sealed record ProjectTool(string Name, string Description, bool Writes, params string[] Fields)
{
   internal static readonly ProjectTool[] All =
   [
      new("transport_state", "Read host transport, cursor, locators and current mapping context.", false),
      new("transport_play", "Start playback in the observed context.", true),
      new("transport_stop", "Stop transport in the observed context.", true),
      new("transport_record", "Start recording only after explicit user confirmation.", true, "confirmed"),
      new("transport_set_cycle", "Set cycle mode and read it back.", true, "enabled"),
      new("transport_set_metronome", "Set the metronome and read it back.", true, "enabled"),
      new("transport_set_tempo", "Set tempo in BPM and read it back.", true, "bpm"),
      new("project_locate", "Set cursor or cycle locator while stopped, in the observed primary time format.", true, "target", "time", "format"),
      new("tracks_list", "Read accessible channels in the current bank and the selected channel.", false),
      new("tracks_bank", "Move the eight-channel bank and read back its members.", true, "direction"),
      new("track_select", "Select an accessible channel using its current Cubase ID.", true, "channelId"),
      new("track_create", "Request one MIDI or mono audio track. If Cubase opens its Add Track dialog, finish it and pass the receipt to track_create_verify.", true, "kind"),
      new("track_create_verify", "Read back a track creation after completing Cubase's own dialog.", false, "context", "receipt"),
      new("mixconsole_channels", "List visible channels in the MixConsole bank, including accessible input and output buses.", false),
      new("mixconsole_bank", "Move the MixConsole bank and read back its members.", true, "direction"),
      new("mixconsole_select", "Select a visible MixConsole channel by ID and read back the selection.", true, "channelId"),
      new("mixconsole_read", "Read controls on the selected channel in one section. Use mixconsole_channels and mixconsole_select to identify the channel. Return normalized values, the host display and binding identities.", false, "context", "channelId", "section"),
      new("mixconsole_set", "Set one observed control on the selected channel and verify host feedback. Copy parameter and binding from mixconsole_read. Use 0 or 1 for switches.", true, "channelId", "parameter", "binding", "value"),
      new("mixconsole_meters", "Read the selected channel's latest host meter samples, including sample times and display units where exposed.", false, "context", "channelId"),
      new("vst_slots", "Discover insert effects, strip modules and the instrument slot on the selected channel. Start at offset zero and follow nextOffset.", false, "context", "channelId", "offset"),
      new("vst_parameters", "Read a page of parameters for a discovered plugin instance. Start at offset zero and follow nextOffset.", false, "context", "channelId", "slot", "instance", "offset"),
      new("vst_parameter_read", "Read one parameter by index and return its binding, normalized and display values.", false, "context", "channelId", "slot", "instance", "index"),
      new("vst_parameter_set", "Set one observed plugin parameter in the normalized range 0 to 1 and read it back from Cubase. Copy the binding from a parameter read.", true, "channelId", "slot", "instance", "index", "binding", "value"),
      new("midi_record_targets", "Read record-enabled states, MIDI track identities and available routing for recording a composition.", false),
      new("midi_track_route", "Set and read back one dedicated composer route on the selected MIDI track while stopped. Configure input before output. channel is the score channel, 1 through 16.", true, "channelId", "field", "channel"),
      new("automation_state", "Read automation Read and Write for the selected channel.", false, "context", "channelId"),
      new("automation_vst_bindings", "Discover continuous automation controls in the first eight host-mapped controls of an insert or instrument. Supply the slot and instance returned by vst_slots.", false, "context", "channelId", "slot", "instance"),
      new("automation_read_curve", "Sample a continuous mixer binding and cursor positions during independent playback with Read on and Write off.", false, "context", "channelId", "parameter", "binding", "durationMs"),
      new("automation_set", "Set channel Read or Write while stopped and read both flags back. Confirm changes explicitly.", true, "channelId", "automationMode", "enabled", "confirmed"),
      new("automation_write_curve", "During 4/4 fixed-tempo playback in native Touch mode, write within the authorized musical range [left,right) on an observed continuous binding. Confirm replacement in that interval. Replay with Write off to check persistence.", true, "channelId", "parameter", "binding", "shape", "from", "to", "durationMs", "left", "right", "format", "confirmed"),
      new("arrangement_state", "Read current section locators, selection and command availability in Cubase.", false),
      new("arrangement_chain_observe", "During native Arranger playback, observe a discontinuous jump into a distinct expected 4/4 section within two seconds. Returns both cursor observations.", false, "context", "left", "right", "format"),
      new("arrangement_section_add", "Insert a native cycle marker at the observed left and right locators. Recall its number to verify storage.", true, "left", "right", "format", "confirmed"),
      new("arrangement_section_recall", "Recall cycle marker 1 through 9 and return the changed locators. Use a distinct initial range to observe the recall.", true, "marker"),
      new("arrangement_event_trigger", "Trigger a native Arranger event (1-20) and check the playback jump into its observed bar range. Requires a prepared Arranger track. Playback may start or continue. Stop using transport_stop.", true, "event", "left", "right", "format"),
      new("editing_selection", "Set locators to the current event selection and return its extent. Requires the Project window and an object selection.", true, "channelId"),
      new("editing_apply", "Duplicate, move or split the current event selection in the Project window. Confirm the selected events and their observed bounds. Returns post-command extent when verifiable.", true, "channelId", "edit", "left", "right", "cursor", "format", "confirmed"),
      new("recording_state", "Read recordable tracks, selected channel arm, monitor, meter and clip feedback, transport and locators.", false),
      new("recording_set", "Prepare a recordable channel by observed ID. Change one arm or monitor flag while stopped without changing track selection.", true, "channelId", "recordMode", "enabled"),
      new("recording_punch_locate", "Locate the native punch in or out position while stopped. Returns the changed host cursor. Start at a different position to verify it.", true, "punch"),
      new("recording_start", "Start a confirmed take on exactly the specified armed track IDs. Verify cursor, loop state and locators before Record. Finish with transport_stop.", true, "targets", "cursor", "left", "right", "format", "cycle", "confirmed")
   ];

   /// <summary>Avvia una presa solo dopo il controllo atomico del trasporto e delle tracce armate nel bridge.</summary>
   internal static readonly ProjectTool BeginTake = new("composer_begin", "", true, "targets", "channels", "confirmed", "time", "format", "bpm");

   private IEnumerable<string> Required => Writes ? Fields.Prepend("context") : Fields;

   /// <summary>Genera lo schema chiuso pubblicato in tools/list.</summary>
   internal JsonObject Schema()
   {
      var properties = new JsonObject();
      var required = new JsonArray();
      foreach (var field in Required)
      {
         required.Add((JsonNode?)field);
         properties[field] = field switch
         {
            "confirmed" => new JsonObject { ["type"] = "boolean", ["const"] = true },
            "enabled" or "cycle" => new JsonObject { ["type"] = "boolean" },
            "automationMode" => EnumSchema("read", "write"),
            "recordMode" => EnumSchema("arm", "monitor"),
            "shape" => EnumSchema("linear", "exponential", "sine"),
            "edit" => EnumSchema("duplicate", "move", "split"),
            "punch" => EnumSchema("in", "out"),
            "event" => new JsonObject { ["type"] = "integer", ["minimum"] = 1, ["maximum"] = 20 },
            "durationMs" => new JsonObject { ["type"] = "integer", ["minimum"] = 100, ["maximum"] = 1400 },
            "marker" => new JsonObject { ["type"] = "integer", ["minimum"] = 1, ["maximum"] = 9 },
            "targets" => new JsonObject { ["type"] = "array", ["minItems"] = 1, ["maxItems"] = 16, ["uniqueItems"] = true,
               ["items"] = new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 64 } },
            "bpm" => new JsonObject { ["type"] = "number", ["minimum"] = 20, ["maximum"] = 360 },
            "value" or "from" or "to" => new JsonObject { ["type"] = "number", ["minimum"] = 0, ["maximum"] = 1 },
            "binding" => new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 512 },
            "section" => EnumSchema(Sections),
            "field" => EnumSchema("input", "output", "channel"),
            "channel" => new JsonObject { ["type"] = "integer", ["minimum"] = 1, ["maximum"] = 16 },
            "offset" or "index" => new JsonObject { ["type"] = "integer", ["minimum"] = 0, ["maximum"] = int.MaxValue },
            "kind" => EnumSchema("midi", "audio_mono"),
            "target" => EnumSchema("cursor", "left", "right"),
            "direction" => EnumSchema("previous", "next", "first"),
            "context" => new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 128,
               ["description"] = "Mapping context returned by transport_state or tracks_list." },
            _ => new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 128 }
         };
      }
      return new() { ["type"] = "object", ["properties"] = properties, ["required"] = required, ["additionalProperties"] = false };
   }

   private static JsonObject EnumSchema(params string[] values)
   {
      var choices = new JsonArray();
      foreach (var value in values) choices.Add((JsonNode?)value);
      return new() { ["type"] = "string", ["enum"] = choices };
   }

   private static readonly string[] Sections = ["channel", "eq", "sends", "gate", "compressor", "tools", "saturator", "limiter"];

   /// <summary>Valida tutti gli argomenti prima di aprire una porta o inviare un comando.</summary>
   internal bool Accepts(JsonObject args)
   {
      if (args.Count != Fields.Length + (Writes ? 1 : 0)) return false;
      foreach (var field in Required)
      {
         if (field == "channels")
         {
            if (args[field] is not JsonArray { Count: >= 1 and <= 16 } channels ||
               channels.Any(n => n is not JsonValue v || !v.TryGetValue<int>(out int ch) || ch is < 1 or > 16)) return false;
            continue;
         }
         if (field == "targets")
         {
            if (args[field] is not JsonArray { Count: >= 1 and <= 16 } ids ||
               ids.Any(id => id is not JsonValue v || !v.TryGetValue<string>(out var s) || string.IsNullOrWhiteSpace(s) || s.Length > 64))
               return false;
            if (ids.Select(id => (string?)id).Distinct(StringComparer.Ordinal).Count() != ids.Count) return false;
            continue;
         }
         if (args[field] is not JsonValue value) return false;
         if (field is "confirmed" or "enabled" or "cycle")
         {
            if (!value.TryGetValue<bool>(out var flag) || (field == "confirmed" && !flag)) return false;
         }
         else if (field == "event")
         {
            if (!value.TryGetValue<int>(out int n) || n is < 1 or > 20) return false;
         }
         else if (field is "marker" or "durationMs")
         {
            if (!value.TryGetValue<int>(out var n) || (field == "marker" ? n is < 1 or > 9 : n is < 100 or > 1400)) return false;
         }
         else if (field == "channel")
         {
            if (!value.TryGetValue<int>(out var channel) || channel is < 1 or > 16) return false;
         }
         else if (field is "offset" or "index")
         {
            if (!value.TryGetValue<int>(out int index) || index < 0) return false;
         }
         else if (field == "bpm")
         {
            if (!value.TryGetValue<double>(out var bpm) || !double.IsFinite(bpm) || bpm is < 20 or > 360) return false;
         }
         else if (field is "value" or "from" or "to" or "expected")
         {
            if (!value.TryGetValue<double>(out var level) || !double.IsFinite(level) || level is < 0 or > 1) return false;
         }
         else
         {
            if (!value.TryGetValue<string>(out var s) || string.IsNullOrWhiteSpace(s) || s.Length > (field == "binding" ? 512 : 128)) return false;
            if (field == "section" && !Sections.Contains(s, StringComparer.Ordinal)) return false;
            if (field == "automationMode" && s is not ("read" or "write")) return false;
            if (field == "recordMode" && s is not ("arm" or "monitor")) return false;
            if (field == "edit" && s is not ("duplicate" or "move" or "split")) return false;
            if (field == "punch" && s is not ("in" or "out")) return false;
            if (field == "shape" && s is not ("linear" or "exponential" or "sine")) return false;
            if (field == "field" && s is not ("input" or "output" or "channel")) return false;
            if (field == "kind" && s is not ("midi" or "audio_mono")) return false;
            if (field == "target" && s is not ("cursor" or "left" or "right")) return false;
            if (field == "direction" && s is not ("first" or "previous" or "next")) return false;
            if (field is "time" or "left" or "right" or "cursor" && (!s.Any(char.IsAsciiDigit) || !s.All(c => char.IsAsciiDigit(c) || ".:+-, ".Contains(c)))) return false;
         }
      }
      return true;
   }
}
