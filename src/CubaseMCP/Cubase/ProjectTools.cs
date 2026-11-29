// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Definisce contratti e validazione degli strumenti di trasporto, navigazione e tracce.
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
      new("track_create_verify", "Read back a track creation after completing Cubase's own dialog.", false, "context", "receipt")
   ];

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
            "enabled" => new JsonObject { ["type"] = "boolean" },
            "bpm" => new JsonObject { ["type"] = "number", ["minimum"] = 20, ["maximum"] = 360 },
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

   /// <summary>Valida tutti gli argomenti prima di aprire una porta o inviare un comando.</summary>
   internal bool Accepts(JsonObject args)
   {
      if (args.Count != Fields.Length + (Writes ? 1 : 0)) return false;
      foreach (var field in Required)
      {
         if (args[field] is not JsonValue value) return false;
         if (field is "confirmed" or "enabled")
         {
            if (!value.TryGetValue<bool>(out var flag) || (field == "confirmed" && !flag)) return false;
         }
         else if (field == "bpm")
         {
            if (!value.TryGetValue<double>(out var bpm) || !double.IsFinite(bpm) || bpm is < 20 or > 360) return false;
         }
         else
         {
            if (!value.TryGetValue<string>(out var s) || string.IsNullOrWhiteSpace(s) || s.Length > 128) return false;
            if (field == "kind" && s is not ("midi" or "audio_mono")) return false;
            if (field == "target" && s is not ("cursor" or "left" or "right")) return false;
            if (field == "direction" && s is not ("first" or "previous" or "next")) return false;
            if (field == "time" && (!s.Any(char.IsAsciiDigit) || !s.All(c => char.IsAsciiDigit(c) || ".:+-, ".Contains(c)))) return false;
         }
      }
      return true;
   }
}
