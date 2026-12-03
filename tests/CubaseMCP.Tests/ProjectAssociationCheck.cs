// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-12-04
// Confronta i cataloghi nativi e verifica in una sessione MCP il cambio fra copie omonime di Artist.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;

namespace CubaseMCP.Tests;

/// <summary>Collauda le due revisioni MCP e la protezione del workflow tra progetti scelti nella DAW.</summary>
internal static class ProjectAssociationCheck
{
   private static JsonObject Parameters() => new() { ["_meta"] = new JsonObject {
      ["io.modelcontextprotocol/protocolVersion"] = "2026-07-28", ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() } };

   private static string Request(string method, JsonObject args) => new JsonObject
      { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = method, ["params"] = args }.ToJsonString();

   private static async Task<JsonObject> CallTool(JsonProcess peer, string name, JsonObject? args = null, TimeSpan? timeout = null)
   {
      var parameters = Parameters();
      parameters["name"] = name;
      parameters["arguments"] = args ?? new JsonObject();
      var reply = await peer.Exchange(Request("tools/call", parameters), timeout);
      var data = reply["result"]!["structuredContent"]!.AsObject();
      Console.WriteLine(name + " " + data.ToJsonString());
      return data;
   }

   /// <summary>Interroga i soli strumenti MCP di lettura sul binario indicato e archivia anche i casi bloccati.</summary>
   internal static async Task ProductionRoutingLab(string exe, string scorePath, string planPath, string expectedContext, string reportPath)
   {
      using var score = File.OpenRead(scorePath);
      using var plan = File.OpenRead(planPath);
      var blueprint = JsonSerializer.Deserialize(plan, BlueprintJsonContext.Default.ProductionBlueprint) ?? throw new JsonException("Missing blueprint.");
      await using var peer = new JsonProcess(exe);
      var report = await ProductionRouting.Inspect(MusicalDocument.Read(score), blueprint, expectedContext, (name, args) => CallTool(peer, name, args));
      await peer.Finish();
      await File.WriteAllTextAsync(reportPath, report.ToJsonString());
      Console.WriteLine($"Routing: {report["status"]}; blockers: {report["blockers"]}");
   }

