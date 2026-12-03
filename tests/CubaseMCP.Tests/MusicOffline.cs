// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-03
// Collauda le analisi della frase e delle disposizioni sulle due revisioni MCP via STDIO.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

internal static partial class Program
{
   /// <summary>Carica gli esempi incorporati nel client di collaudo.</summary>
   internal static JsonNode MusicFixture(string name)
   {
      using var file = typeof(Program).Assembly.GetManifestResourceStream("Music." + name + ".json")!;
      return JsonNode.Parse(file)!;
   }

   /// <summary>Argomenti completi per le due richieste musicali di riferimento.</summary>
   internal static JsonObject MusicArguments(string name) => name switch
   {
      "music_analyze_harmony" => new() { ["document"] = MusicFixture("phrase-r2"), ["startTick"] = 32640, ["endTick"] = 40320 },
      "music_compare_voicings" => new() { ["document"] = MusicFixture("voice-leading-am-f"), ["query"] = MusicFixture("voice-leading-am-f-query") },
      _ => throw new ArgumentException("Unknown music tool.", nameof(name))
   };

   /// <summary>Controlla le 40 prove della progressione e la preferenza stilistica sugli stessi esempi nei due client.</summary>
   internal static void CheckMusicReport(string name, JsonNode report)
   {
      if (name == "music_compare_voicings")
      {
         var alternatives = report["alternatives"]!.AsArray();
         Check((string?)report["status"] == "ranked" && alternatives.Select(a => (int?)a!["cost"]!["total"]).SequenceEqual([3, 17]) &&
            alternatives.All(a => (bool?)a!["lockedBassPreserved"] == true) && (string?)report["lockedBassEvents"]![0]!["id"] == "bass-a",
            "Am to F/A preserves the bass and ranks costs 3 and 17");
         return;
      }
      var section = report["sections"]![0]!;
      var progression = section["readings"]![0]!["progression"]!.AsArray();
      Check((string?)report["documentId"] == "artist-phrase-17" && (int?)report["revision"] == 2 &&
         progression.Select(p => (string?)p!["roman"]).SequenceEqual(["I", "IV", "V", "I"]) &&
         progression.Select(p => (int?)p!["bar"]).SequenceEqual([18, 19, 20, 21]) && (bool?)progression[3]!["dominantToTonic"] == true,
         "Revised phrase resolves I-IV-V-I in bars 18-21");
      var notes = MusicFixture("phrase-r2")["notes"]!.AsArray();
      var seen = section["frames"]!.AsArray().SelectMany(f => f!["notes"]!.AsArray()).Select(n => (string)n!["id"]!).ToHashSet();
      Check(seen.Count == 40 && seen.SetEquals(notes.Select(n => (string)n!["id"]!)), "Evidence resolves to all 40 source IDs");
   }

   /// <summary>Esegue le verifiche di un caso offline attraverso un client MCP.</summary>
   internal delegate Task OfflineCheck(Func<string, JsonObject, bool, Task<JsonNode>> call, string client);

