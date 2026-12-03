// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Collauda via MCP la ripresa della simulazione di r4 dopo il riavvio del client e del server.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Confronta le ricevute prima e dopo la riapertura dello stesso run su un nuovo processo.</summary>
internal sealed class BlueprintCheck(string arrangementPath, string evidenceDirectory)
{
   internal const string Validate = "production_validate", Run = "production_run_offline";
   private const string EventsSha256 = "0A8ED55FCF9FF27B1DDB4B7B2734A53C433CBA77B79E00DB9D12D11409E66F8F";
   internal string StateDirectory { get; } = Path.GetFullPath(Path.Combine(evidenceDirectory, "studio"));
   private readonly JsonNode document = JsonNode.Parse(File.ReadAllBytes(arrangementPath))!["document"]!;

   private JsonObject Arguments() => new() { ["document"] = document.DeepClone(), ["blueprint"] = Program.MusicFixture("four-section-return-blueprint") };

   private string Evidence(string client, string label) =>
      Path.Combine(Directory.CreateDirectory(Path.Combine(evidenceDirectory, client)).FullName, label + ".json");

   private JsonNode Stored(string id) => JsonNode.Parse(File.ReadAllBytes(Path.Combine(StateDirectory, "blueprint-offline-" + id + ".json")))!;

   /// <summary>Ottiene dal preflight l'impronta da autorizzare e salva le prime due ricevute.</summary>
   internal async Task Start(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      var args = Arguments();
      var preflight = await call(Validate, args, false);
      var stages = preflight["stages"]!.AsArray();
      Program.Check((string?)preflight["mode"] == "offline_preflight" && (string?)preflight["status"] == "awaiting_authorization" &&
         (int?)preflight["musicalDocument"]!["revision"] == 4 && stages.Select(s => (string?)s!["preflightStatus"])
            .SequenceEqual(["validated", "awaiting_authorization", "blocked_by_dependency"]) &&
         stages.All(s => (int?)s!["noteCount"] == 42), client + " preflights the 42-note r4 return");
      File.WriteAllText(Evidence(client, "preflight"), preflight.ToJsonString());

      string id = Guid.NewGuid().ToString("N");
      args["action"] = "start";
      args["runId"] = id;
      args["maxStages"] = 2;
      args["approval"] = new JsonObject { ["blueprintSha256"] = preflight["blueprintSha256"]!.DeepClone(), ["stageIds"] = new JsonArray("record") };
      var paused = await call(Run, args, false);
      var checkpoint = paused["checkpoint"]!;
      Program.Check((string?)paused["mode"] == "offline_simulation" && (string?)paused["status"] == "paused" &&
         JsonNode.DeepEquals(paused["executedStages"], new JsonArray("preview", "record")) && (string?)checkpoint["id"] == id &&
         checkpoint["completedStages"]!.AsArray().Select(s => (string?)s!["stageId"]).SequenceEqual(["preview", "record"]) &&
         JsonNode.DeepEquals(checkpoint, Stored(id)), client + " persists preview and record under the requested runId");
      File.WriteAllText(Evidence(client, "start"), paused.ToJsonString());
   }

   /// <summary>Riprende senza approvazione, controlla il checkpoint su disco e ripete la chiamata dopo il completamento.</summary>
   internal async Task Resume(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      var before = JsonNode.Parse(File.ReadAllBytes(Evidence(client, "start")))!["checkpoint"]!;
      string id = (string)before["id"]!;
      var args = Arguments();
      args["runId"] = id;
      args["maxStages"] = 3;
      args["action"] = "start";
      var duplicate = await call(Run, args, true);
      Program.Check((string?)duplicate["reason"] == "record_already_exists" && JsonNode.DeepEquals(Stored(id), before),
         client + " duplicate start preserves the saved checkpoint");
      args["action"] = "resume";
      var resumed = await call(Run, args, false);
      var after = resumed["checkpoint"]!;
      var receipts = after["completedStages"]!.AsArray();
      Program.Check((string?)resumed["status"] == "completed" && JsonNode.DeepEquals(resumed["executedStages"], new JsonArray("verify")) &&
         (string?)after["id"] == id && JsonNode.DeepEquals(before["musicalDocument"], after["musicalDocument"]) &&
         JsonNode.DeepEquals(before["blueprintSha256"], after["blueprintSha256"]) && receipts.Count == 3 &&
         JsonNode.DeepEquals(before["completedStages"]![0], receipts[0]) && JsonNode.DeepEquals(before["completedStages"]![1], receipts[1]) &&
         (string?)receipts[2]!["stageId"] == "verify" && receipts.All(s => (int?)s!["noteCount"] == 42 && (string?)s["eventsSha256"] == EventsSha256) &&
         JsonNode.DeepEquals(after, Stored(id)), client + " fresh process executes only verify and retains the two original receipts");
      File.WriteAllText(Evidence(client, "resume"), resumed.ToJsonString());
      var again = await call(Run, args, false);
      Program.Check((string?)again["status"] == "completed" && again["executedStages"]!.AsArray().Count == 0 &&
         JsonNode.DeepEquals(again["checkpoint"], after) && JsonNode.DeepEquals(Stored(id), after), client + " completed resume executes zero stages");
      File.WriteAllText(Evidence(client, "repeat"), again.ToJsonString());
   }
}