   /// <summary>Ascolta il progetto MIDI di riferimento nella sessione associata mentre l'operatore avvia Play in Artist.</summary>
   internal static async Task PassivePlayback(string exe, bool changeExpectedBass, int startBar = 6, JsonObject? baseline = null)
   {
      await using var peer = new JsonProcess(exe);
      var discovery = await CallTool(peer, "project_discover");
      var bound = await CallTool(peer, "project_associate", new() { ["observationId"] = discovery["observationId"]?.DeepClone(),
         ["logicalProjectId"] = "laboratorio-cattura", ["confirmed"] = true });
      Program.Check((string?)bound["status"] == "verified" && (bool?)bound["association"]?["observationOnly"] == true &&
         (string?)bound["bridgeVersion"] == "0.8.0", "Protected session on installed bridge");
      var before = await CallTool(peer, "transport_state");
      var bank = await CallTool(peer, "midi_record_targets");
      var tracks = bank["observed"]!["tracks"]!.AsArray();
      var ids = new JsonArray();
      foreach (int channel in new[] { 1, 2 })
         ids.Add(tracks.Single(t => (string?)t?["routing"]?["input"] == "CubaseMCP Notes " + channel)!["channelId"]!.DeepClone());
      var args = new JsonObject { ["context"] = bound["context"]?.DeepClone(), ["targets"] = ids, ["startBar"] = startBar,
         ["score"] = JsonNode.Parse("""
            {"root":60,"scale":"major","progression":[1,4,5,1],"tracks":[
            {"channel":1,"role":"chords","pattern":"X.......x.......","gateSteps":6,"velocity":78},
            {"channel":2,"role":"bass","pattern":"X...x.....x.x...","gateSteps":2,"velocity":92}]}
            """) };
      if (changeExpectedBass) args["score"]!["tracks"]![1]!["velocity"] = 84;
      Console.WriteLine("Avviare Play in Artist durante il pre-roll e attendere il risultato prima di Stop.");
      var result = await CallTool(peer, "midi_capture_playback", args, TimeSpan.FromSeconds(65));
      Program.Check((int?)result["observedCount"] == 40 && (int?)result["preRollSamples"] >= 2 &&
         (int?)result["unmatchedOn"] == 0 && (int?)result["unmatchedOff"] == 0, "40 complete notes captured passively");
      var comparison = result["comparison"]!;
      if (changeExpectedBass)
         Program.Check((string?)result["reason"] == "playback_mismatch" && (int?)comparison["matchedCount"] == 24 &&
            comparison["differences"] is JsonArray { Count: 16 } rows && rows.All(r =>
               (int?)r!["expected"]?["channel"] == 2 && (string?)r["kind"] == "changed" &&
               r["fields"] is JsonArray { Count: 1 } fields && (string?)fields[0] == "velocity"),
            "Only the 16 bass velocities differ in the deliberately changed score");
      else if (baseline is not null)
         NoteRevisionCheck.Verify(baseline, result);
      else
         Program.Check((string?)result["status"] == "verified" && (int?)comparison["matchedCount"] == 40 &&
            (int?)comparison["differenceCount"] == 0, "All 40 notes match the reference");
      var after = await CallTool(peer, "transport_state");
      Program.Check((bool?)after["observed"]?["playing"] == true && (bool?)after["observed"]?["recording"] == false &&
         JsonNode.DeepEquals(before["context"], after["context"]) &&
         JsonNode.DeepEquals(before["observed"]?["left"], after["observed"]?["left"]) &&
         JsonNode.DeepEquals(before["observed"]?["right"], after["observed"]?["right"]) &&
         JsonNode.DeepEquals(bank, await CallTool(peer, "midi_record_targets")), "Playback still running, context, locators and routing preserved");
      await peer.Finish();
   }

   /// <summary>Confronta le due viste di un progetto multibanco e le precondizioni prima e dopo la lettura protetta.</summary>
   internal static async Task Inventory(string exe)
   {
      await using var peer = new JsonProcess(exe);
      var discovery = await CallTool(peer, "project_discover");
      var bound = await CallTool(peer, "project_associate", new() { ["observationId"] = discovery["observationId"]?.DeepClone(),
         ["logicalProjectId"] = "laboratorio-inventario", ["confirmed"] = true });
      Program.Check((string?)bound["status"] == "verified" && (bool?)bound["association"]?["observationOnly"] == true,
         "Inventory uses an observation-only session");
      var before = await CallTool(peer, "transport_state");
      Program.Check((bool?)before["observed"]?["stopped"] == true, "Lab transport stopped");
      foreach (string view in new[] { "tracks", "mixconsole" })
      {
         var bank = view == "tracks" ? "tracks_list" : "mixconsole_channels";
         var initial = await CallTool(peer, bank);
         var inventory = await CallTool(peer, "project_track_inventory", new() { ["view"] = view,
            ["context"] = before["context"]!.DeepClone() });
         var final = await CallTool(peer, bank);
         Program.Check(JsonNode.DeepEquals(initial, final) && JsonNode.DeepEquals(initial["observed"], inventory["currentBank"]),
            view + " bank and selected channel preserved");
         if ((string?)discovery["bridgeVersion"] == "0.8.0")
            Program.Check((string?)inventory["status"] == "partial" && (string?)inventory["reason"] == "current_bank_only",
               view + " stable bridge reports current bank only");
         else
         {
            Program.Check((string?)inventory["status"] == "verified" && (bool?)inventory["complete"] == true &&
               inventory["pages"] is JsonArray { Count: > 1 }, view + " complete multi-page observation");
            var rows = inventory["pages"]!.AsArray().SelectMany(p => p!["tracks"]!.AsArray()).ToArray();
            Program.Check(rows.Length == (int?)inventory["observedCount"] &&
               rows.Select(t => (string?)t!["channelId"]).Distinct().Count() == rows.Length,
               view + " unique runtime channel IDs across pages");
         }
      }
      var after = await CallTool(peer, "transport_state");
      foreach (string key in new[] { "stopped", "recording", "left", "right", "cursor" })
         Program.Check(JsonNode.DeepEquals(before["observed"]![key], after["observed"]![key]), key + " preserved");
      await peer.Finish();
   }

