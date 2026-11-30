// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Confronta i cataloghi nativi e verifica in una sessione MCP il cambio fra copie omonime di Artist.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Collauda le due revisioni MCP e la protezione del workflow tra progetti scelti nella DAW.</summary>
internal static class ProjectAssociationCheck
{
   private static JsonObject Parameters() => new() { ["_meta"] = new JsonObject {
      ["io.modelcontextprotocol/protocolVersion"] = "2026-07-28", ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() } };

   private static string Request(string method, JsonObject args) => new JsonObject
      { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method, ["params"] = args }.ToJsonString();

   /// <summary>Confronta tutti i campi delle prime 66 definizioni con l'eseguibile stabile sotto entrambi i protocolli.</summary>
   internal static async Task CompareCatalog(string candidate, string stable)
   {
      static async Task<JsonArray> Read(string exe, bool modern)
      {
         await using var peer = new JsonProcess(exe);
         if (!modern)
         {
            await peer.Exchange(Request("initialize", new() { ["protocolVersion"] = "2025-11-25",
               ["capabilities"] = new JsonObject(), ["clientInfo"] = new JsonObject { ["name"] = "catalog", ["version"] = "1" } }));
            await peer.Send("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
         }
         var result = await peer.Exchange(Request("tools/list", modern ? Parameters() : new()));
         await peer.Finish();
         return result["result"]!["tools"]!.AsArray();
      }
      foreach (bool modern in new[] { false, true })
      {
         var original = await Read(stable, modern);
         var current = await Read(candidate, modern);
         Program.Check(original.Count == 66 && current.Count == 68 && original.Select((tool, i) =>
            JsonNode.DeepEquals(tool, current[i])).All(equal => equal), "66 complete definitions and order match v1.0.0, modern=" + modern);
      }
   }

   /// <summary>Richiede copie A e B preparate e un giornale 1.0 copiato nell'archivio di laboratorio.</summary>
   internal static async Task Run(string exe, string journal)
   {
      if (!Guid.TryParseExact(journal, "N", out _)) throw new ArgumentException("Expected a copied legacy workflow ID.");
      await using var peer = new JsonProcess(exe);
      async Task<JsonObject> Call(string name, JsonObject? args = null)
      {
         var parameters = Parameters();
         parameters["name"] = name;
         parameters["arguments"] = args ?? new JsonObject();
         var reply = await peer.Exchange(Request("tools/call", parameters));
         var data = reply["result"]!["structuredContent"]!.AsObject();
         Console.WriteLine(name + " " + data.ToJsonString());
         return data;
      }
      static void WaitForOperator(string message)
      {
         Console.WriteLine(message);
         if (Console.ReadLine() != "OK") throw new OperationCanceledException("Lab checkpoint cancelled.");
      }
      async Task BlockResume()
      {
         var denied = await Call("workflow_recover", new() { ["id"] = journal, ["action"] = "resume", ["confirmed"] = true });
         Program.Check((string?)denied["status"] == "failed" && (string?)denied["reason"] == "project_identity_unverified",
            "Workflow blocked before DAW access");
      }
      var copied = await Call("workflow_status", new() { ["id"] = journal });
      Program.Check((string?)copied["status"] == "verified", "Copied v1 workflow journal is readable");
      WaitForOperator("Aprire la copia A e verificare il suo percorso in Artist. Digitare OK.");
      var a = await Call("project_discover");
      var bind = await Call("project_associate", new() { ["observationId"] = a["observationId"]?.DeepClone(),
         ["logicalProjectId"] = "laboratorio-A", ["confirmed"] = true });
      Program.Check((string?)bind["association"]?["state"] == "assisted" && (string?)bind["status"] == "verified", "A associated by operator");
      await Call("tracks_list");
      WaitForOperator("Attivare la copia omonima B in Artist. Digitare OK.");
      var b = await Call("project_discover");
      Program.Check((string?)b["status"] == "verified" && (bool?)b["association"]?["automaticResumeAllowed"] == false,
         "B observed with resume disabled");
      await BlockResume();
      await Call("tracks_list");
      WaitForOperator("Chiudere i progetti di prova e verificare che il bridge sia scollegato. Digitare OK.");
      var offline = await Call("project_discover");
      Program.Check((string?)offline["status"] == "unavailable" && offline["capabilities"] is null &&
         offline["context"] is null && offline["association"]?["logicalProjectId"] is null, "Unavailable bridge clears association");
      WaitForOperator("Riaprire A e verificare il percorso in Artist. Digitare OK.");
      var reopened = await Call("project_discover");
      Program.Check((string?)reopened["status"] == "verified" && (string?)reopened["association"]?["state"] == "unbound",
         "Reopened A requires fresh confirmation");
      await BlockResume();
      await peer.Finish();
   }
}
