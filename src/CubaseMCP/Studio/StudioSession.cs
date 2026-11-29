// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Pianifica, esegue e recupera modifiche selettive con un giornale persistente per passaggio.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Gestisce snapshot immutabili e piani reversibili con letture indipendenti nella DAW.</summary>
internal sealed class StudioSession(BridgeProbe bridge, StudioStore store)
{
   /// <summary>Esegue un comando MCP serializzando l’accesso e conservando l’ID del giornale anche in caso di errore.</summary>
   internal JsonObject Run(string name, JsonObject args, CancellationToken token)
   {
      if (!StudioSchema.Accepts(StudioSchema.Definition(name)["inputSchema"]!, args)) return Failure("invalid_arguments");
      JsonObject? journal = null;
      StudioHost? host = null;
      string? selectionWarning = null;
      JsonObject result;
      try
      {
         using var held = store.Lock();
         try
         {
            string kind = name.StartsWith("snapshot_", StringComparison.Ordinal) ? "snapshot" : "workflow";
            if (name.EndsWith("_list", StringComparison.Ordinal)) return store.List(kind, (int?)args["offset"] ?? 0);
            if (name == "snapshot_compare") return Compare(store.Get(kind, (string)args["left"]!), store.Get(kind, (string)args["right"]!));
            var saved = args["id"] is null ? null : store.Get(kind, (string)args["id"]!);
            if (name is "snapshot_get" or "workflow_status") return Result(saved!);
            var context = (string?)args["context"] ?? (string)saved!["context"]!;
            if (saved is not null && (string?)saved["context"] != context && (bool?)args["rebind"] != true)
               return Failure("stale_context");
            if (kind == "workflow") journal = saved;
            host = new(bridge, context, token);
            host.Open();
            switch (name)
            {
               case "snapshot_capture":
                  var snapshot = Record(kind, (string)args["label"]!, context);
                  snapshot["entries"] = ReadEntries(host, args["targets"]!.AsArray());
                  store.Save(snapshot);
                  result = Result(snapshot);
                  break;
               case "workflow_plan":
               case "snapshot_restore":
                  bool restore = name == "snapshot_restore";
                  var inputs = restore ? RestoreInputs(saved!, args["keys"] as JsonArray) : args["steps"]!.AsArray();
                  var plan = Plan(host, (string?)(restore ? saved!["label"] : args["label"]) ?? "", context, inputs);
                  if (restore) plan["snapshotId"] = (string?)saved!["id"];
                  store.Save(plan);
                  journal = plan;
                  result = restore ? Execute(host, plan, 32, false) : Result(plan);
                  break;
               case "workflow_validate":
                  result = Validate(host, saved!);
                  break;
               case "workflow_recover" when (string?)args["action"] == "rollback":
                  result = Rollback(host, saved!);
                  break;
               default:
                  result = Execute(host, saved!, (int?)args["maxSteps"] ?? 32, name == "workflow_recover");
                  break;
            }
         }
         catch (StudioFault e) { result = Failure(e.Message, journal, e.Uncertain); }
         finally
         {
            if (host is not null)
            {
               try { host.Close(); }
               catch (StudioFault e) { selectionWarning = e.Message; }
            }
         }
      }
      catch (StudioFault e) { result = Failure(e.Message, journal, e.Uncertain); }
      catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
      {
         result = Failure("studio_storage_error", journal, journal is not null);
      }
      if (selectionWarning is { } warning)
      {
         result["selectionWarning"] = warning;
         if ((string?)result["status"] == "verified")
         {
            result["status"] = "unknown";
            result["reason"] = "selection_restore_unverified";
         }
      }
      return result;
   }

   private static JsonObject Record(string kind, string label, string context) => new()
   {
      ["formatVersion"] = 1, ["kind"] = kind, ["id"] = Guid.NewGuid().ToString("N"), ["label"] = label,
      ["context"] = context, ["createdUtc"] = DateTimeOffset.UtcNow.ToString("O")
   };

   private static JsonObject Result(JsonObject record) => new() { ["status"] = "verified",
      [(string)record["kind"]!] = record.DeepClone() };

   private static JsonObject Failure(string reason, JsonObject? journal = null, bool uncertain = false)
   {
      var result = new JsonObject { ["status"] = uncertain ? "unknown" : "failed", ["reason"] = reason };
      if (journal is not null) result["workflow"] = journal.DeepClone();
      return result;
   }

   private static JsonArray ReadEntries(StudioHost host, JsonArray targets)
   {
      var entries = new JsonArray();
      var keys = new HashSet<string>(StringComparer.Ordinal);
      foreach (var target in targets.OfType<JsonObject>())
      {
         if (!keys.Add(StudioHost.Key(target))) throw new StudioFault("duplicate_target");
         entries.Add((JsonNode)host.Read(target));
      }
      return entries;
   }

