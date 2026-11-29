// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Collauda cancellazione, EOF e concorrenza fra due client durante una cattura reale di mastering.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Interrompe due passaggi di prova e controlla il trasporto da un processo indipendente.</summary>
internal static class MasteringInterruption
{
   private static string Frame(int id, string name, JsonObject args) => new JsonObject {
      ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = "tools/call", ["params"] = new JsonObject {
         ["name"] = name, ["arguments"] = args, ["_meta"] = new JsonObject { ["io.modelcontextprotocol/protocolVersion"] = "2026-07-28",
            ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() } } }.ToJsonString();

   /// <summary>Usa un passaggio di 45 secondi, interrotto dopo la conferma di Play oppure dalla chiusura di STDIN.</summary>
   internal static async Task Run(string exe, int insert)
   {
      await using var observer = new JsonProcess(exe);
      int sequence = 0;
      async Task<JsonObject> Observe(string name, JsonObject args)
      {
         var response = await observer.Exchange(Frame(++sequence, name, args));
         return response["result"]!["structuredContent"]!.AsObject();
      }
      var original = await Observe("transport_state", new());
      Program.Check((bool?)original["observed"]?["stopped"] == true && (bool?)original["observed"]?["recording"] == false, "Studio initially stopped");
      string context = (string)original["context"]!;
      string channel = (string)(await Observe("mixconsole_channels", new()))["observed"]!["selectedId"]!;
      JsonObject Position() => new() { ["context"] = context, ["target"] = "cursor",
         ["time"] = (string?)original["observed"]?["cursor"]?["time"], ["format"] = (string?)original["observed"]?["cursor"]?["format"] };
      foreach (bool explicitCancel in new[] { true, false })
      {
         await using var owner = new JsonProcess(exe);
         await owner.Send(Frame(1, "mastering_capture", new() { ["context"] = context, ["channelId"] = channel, ["insert"] = insert,
            ["scope"] = "Release interruption test", ["durationMs"] = 45000, ["targetLufs"] = -23.0, ["ceilingDbtp"] = -1.0 }));
         try
         {
            // Usare la stessa coppia di porte del processo proprietario per la lettura del trasporto.
            bool playing = false;
            for (int attempt = 0; attempt < 30 && !playing; attempt++)
            {
               var state = await owner.Exchange(Frame(attempt + 2, "transport_state", new()));
               playing = (bool?)state["result"]?["structuredContent"]?["observed"]?["playing"] == true;
               if (!playing) await Task.Delay(75);
            }
            Program.Check(playing, "Playback observed while capture in flight");
            var blocked = await Observe("project_locate", Position());
            Program.Check((string?)blocked["reason"] == "daw_operation_busy", "Concurrent writer rejected before sending MIDI");
            if (explicitCancel)
            {
               await owner.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":1}}""");
               bool stopped = false;
               for (int attempt = 0; attempt < 30 && !stopped; attempt++)
               {
                  var reply = await owner.Exchange(Frame(40 + attempt, "transport_state", new()));
                  var state = reply["result"]?["structuredContent"];
                  stopped = (string?)state?["context"] == context && (bool?)state?["observed"]?["stopped"] == true;
                  if (!stopped) await Task.Delay(75);
               }
               Program.Check(stopped, "Cancellation stopped Cubase while the owner connection remained open");
            }
            await owner.Finish();
            var stateAfter = await Observe("transport_state", new());
            Program.Check((string?)stateAfter["context"] == context && (bool?)stateAfter["observed"]?["stopped"] == true &&
               (bool?)stateAfter["observed"]?["recording"] == false, explicitCancel ? "Stop verified after cancellation" : "Stop verified after EOF");
         }
         finally
         {
            var state = await Observe("transport_state", new());
            if ((string?)state["context"] == context && (bool?)state["observed"]?["playing"] == true && (bool?)state["observed"]?["recording"] == false)
               await Observe("transport_stop", new() { ["context"] = context });
         }
         Program.Check((string?)(await Observe("project_locate", Position()))["status"] == "verified", "Lease released and original cursor restored");
      }
      await observer.Finish();
   }
}
