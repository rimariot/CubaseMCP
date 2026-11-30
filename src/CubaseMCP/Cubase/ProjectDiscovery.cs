// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Associa una dichiarazione del musicista a una lettura corrente del bridge in una sessione MCP.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Studio;
using System.Text.Json.Nodes;

namespace CubaseMCP.Cubase;

/// <summary>Raccoglie evidenze dall'host e conserva in memoria l'associazione assistita della sessione.</summary>
internal sealed class ProjectDiscovery(BridgeProbe bridge)
{
   internal const string Discover = "project_discover", Associate = "project_associate";
   private static readonly ProjectTool Transport = ProjectTool.All.Single(tool => tool.Name == "transport_state");
   private readonly SemaphoreSlim gate = new(1, 1);
   private long generation;
   private string? observationId, logicalProjectId;

   /// <summary>Attivato sotto la riserva DAW e mantenuto fino alla chiusura del processo.</summary>
   internal bool ObservationOnly { get; private set; }

   /// <summary>Descrive i contratti aggiuntivi e l'effetto dell'associazione sulle operazioni della sessione.</summary>
   internal static JsonObject Definition(string name)
   {
      bool bind = name == Associate;
      var input = bind ? StudioSchema.Obj(new()
      {
         ["observationId"] = StudioSchema.Str(32), ["logicalProjectId"] = StudioSchema.Str(),
         ["confirmed"] = new JsonObject { ["type"] = "boolean", ["const"] = true }
      }, "observationId", "logicalProjectId", "confirmed") : StudioSchema.Obj(new());
      return new()
      {
         ["name"] = name, ["inputSchema"] = input,
         ["description"] = bind
            ? "After checking the active project in Cubase, confirm its logical ID using the latest project_discover observation in this MCP session. A valid association request puts this session in observation-only mode until exit. Explicit transport_stop remains available."
            : "Read host, bridge capabilities, mapping context and the caller-declared association. The bridge exposes no persistent project identity. Use the returned observationId for an assisted association in this MCP session.",
         ["annotations"] = new JsonObject { ["readOnlyHint"] = !bind, ["destructiveHint"] = false, ["openWorldHint"] = false }
      };
   }

   /// <summary>Ricontrolla l'attivazione e invalida le dichiarazioni precedenti a una discontinuità osservata.</summary>
   internal JsonObject Run(string name, JsonObject args, CancellationToken token)
   {
      if (!StudioSchema.Accepts(Definition(name)["inputSchema"]!, args))
         return new() { ["schemaVersion"] = 1, ["status"] = "failed", ["reason"] = "invalid_arguments" };

      gate.Wait(token);
      try
      {
         bool bind = name == Associate;
         if (bind) ObservationOnly = true;
         var host = bridge.Read(token);
         bool active = (bool?)host["capabilities"]?["mappingActive"] == true;
         long observed = bridge.MappingGeneration;
         var transport = active ? bridge.Execute(Transport, new(), token, out observed) : null;
         string? context = (string?)transport?["status"] == "verified" && transport["observed"] is JsonObject &&
            transport["context"] is JsonValue value && value.TryGetValue<string>(out var current) &&
            !string.IsNullOrWhiteSpace(current) ? current : null;
         token.ThrowIfCancellationRequested();
         bool changed = observed != bridge.MappingGeneration;
         if (changed) context = null;
         if (generation != observed || context is null) Forget();
         generation = observed;

         string? failure = null;
         if (context is null)
            failure = (string?)host["reason"] ?? (string?)transport?["reason"] ??
               (changed ? "context_changed" : active ? "context_unavailable" : "inactive_mapping");
         else if (!bind)
            observationId = Guid.NewGuid().ToString("N");
         else if (observationId is null || observationId != (string?)args["observationId"])
            failure = "stale_observation";
         else
         {
            logicalProjectId = (string)args["logicalProjectId"]!;
            observationId = null;
         }

         return new()
         {
            ["schemaVersion"] = 1, ["status"] = failure is null ? "verified" : bind ? "failed" : "unavailable",
            ["reason"] = failure, ["hostApplication"] = host["hostApplication"]?.DeepClone(),
            ["hostVersion"] = host["hostVersion"]?.DeepClone(), ["hostEdition"] = null, ["editionSource"] = "unavailable",
            ["bridgeVersion"] = host["bridgeVersion"]?.DeepClone(), ["wireVersion"] = host["wireVersion"]?.DeepClone(),
            ["capabilities"] = host["capabilities"]?.DeepClone(), ["context"] = context,
            ["observationId"] = bind ? null : observationId, ["persistentProjectId"] = null,
            ["association"] = new JsonObject
            {
               ["state"] = logicalProjectId is null ? "unbound" : "assisted", ["logicalProjectId"] = logicalProjectId,
               ["source"] = logicalProjectId is null ? null : "user_confirmation",
               ["scope"] = "mcp_session", ["automaticResumeAllowed"] = false, ["reason"] = "persistent_identity_unavailable",
               ["observationOnly"] = ObservationOnly
            }
         };
      }
      catch (OperationCanceledException) { Forget(); throw; }
      finally { gate.Release(); }
   }

   private void Forget()
   {
      observationId = null;
      logicalProjectId = null;
   }
}
