// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-06
// Misura avvio, latenza, carico concorrente e risorse del processo Native AOT sulle pipe reali.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using CubaseMCP.Midi;

namespace CubaseMCP.Tests;

/// <summary>Esercita processi indipendenti e una sessione persistente con misure end-to-end lato client.</summary>
internal static class Stability
{
   private static string Request(int id, string name, JsonObject? arguments = null) => new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id,
      ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = name, ["arguments"] = arguments ?? new JsonObject(),
         ["_meta"] = new JsonObject { ["io.modelcontextprotocol/protocolVersion"] = "2026-07-28",
            ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() } } }.ToJsonString();

   private static JsonObject Data(JsonObject reply)
   {
      if ((bool?)reply["result"]?["isError"] != false || reply["result"]?["structuredContent"] is not JsonObject data)
         throw new InvalidDataException("Unsuccessful stability sample: " + reply);
      return data;
   }

   private static JsonObject Stats(List<double> times)
   {
      times.Sort();
      double Percentile(double fraction) => Math.Round(times[(int)Math.Ceiling(times.Count * fraction) - 1], 3);
      return new() { ["count"] = times.Count, ["p50Ms"] = Percentile(.5), ["p95Ms"] = Percentile(.95),
         ["p99Ms"] = Percentile(.99), ["maxMs"] = Percentile(1) };
   }

   /// <summary>Misura l'anteprima completa della r6 sul binario nativo, con verifica facoltativa del playback in corso.</summary>
   internal static async Task LongScore(string exe, string? context)
   {
      await using var peer = new JsonProcess(exe);
      if ((string?)Data(await peer.Exchange(Request(1, "server_info")))["compilation"] != "NativeAOT")
         throw new InvalidDataException("Expected Native AOT.");
      int sequence = 1;
      async Task<int?> CursorTick()
      {
         if (context is null) return null;
         var state = Data(await peer.Exchange(Request(++sequence, "transport_state")));
         var observed = state["observed"];
         if ((string?)state["context"] != context || (string?)state["status"] != "verified" ||
            (bool?)observed?["playing"] != true || (bool?)observed["recording"] != false ||
            (bool?)observed["cycle"] != false || (double?)observed["bpm"] != 110)
            throw new InvalidDataException("Playback no longer verified on the expected project.");
         if (!ComposerSession.TryTicks((string?)observed["cursor"]?["time"], out int tick))
            throw new InvalidDataException("Expected a cursor in bars and beats.");
         return tick;
      }

      const string score = "neon-dreams-112-r6";
      var document = Program.MusicFixture(score);
      var blueprint = Program.MusicFixture(score + "-blueprint");
      var args = new JsonObject { ["mode"] = "assistant", ["document"] = document, ["blueprint"] = blueprint };
      var elapsed = new List<double>();
      var startCursor = await CursorTick();
      var before = peer.Counters();
      for (int i = 0; i < 32; i++)
      {
         string request = Request(++sequence, ProductionPreviewCheck.Name, (JsonObject)args.DeepClone());
         long start = Stopwatch.GetTimestamp();
         var result = Data(await peer.Exchange(request));
         elapsed.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
         var preview = result["previews"]?[0];
         if (preview?["events"] is not JsonArray { Count: 1462 } || (int?)preview["endTickExclusive"] != 215040)
            throw new InvalidDataException("Incomplete 112-bar score.");
      }
      var after = peer.Counters();
      var endCursor = await CursorTick();
      if (context is not null && endCursor <= startCursor) throw new InvalidDataException("Playback cursor did not advance.");
      await peer.Finish();
      Console.WriteLine(new JsonObject { ["score"] = score, ["scoreBytes"] = Encoding.UTF8.GetByteCount(document.ToJsonString()),
         ["blueprintBytes"] = Encoding.UTF8.GetByteCount(blueprint.ToJsonString()), ["preview"] = Stats(elapsed),
         ["privateBytesBefore"] = before.PrivateBytes, ["privateBytesAfter"] = after.PrivateBytes,
         ["handlesBefore"] = before.Handles, ["handlesAfter"] = after.Handles, ["serverCpuMs"] = after.CpuMs - before.CpuMs,
         ["playbackStartTick"] = startCursor, ["playbackEndTick"] = endCursor }.ToJsonString());
   }

   /// <summary>Misura i percentili sui campioni verificati e termina al primo errore di contenuto o correlazione.</summary>
   internal static async Task Run(string exe, bool live)
   {
      var startup = new List<double>();
      for (int i = 0; i < 12; i++)
      {
         long start = Stopwatch.GetTimestamp();
         await using var child = new JsonProcess(exe);
         if ((string?)Data(await child.Exchange(Request(1, "server_info")))["compilation"] != "NativeAOT")
            throw new InvalidDataException("Native AOT required for release qualification.");
         startup.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
         await child.Finish();
      }
      await using var peer = new JsonProcess(exe);
      int sequence = 0;
      async Task<JsonObject> Call(string name) => Data(await peer.Exchange(Request(++sequence, name)));
      for (int i = 0; i < 32; i++) await Call("server_info");
      string? context = live ? (string?)(await Call("transport_state"))["context"] : null;
      if (live && context is null) throw new InvalidDataException("Active Cubase mapping required.");
      if (live)
      {
         for (int i = 0; i < 8; i++)
         {
            await Call("transport_state");
            await Call("cubase_status");
         }
      }
      var before = peer.Counters();
      var local = new List<double>();
      var transport = new List<double>();
      var handshake = new List<double>();
      long total = Stopwatch.GetTimestamp();
      const int blocks = 1024;
      var checkpoints = new JsonArray();
      for (int block = 0; block < blocks; block++)
      {
         for (int i = 0; i < 8; i++)
         {
            long start = Stopwatch.GetTimestamp();
            var identity = await Call("server_info");
            local.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if ((string?)identity["name"] != "CubaseMCP") throw new InvalidDataException("Identity changed.");
         }
         // Otto chiamate in volo e ordine delle risposte libero.
         var ids = new HashSet<int>();
         for (int i = 0; i < 8; i++)
         {
            ids.Add(++sequence);
            await peer.Send(Request(sequence, "server_info"));
         }
         for (int i = 0; i < 8; i++)
         {
            var reply = await peer.Read();
            if (!ids.Remove((int)reply["id"]!) || (string?)Data(reply)["name"] != "CubaseMCP")
               throw new InvalidDataException("Uncorrelated pipelined response.");
         }
         if (!live) continue;
         long tick = Stopwatch.GetTimestamp();
         var state = await Call("transport_state");
         transport.Add(Stopwatch.GetElapsedTime(tick).TotalMilliseconds);
         if ((string?)state["context"] != context || (string?)state["status"] != "verified" || (bool?)state["observed"]?["stopped"] != true)
            throw new InvalidDataException("Project or transport changed during stability run.");
         tick = Stopwatch.GetTimestamp();
         var bridge = await Call("cubase_status");
         handshake.Add(Stopwatch.GetElapsedTime(tick).TotalMilliseconds);
         if ((bool?)bridge["connectionVerified"] != true || (bool?)bridge["capabilities"]?["mappingActive"] != true)
            throw new InvalidDataException("Bridge handshake lost.");
         if ((block + 1) % 128 == 0)
         {
            var sample = peer.Counters();
            checkpoints.Add((JsonNode)new JsonObject { ["blocks"] = block + 1, ["handles"] = sample.Handles, ["privateBytes"] = sample.PrivateBytes });
         }
      }
      var after = peer.Counters();
      var report = new JsonObject { ["startupToFirstReply"] = Stats(startup), ["serverInfo"] = Stats(local), ["pipelinedReplies"] = blocks * 8,
         ["transportState"] = live ? Stats(transport) : null, ["handshake"] = live ? Stats(handshake) : null,
         ["sessionMs"] = Math.Round(Stopwatch.GetElapsedTime(total).TotalMilliseconds), ["serverCpuMs"] = Math.Round(after.CpuMs - before.CpuMs),
         ["privateBytesBefore"] = before.PrivateBytes, ["privateBytesAfter"] = after.PrivateBytes,
         ["handlesBefore"] = before.Handles, ["handlesAfter"] = after.Handles, ["checkpoints"] = checkpoints };
      await peer.Finish();
      Console.WriteLine("STABILITY " + report.ToJsonString());
      Program.Check(true, "Restart, pipelining, sustained calls and clean EOF");
   }
}