   /// <summary>Ripete il caso offline sui due protocolli del processo indicato.</summary>
   private static async Task RunOffline(string exe, OfflineCheck? verify = null, string? stateDirectory = null)
   {
      foreach (bool modern in new[] { false, true })
      {
         await using var peer = new JsonProcess(exe, stateDirectory: stateDirectory);
         int id = 0;
         async Task<JsonNode> Rpc(string method, JsonObject args)
         {
            var reply = await peer.Exchange(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = ++id, ["method"] = method, ["params"] = args }.ToJsonString());
            return reply["result"] ?? throw new InvalidDataException(reply["error"]?.ToJsonString());
         }
         if (!modern)
         {
            await Rpc("initialize", new() { ["protocolVersion"] = Legacy, ["capabilities"] = new JsonObject(),
               ["clientInfo"] = new JsonObject { ["name"] = "music-test", ["version"] = "1" } });
            await peer.Send("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
         }
         async Task<JsonNode> Analyze(string tool, JsonObject args, bool invalid = false)
         {
            var parameters = new JsonObject { ["name"] = tool, ["arguments"] = args.DeepClone() };
            if (modern) parameters["_meta"] = new JsonObject { ["io.modelcontextprotocol/protocolVersion"] = Modern,
               ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() };
            var response = await Rpc("tools/call", parameters);
            var data = response["structuredContent"]!;
            Check((bool?)response["isError"] == invalid && JsonNode.DeepEquals(data, JsonNode.Parse((string)response["content"]![0]!["text"]!)),
               tool + " text, structured result and error flag, modern=" + modern);
            return data;
         }
         const string harmony = "music_analyze_harmony", voices = "music_compare_voicings";
         if (verify is not null)
         {
            await verify(Analyze, modern ? Modern : Legacy);
            await peer.Finish();
            continue;
         }
         Console.WriteLine("Composition workflow on " + (modern ? Modern : Legacy));
         await CheckCompositionWorkflow(Analyze);
         foreach (string name in new[] { harmony, voices })
         {
            var args = MusicArguments(name);
            var report = await Analyze(name, args);
            CheckMusicReport(name, report);
            Check(report.ToJsonString() == (await Analyze(name, args)).ToJsonString(), name + " repeatable report");
         }
         var tempo = MusicArguments(harmony);
         const int bar20 = 36480;
         tempo["document"]!["tempoMap"]!.AsArray().Add(new JsonObject { ["tick"] = bar20, ["bpm"] = 90 });
         tempo["startTick"] = bar20;
         tempo["endTick"] = bar20 + 480;
         Check(Math.Abs((double)(await Analyze(harmony, tempo))["durationMilliseconds"]! - 2000.0 / 3) < 0.000001,
            "Tempo map: quarter at 90 BPM");
         tempo["startTick"] = bar20 - 480;
         Check(Math.Abs((double)(await Analyze(harmony, tempo))["durationMilliseconds"]! - (500 + 2000.0 / 3)) < 0.000001,
            "Tempo map: integrate across the change");
         var meter = MusicArguments(harmony);
         meter["document"]!["meterMap"]!.AsArray().Add(new JsonObject { ["tick"] = bar20, ["numerator"] = 3, ["denominator"] = 4 });
         // Campionare due finestre puntuali sulle note tenute della frase per evitare lo scarto degli attacchi.
         foreach (var (tick, bar, beat) in new[] { (bar20 + 962, 20, 3), (bar20 + 1442, 21, 1) })
         {
            meter["startTick"] = tick;
            meter["endTick"] = tick + 1;
            var frame = (await Analyze(harmony, meter))["sections"]![0]!["frames"]![0]!;
            Check((int?)frame["bar"] == bar && (int?)frame["beat"] == beat, $"Meter map: bar {bar}, beat {beat}");
         }
         var phrase = MusicArguments(harmony);
         phrase["document"] = MusicFixture("phrase-dyad");
         var section = (await Analyze(harmony, phrase))["sections"]![0]!;
         Check((string?)section["keyStatus"] == "ambiguous" && section["readings"]!.AsArray().Count > 1 &&
            section["frames"]![0]!["notes"]!.AsArray().Select(n => (string?)n!["id"]).SequenceEqual(["chord-01", "chord-02"]),
            "C-E excerpt retains alternative readings and both source IDs");
         phrase["document"]!["schemaVersion"] = 2;
         var error = await Analyze(harmony, phrase, true);
         Check((string?)error["reason"] == "invalid_arguments" && ((string)error["message"]!).Contains("schemaVersion"), "Unsupported document diagnostic");
         var badQuery = MusicArguments(voices);
         badQuery["query"]!["profile"] = "unknown";
         error = await Analyze(voices, badQuery, true);
         Check(((string)error["message"]!).Contains("profile"), "Invalid profile diagnostic");
         await peer.Finish();
      }
   }
}
