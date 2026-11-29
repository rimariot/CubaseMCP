// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Definisce e valida gli schemi MCP usati dagli snapshot e dai workflow.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Descrive e valida i contratti chiusi dei comandi di snapshot e workflow.</summary>
internal static class StudioSchema
{
   internal static readonly string[] Names = ["snapshot_capture", "snapshot_list", "snapshot_get", "snapshot_compare", "snapshot_restore",
      "workflow_plan", "workflow_list", "workflow_status", "workflow_validate", "workflow_run", "workflow_recover"];

   internal static JsonObject Obj(JsonObject fields, params string[] required) => new() { ["type"] = "object",
      ["properties"] = fields, ["required"] = Strings(required), ["additionalProperties"] = false };
   private static JsonArray Strings(params string[] items) => new(items.Select(s => (JsonNode?)s).ToArray());
   internal static JsonObject Str(int max = 128) => new() { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = max };
   internal static JsonObject Choice(params string[] values) => new() { ["type"] = "string", ["enum"] = Strings(values) };
   internal static JsonObject Number(double min, double max) => new() { ["type"] = "number", ["minimum"] = min, ["maximum"] = max };
   internal static JsonObject Int(int min, int max) => new() { ["type"] = "integer", ["minimum"] = min, ["maximum"] = max };
   internal static JsonObject Array(JsonObject items) => new() { ["type"] = "array", ["minItems"] = 1, ["maxItems"] = 32, ["items"] = items };
   private static JsonObject Yes() => new() { ["type"] = "boolean", ["const"] = true };
   private static JsonObject Target() => new() { ["oneOf"] = new JsonArray(
      Obj(new() { ["channelId"] = Str(64), ["section"] = Choice("channel","eq","sends","gate","compressor","tools","saturator","limiter"),
         ["parameter"] = Str() }, "channelId","section","parameter"),
      Obj(new() { ["channelId"] = Str(64), ["section"] = Choice("routing"), ["parameter"] = Choice("input","output","channel") }, "channelId","section","parameter"),
      Obj(new() { ["channelId"] = Str(64), ["section"] = Choice("recording"), ["parameter"] = Choice("arm","monitor") }, "channelId","section","parameter"),
      Obj(new() { ["channelId"] = Str(64), ["slot"] = Str(), ["instance"] = Str(), ["index"] = Int(0, int.MaxValue) }, "channelId","slot","instance","index")) };

   /// <summary>Pubblica lo schema, le proprietà degli effetti e la descrizione operativa.</summary>
   internal static JsonObject Definition(string name)
   {
      var value = new JsonObject { ["oneOf"] = new JsonArray(Str(), Number(0, 1)) };
      var (description, schema) = name switch
      {
         "snapshot_capture" => ("Capture 1–32 observed mixer controls, MIDI routing fields or VST parameters by channel ID. Saves an immutable local snapshot. Use stopped transport and visible channels.",
            Obj(new() { ["label"] = Str(), ["context"] = Str(), ["targets"] = Array(Target()) }, "label","context","targets")),
         "snapshot_list" or "workflow_list" => ("List up to 50 local records, newest first. Use nextOffset for the following page.", Obj(new() { ["offset"] = Int(0,int.MaxValue) })),
         "snapshot_get" or "workflow_status" => ("Read the saved snapshot or execution journal by its returned ID.", Obj(new() { ["id"] = Str(32) }, "id")),
         "snapshot_compare" => ("Compare two saved snapshots by target, binding and observed value. Includes added and removed controls.", Obj(new() { ["left"] = Str(32), ["right"] = Str(32) }, "left","right")),
         "snapshot_restore" => ("Restore all or selected keys in the supplied live context. Creates a recoverable journal. Use rebind only to explicitly revalidate a different mapping activation.",
            Obj(new() { ["id"] = Str(32), ["context"] = Str(), ["keys"] = Array(Str(384)), ["confirmed"] = Yes(), ["rebind"] = Yes() }, "id","context","confirmed")),
         "workflow_plan" => ("Prepare ordered reversible mixer, routing or plugin changes. Resolves each target and records its live precondition without writing parameters.",
            Obj(new() { ["label"] = Str(), ["context"] = Str(), ["steps"] = Array(Obj(new() { ["target"] = Target(), ["value"] = value }, "target","value")) }, "label","context","steps")),
         "workflow_validate" => ("Compare a plan's preconditions and verified steps against current Cubase feedback.", Obj(new() { ["id"] = Str(32) }, "id")),
         "workflow_run" => ("Run a confirmed plan with independent readback for each write. maxSteps pauses at a checkpoint. Use workflow_recover after a failure.",
            Obj(new() { ["id"] = Str(32), ["confirmed"] = Yes(), ["maxSteps"] = Int(1,32) }, "id","confirmed")),
         _ => ("Resume a partial plan after resolving its conflict, or roll back only its own changes in reverse order. Requires confirmation.",
            Obj(new() { ["id"] = Str(32), ["confirmed"] = Yes(), ["action"] = Choice("resume","rollback") }, "id","confirmed","action"))
      };
      bool offline = IsOffline(name);
      return new() { ["name"] = name, ["description"] = description, ["inputSchema"] = schema, ["annotations"] = new JsonObject
         { ["readOnlyHint"] = offline, ["destructiveHint"] = name is "workflow_run" or "workflow_recover" or "snapshot_restore", ["openWorldHint"] = false } };
   }

   /// <summary>Individua i comandi che leggono esclusivamente l’archivio locale.</summary>
   internal static bool IsOffline(string name) => name is "snapshot_list" or "workflow_list" or "snapshot_get" or "snapshot_compare" or "workflow_status";

   /// <summary>Valida i dati contro gli stessi vincoli pubblicati al client MCP.</summary>
   internal static bool Accepts(JsonNode schema, JsonNode? data)
   {
      if (schema["oneOf"] is JsonArray variants) return variants.Count(v => Accepts(v!, data)) == 1;
      if (schema["enum"] is JsonArray choices) return choices.Any(c => JsonNode.DeepEquals(c, data));
      if (schema["const"] is { } constant) return JsonNode.DeepEquals(constant, data);
      if ((string?)schema["type"] == "object")
      {
         if (data is not JsonObject obj) return false;
         var fields = schema["properties"]!.AsObject();
         return schema["required"]!.AsArray().All(k => obj.ContainsKey((string)k!)) &&
            obj.All(p => fields[p.Key] is { } field && Accepts(field, p.Value));
      }
      if ((string?)schema["type"] == "array")
         return data is JsonArray a && a.Count >= (int)schema["minItems"]! && a.Count <= (int)schema["maxItems"]! &&
            a.All(v => Accepts(schema["items"]!, v));
      if (data is not JsonValue v) return false;
      return (string?)schema["type"] switch
      {
         "string" => v.TryGetValue<string>(out var s) && !string.IsNullOrWhiteSpace(s) && s.Length <= (int)schema["maxLength"]!,
         "integer" => v.TryGetValue<int>(out var i) && i >= (int)schema["minimum"]! && i <= (int)schema["maximum"]!,
         "number" => AcceptsNumber(v, schema),
         _ => false
      };
   }

   private static bool AcceptsNumber(JsonValue value, JsonNode schema)
   {
      if (!value.TryGetValue<double>(out var number))
      {
         if (!value.TryGetValue<int>(out var integer)) return false;
         number = integer;
      }
      return double.IsFinite(number) && number >= (double)schema["minimum"]! && number <= (double)schema["maximum"]!;
   }
}