   /// <summary>Confronta tutte le definizioni precedenti e controlla i nomi aggiunti sotto entrambi i protocolli.</summary>
   internal static async Task CompareCatalog(string candidate, string stable, int previousCount = 66)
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
         Program.Check(original.Count == previousCount && current.Count == Program.Names.Length && original.Select((tool, i) =>
            JsonNode.DeepEquals(tool, current[i])).All(equal => equal) &&
            current.Skip(previousCount).Select(tool => (string?)tool!["name"]).SequenceEqual(Program.Names.Skip(previousCount)),
            $"{(modern ? "2026-07-28" : "2025-11-25")}: {previousCount} complete definitions and order match; " +
            $"{current.Count} total; added {string.Join(", ", Program.Names.Skip(previousCount))}");
      }
   }

   /// <summary>Richiede copie A e B preparate e un giornale 1.0 copiato nell'archivio di laboratorio.</summary>
   internal static async Task Run(string exe, string journal)
   {
      if (!Guid.TryParseExact(journal, "N", out _)) throw new ArgumentException("Expected a copied legacy workflow ID.");
      await using var peer = new JsonProcess(exe);
      Task<JsonObject> Call(string name, JsonObject? args = null) => CallTool(peer, name, args);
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
      var activationA = (string?)a["context"];
      Program.Check(!string.IsNullOrEmpty(activationA) && (string?)bind["context"] == activationA &&
         (string?)bind["status"] == "verified" && (string?)bind["association"]?["state"] == "assisted" &&
         (string?)bind["association"]?["logicalProjectId"] == "laboratorio-A" &&
         (bool?)bind["association"]?["observationOnly"] == true, "A associated by operator in the observed activation");
      await Call("tracks_list");
      WaitForOperator("Attivare la copia omonima B in Artist. Digitare OK.");
      var b = await Call("project_discover");
      var activationB = (string?)b["context"];
      Program.Check((string?)b["status"] == "verified" && !string.IsNullOrEmpty(activationB) && activationB != activationA &&
         IsProtectedAndUnbound(b), "B has a different activation and has lost the association with A");
      await BlockResume();
      await Call("tracks_list");
      WaitForOperator("Chiudere i progetti di prova e verificare che il bridge sia scollegato. Digitare OK.");
      var offline = await Call("project_discover");
      Program.Check((string?)offline["status"] == "unavailable" && offline["capabilities"] is null &&
         offline["context"] is null && IsProtectedAndUnbound(offline), "Unavailable bridge clears association and preserves protection");
      WaitForOperator("Riaprire A e verificare il percorso in Artist. Digitare OK.");
      var reopened = await Call("project_discover");
      var reopenedActivation = (string?)reopened["context"];
      Program.Check((string?)reopened["status"] == "verified" && !string.IsNullOrEmpty(reopenedActivation) &&
         reopenedActivation != activationA && reopenedActivation != activationB && IsProtectedAndUnbound(reopened),
         "Reopened A requires fresh confirmation");
      await BlockResume();
      await peer.Finish();
   }

   /// <summary>Verifica la perdita dell'identità dichiarata e il mantenimento della protezione nella stessa sessione.</summary>
   private static bool IsProtectedAndUnbound(JsonObject discovery) =>
      discovery["association"] is JsonObject association && (string?)association["state"] == "unbound" &&
      association.ContainsKey("logicalProjectId") && association["logicalProjectId"] is null &&
      (bool?)association["observationOnly"] == true && (bool?)association["automaticResumeAllowed"] == false;
}