   private static JsonObject Compare(JsonObject left, JsonObject right)
   {
      static Dictionary<string, JsonObject> Index(JsonObject snapshot) => snapshot["entries"]!.AsArray().OfType<JsonObject>()
         .ToDictionary(e => (string)e["key"]!, StringComparer.Ordinal);
      var a = Index(left);
      var b = Index(right);
      var differences = new JsonArray();
      foreach (var key in a.Keys.Union(b.Keys, StringComparer.Ordinal))
      {
         a.TryGetValue(key, out var old);
         b.TryGetValue(key, out var current);
         string change;
         if (old is null) change = "added";
         else if (current is null) change = "removed";
         else if (!SameBinding(old, current)) change = "binding_changed";
         else change = StudioHost.Equal(old["value"], current["value"]) ? "unchanged" : "changed";
         differences.Add((JsonNode)new JsonObject { ["key"] = key, ["change"] = change,
            ["left"] = old?.DeepClone(), ["right"] = current?.DeepClone() });
      }
      return new() { ["status"] = "verified", ["left"] = (string?)left["id"], ["right"] = (string?)right["id"], ["differences"] = differences };
   }

   private static bool SameBinding(JsonObject a, JsonObject b) => JsonNode.DeepEquals(a["binding"], b["binding"]) &&
      JsonNode.DeepEquals(a["target"], b["target"]);

   private static JsonArray RestoreInputs(JsonObject snapshot, JsonArray? keys)
   {
      var selected = keys?.Select(k => (string)k!).ToHashSet(StringComparer.Ordinal);
      if (keys is not null && selected!.Count != keys.Count) throw new StudioFault("duplicate_key");
      var inputs = new JsonArray();
      foreach (var entry in snapshot["entries"]!.AsArray().OfType<JsonObject>())
      {
         if (selected is not null && !selected.Remove((string)entry["key"]!)) continue;
         inputs.Add(entry.DeepClone());
      }
      if (selected?.Count > 0 || inputs.Count == 0) throw new StudioFault("unknown_key");
      return inputs;
   }

   private static JsonObject Plan(StudioHost host, string label, string context, JsonArray inputs)
   {
      var targets = new JsonArray(inputs.Select(input => input!["target"]!.DeepClone()).ToArray());
      var steps = ReadEntries(host, targets);
      for (int i = 0; i < steps.Count; i++)
      {
         var step = steps[i]!.AsObject();
         var input = inputs[i]!.AsObject();
         if (input["binding"] is not null && !SameBinding(step, input)) throw new StudioFault("binding_changed");
         var desired = input["value"]!;
         if ((string?)step["kind"] == "routing")
         {
            if (desired.GetValueKind() != JsonValueKind.String) throw new StudioFault("invalid_routing_value");
         }
         else if (desired.GetValueKind() != JsonValueKind.Number ||
            (string?)step["kind"] == "switch" && desired.GetValue<double>() is not (0 or 1))
            throw new StudioFault("invalid_control_value");
         if ((bool?)step["writable"] != true && !StudioHost.Equal(step["value"], desired)) throw new StudioFault("read_only");
         step["desired"] = desired.DeepClone();
         step["state"] = "pending";
      }
      var plan = Record("workflow", label, context);
      plan["steps"] = steps;
      plan["phase"] = "planned";
      return plan;
   }

   private static JsonObject Observe(StudioHost host, JsonObject step)
   {
      var actual = host.Read(step["target"]!.AsObject());
      if (!SameBinding(step, actual)) throw new StudioFault("binding_changed");
      return actual;
   }

   private static JsonObject Validate(StudioHost host, JsonObject plan)
   {
      var checks = new JsonArray();
      bool valid = true;
      foreach (var step in plan["steps"]!.AsArray().OfType<JsonObject>())
      {
         var actual = Observe(host, step);
         string? state = (string?)step["state"];
         bool match = state switch
         {
            "applied" or "unchanged" => StudioHost.Equal(actual["value"], step["desired"]),
            "in_flight" or "undoing" => StudioHost.Equal(actual["value"], step["value"]) || StudioHost.Equal(actual["value"], step["desired"]),
            _ => StudioHost.Equal(actual["value"], step["value"])
         };
         valid &= match;
         checks.Add((JsonNode)new JsonObject { ["key"] = (string?)step["key"], ["matches"] = match, ["observed"] = actual });
      }
      return new() { ["status"] = valid ? "verified" : "failed", ["reason"] = valid ? null : "precondition_changed",
         ["id"] = (string?)plan["id"], ["checks"] = checks };
   }

