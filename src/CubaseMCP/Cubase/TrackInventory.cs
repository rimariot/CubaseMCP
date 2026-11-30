// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Legge le pagine di una zona mixer fissa e verifica la continuità del banco e della selezione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Studio;
using System.Text.Json.Nodes;

namespace CubaseMCP.Cubase;

/// <summary>Raccoglie i canali osservabili senza navigare nella DAW o cambiarne la selezione.</summary>
internal sealed class TrackInventory(BridgeProbe bridge)
{
   internal const string Name = "project_track_inventory";
   private const int PageSize = 8, Capacity = 64;
   private static readonly ProjectTool Page = new("inventory_page", "", false, "context", "view", "offset", "revision");
   private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
   private static int? Integer(JsonNode? node) => node is JsonValue v && v.TryGetValue<int>(out var i) ? i : null;
   private static bool? Flag(JsonNode? node) => node is JsonValue v && v.TryGetValue<bool>(out var b) ? b : null;
   private static JsonObject Schema() => StudioSchema.Obj(new()
   {
      ["view"] = StudioSchema.Choice("tracks", "mixconsole"), ["context"] = StudioSchema.Str()
   }, "view");

   /// <summary>Descrive ambito, paginazione e comportamento con il bridge della versione stabile.</summary>
   internal static JsonObject Definition() => new()
   {
      ["name"] = Name, ["inputSchema"] = Schema(),
      ["description"] = "Read channels exposed by a MIDI Remote zone in pages of eight without moving the active bank. " +
         "Bridge 0.9.0 observes up to 64 channels and checks for overflow. Bridge 0.8.0 reports the current bank only. " +
         "IDs are runtime channel IDs. Screen visibility, timeline parts and persistent project identity are unavailable.",
      ["annotations"] = new JsonObject { ["readOnlyHint"] = true, ["destructiveHint"] = false, ["openWorldHint"] = false }
   };

   /// <summary>Conserva le sole pagine acquisite e segnala il limite o la discontinuità che interrompe la lettura.</summary>
   internal JsonObject Read(JsonObject args, CancellationToken token)
   {
      var result = new JsonObject { ["schemaVersion"] = 1, ["status"] = "unavailable", ["complete"] = false,
         ["context"] = null, ["currentBank"] = null, ["pages"] = null, ["observedCount"] = null };
      JsonObject End(string status, string? reason)
      {
         result["status"] = status;
         result["reason"] = reason;
         return result;
      }
      if (!StudioSchema.Accepts(Schema(), args)) return End("failed", "invalid_arguments");
      string view = (string)args["view"]!;
      result["view"] = view;
      result["scope"] = "midi_remote_" + view;
      result["screenVisibility"] = "unavailable";
      var host = bridge.Read(token);
      result["bridgeVersion"] = host["bridgeVersion"]?.DeepClone();
      if ((bool?)host["capabilities"]?["mappingActive"] != true)
         return End("unavailable", (string?)host["reason"] ?? "inactive_mapping");

      var bankTool = ProjectTool.All.Single(t => t.Name == (view == "tracks" ? "tracks_list" : "mixconsole_channels"));
      var first = bridge.Execute(bankTool, new(), token, out long generation);
      token.ThrowIfCancellationRequested();
      string? context = Text(first["context"]);
      if ((string?)first["status"] != "verified" || string.IsNullOrWhiteSpace(context) ||
         first["observed"] is not JsonObject bank || Integer(bank["bankSize"]) != PageSize ||
         bank["tracks"] is not JsonArray current || current.Count > PageSize || !bank.ContainsKey("selectedId") ||
         (bank["selectedId"] is not null && Text(bank["selectedId"]) is null))
         return End("unavailable", (string?)first["reason"] ?? "bank_unavailable");
      if (args["context"] is { } expected && (string?)expected != context) return End("failed", "stale_context");
      result["context"] = context;
      result["currentBank"] = bank.DeepClone();
      if ((string?)host["bridgeVersion"] != "0.9.0")
      {
         result["source"] = bankTool.Name;
         result["observedCount"] = current.Count;
         return End("partial", "current_bank_only");
      }

      result["source"] = "midi_remote_fixed_zone";
      var pages = new JsonArray();
      result["pages"] = pages;
      var ids = new HashSet<string>(StringComparer.Ordinal);
      string revision = "start";
      bool overflow = false;
      for (int offset = 0; offset < Capacity; offset += PageSize)
      {
         var reply = bridge.Execute(Page, new() { ["context"] = context, ["view"] = view,
            ["offset"] = offset, ["revision"] = revision }, token, out long pageGeneration);
         token.ThrowIfCancellationRequested();
         if ((string?)reply["status"] != "verified") return End("partial", (string?)reply["reason"] ?? "page_unavailable");
         if (generation != pageGeneration || Text(reply["context"]) != context) return End("partial", "context_changed");
         if (reply["observed"] is not JsonObject page || Integer(page["offset"]) != offset ||
            Text(page["revision"]) is not { Length: > 0 } observed ||
            page["tracks"] is not JsonArray rows || rows.Count > PageSize ||
            Flag(page["overflow"]) is not bool more || Flag(page["hasNext"]) is not bool next)
            return End("partial", "invalid_page");
         if (!page.ContainsKey("selectedId") || !JsonNode.DeepEquals(bank["selectedId"], page["selectedId"]) ||
            offset > 0 && (observed != revision || more != overflow)) return End("partial", "inventory_changed");
         int previousSlot = offset - 1;
         foreach (var row in rows)
         {
            if (row is not JsonObject track || Integer(track["slot"]) is not int slot || slot <= previousSlot ||
               slot >= offset + PageSize || Text(track["channelId"]) is not { Length: > 0 } id ||
               !track.ContainsKey("name") || (track["name"] is not null && Text(track["name"]) is null) ||
               !ids.Add(id)) return End("partial", "invalid_page");
            previousSlot = slot;
         }
         revision = observed;
         overflow = more;
         pages.Add((JsonNode)new JsonObject { ["offset"] = offset, ["tracks"] = rows.DeepClone() });
         result["observedCount"] = ids.Count;
         if (!next) break;
         if (offset + PageSize == Capacity) return End("partial", "invalid_page");
      }
      var last = bridge.Execute(bankTool, new(), token, out long finalGeneration);
      token.ThrowIfCancellationRequested();
      if ((string?)last["status"] != "verified" || finalGeneration != generation || (string?)last["context"] != context ||
         !JsonNode.DeepEquals(bank, last["observed"])) return End("partial", "final_bank_unverified");
      result["complete"] = !overflow;
      return End(overflow ? "partial" : "verified", overflow ? "channel_limit" : null);
   }
}
