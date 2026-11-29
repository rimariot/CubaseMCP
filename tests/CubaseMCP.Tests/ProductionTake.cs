// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Verifica la presa multitraccia e la riproduzione indipendente nella sessione Artist predisposta.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Collauda la composizione nel progetto di prova predisposto con due ingressi dedicati e un ritorno.</summary>
internal static class ProductionTake
{
   /// <summary>Richiede trasporto fermo, banco disarmato e zona libera; ripristina armamento e cursore dopo la prova.</summary>
   internal static async Task Run(string exe, int bar)
   {
      await using var peer = new JsonProcess(exe);
      int sequence = 0;
      async Task<JsonObject> Call(string tool, JsonObject args, string? expected = "verified")
      {
         var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = ++sequence, ["method"] = "tools/call", ["params"] = new JsonObject {
            ["name"] = tool, ["arguments"] = args, ["_meta"] = new JsonObject { ["io.modelcontextprotocol/protocolVersion"] = ModernVersion,
               ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() } } };
         var result = (await peer.Exchange(request.ToJsonString()))["result"]!["structuredContent"]!.AsObject();
         Console.WriteLine(tool + " " + result.ToJsonString());
         if (expected != null && (string?)result["status"] != expected) throw new InvalidDataException(tool + ": " + result["reason"]);
         return result;
      }
      Program.CheckLiveBridge(await Call("cubase_status", new(), null));
      var transport = await Call("transport_state", new());
      string context = (string)transport["context"]!;
      var initial = transport["observed"]!;
      Program.Check((bool?)initial["stopped"] == true && (bool?)initial["recording"] == false &&
         (bool?)initial["cycle"] == false && (double?)initial["bpm"] == 120, "Fixture stopped at 120 BPM, cycle off");
      var bank = (await Call("midi_record_targets", new()))["observed"]!;
      var tracks = bank["tracks"]!.AsArray();
      Program.Check((bool?)bank["complete"] == true && tracks.All(t => (bool?)t?["armed"] == false && (bool?)t?["monitor"] == false),
         "Entire record bank disarmed, monitoring off");
      string Target(int channel) => (string)tracks.Single(t => (string?)t?["routing"]?["input"] == "CubaseMCP Notes " + channel &&
         (string?)t?["routing"]?["output"] == "CubaseMCP Playback" && (string?)t?["routing"]?["channel"] == channel.ToString())!["channelId"]!;
      string[] ids = [Target(1), Target(2)];
      JsonObject Score() => JsonNode.Parse("""
         {"root":62,"scale":"dorian","progression":[1,4,5,1],"tracks":[
         {"channel":1,"role":"chords","pattern":"X.......x.......","gateSteps":6,"velocity":78},
         {"channel":2,"role":"bass","pattern":"X...x.....x.x...","gateSteps":2,"velocity":92}]}
         """)!.AsObject();
      JsonObject Args() => new() { ["score"] = Score(), ["context"] = context, ["startBar"] = bar, ["targets"] = new JsonArray(ids.Select(s => (JsonNode?)s).ToArray()) };
      JsonObject Arm(string id, bool on) => new() { ["context"] = context, ["channelId"] = id, ["recordMode"] = "arm", ["enabled"] = on };
      var preview = await Call("midi_compose", new() { ["score"] = Score() });
      Program.Check((int?)preview["noteCount"] == 40, "Score compiled at 40 notes");
      var changed = new List<string>();
      try
      {
         var empty = await Call("midi_readback", Args(), "failed");
         Program.Check((string?)empty["reason"] == "playback_mismatch" && (int?)empty["observedCount"] == 0 &&
            (int?)empty["unmatchedOn"] == 0 && (int?)empty["unmatchedOff"] == 0 && (bool?)empty["transportStopped"] == true,
            "No MIDI notes returned in chosen range");
         foreach (string id in ids)
         {
            changed.Add(id);
            await Call("recording_set", Arm(id, true));
         }
         var input = Args();
         input["confirmed"] = true;
         var take = await Call("midi_record_composition", input, "sent");
         Program.Check((bool?)take["transportStopped"] == true && (int?)take["sentNotes"] == 40, "40 note attacks sent; stop verified");
         foreach (string id in ids) await Call("recording_set", Arm(id, false));
         changed.Clear();
         var heard = await Call("midi_readback", Args());
         Program.Check((int?)heard["observedCount"] == 40 && (int?)heard["unmatchedOn"] == 0 && (int?)heard["unmatchedOff"] == 0 &&
            (bool?)heard["transportStopped"] == true, "40 independent playback notes verified on two channels");
      }
      finally
      {
         var failures = new List<string>();
         foreach (string id in changed)
         {
            var disarm = await Call("recording_set", Arm(id, false), null);
            if ((string?)disarm["status"] != "verified") failures.Add(id);
         }
         await Call("project_locate", new() { ["context"] = context, ["target"] = "cursor", ["time"] = (string?)initial["cursor"]?["time"],
            ["format"] = (string?)initial["cursor"]?["format"] });
         if (failures.Count > 0) throw new InvalidDataException("Disarm unverified: " + string.Join(", ", failures));
      }
      await peer.Finish();
   }

   private const string ModernVersion = "2026-07-28";
}