   private JsonObject Execute(StudioHost host, JsonObject plan, int limit, bool recover)
   {
      string? phase = (string?)plan["phase"];
      if (phase == "verified") return ValidateCompletion(host, plan);
      if (phase is "rolling_back" or "rolled_back" || (phase is "partial" or "running" && !recover))
         return Failure("workflow_phase", plan);
      ClearFailure(plan);
      plan["phase"] = "running";
      store.Save(plan);
      foreach (var step in plan["steps"]!.AsArray().OfType<JsonObject>())
      {
         try
         {
            string? state = (string?)step["state"];
            if (state == "pending" && limit == 0)
            {
               plan["phase"] = "paused";
               store.Save(plan);
               return Result(plan);
            }
            var actual = Observe(host, step);
            bool atDesired = StudioHost.Equal(actual["value"], step["desired"]);
            if (state is "applied" or "unchanged")
            {
               if (!atDesired) throw new StudioFault("verified_step_changed");
               continue;
            }
            if (state == "in_flight" && atDesired)
            {
               Checkpoint(plan, step, "applied", actual);
               continue;
            }
            if (!StudioHost.Equal(actual["value"], step["value"])) throw new StudioFault("precondition_changed");
            limit--;
            if (atDesired) Checkpoint(plan, step, "unchanged", actual);
            else Apply(host, plan, step, false);
         }
         catch (StudioFault e) { return Interrupted(plan, step, e, "partial"); }
      }
      return ValidateCompletion(host, plan);
   }

   private JsonObject ValidateCompletion(StudioHost host, JsonObject plan)
   {
      JsonObject check;
      try { check = Validate(host, plan); }
      catch (StudioFault e)
      {
         plan["phase"] = "partial";
         plan["error"] = e.Message;
         store.Save(plan);
         return Failure(e.Message, plan, true);
      }
      if ((string?)check["status"] != "verified")
      {
         plan["phase"] = "partial";
         plan["error"] = "final_readback_changed";
         store.Save(plan);
         var failed = Failure("final_readback_changed", plan);
         failed["verification"] = check;
         return failed;
      }
      plan["phase"] = "verified";
      store.Save(plan);
      var result = Result(plan);
      result["verification"] = check;
      return result;
   }

   private void Apply(StudioHost host, JsonObject plan, JsonObject step, bool undo)
   {
      var before = step[undo ? "desired" : "value"]!;
      var after = step[undo ? "value" : "desired"]!;
      step["state"] = undo ? "undoing" : "in_flight";
      store.Save(plan);
      try { host.Write(step["target"]!.AsObject(), (string)step["binding"]!, before, after); }
      catch (StudioFault e) when (!e.Uncertain)
      {
         step["state"] = undo ? "applied" : "pending";
         throw;
      }
      JsonObject actual;
      try { actual = Observe(host, step); }
      catch (StudioFault e) { throw new StudioFault(e.Message, true); }
      if (!StudioHost.Equal(actual["value"], after)) throw new StudioFault("independent_readback_mismatch", true);
      Checkpoint(plan, step, undo ? "reverted" : "applied", actual);
   }

   private void Checkpoint(JsonObject plan, JsonObject step, string state, JsonObject actual)
   {
      step["state"] = state;
      step["readback"] = actual;
      store.Save(plan);
   }

   private JsonObject Rollback(StudioHost host, JsonObject plan)
   {
      ClearFailure(plan);
      plan["phase"] = "rolling_back";
      store.Save(plan);
      foreach (var step in plan["steps"]!.AsArray().OfType<JsonObject>().Reverse())
      {
         string? state = (string?)step["state"];
         if (state is "pending" or "unchanged" or "reverted") continue;
         try
         {
            var actual = Observe(host, step);
            if (StudioHost.Equal(actual["value"], step["value"])) Checkpoint(plan, step, "reverted", actual);
            else if (StudioHost.Equal(actual["value"], step["desired"])) Apply(host, plan, step, true);
            else throw new StudioFault("rollback_conflict");
         }
         catch (StudioFault e) { return Interrupted(plan, step, e, "rolling_back"); }
      }
      var checks = new JsonArray();
      foreach (var step in plan["steps"]!.AsArray().OfType<JsonObject>().Where(s => (string?)s["state"] == "reverted"))
      {
         try
         {
            var actual = Observe(host, step);
            if (!StudioHost.Equal(actual["value"], step["value"])) throw new StudioFault("rollback_conflict");
            checks.Add((JsonNode)actual);
         }
         catch (StudioFault e) { return Interrupted(plan, step, e, "rolling_back"); }
      }
      plan["phase"] = "rolled_back";
      store.Save(plan);
      var result = Result(plan);
      result["verification"] = checks;
      return result;
   }

   private static void ClearFailure(JsonObject plan)
   {
      plan.Remove("error");
      plan.Remove("failedKey");
   }

   private JsonObject Interrupted(JsonObject plan, JsonObject step, StudioFault error, string phase)
   {
      plan["phase"] = phase;
      plan["error"] = error.Message;
      plan["failedKey"] = (string?)step["key"];
      store.Save(plan);
      return Failure(error.Message, plan, error.Uncertain);
   }
}
