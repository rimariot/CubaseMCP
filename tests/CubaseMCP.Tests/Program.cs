// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-06
// Collauda il server eseguibile e confronta i conteggi MIDI con WinMM.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Esegue le verifiche di integrazione sul server indicato da riga di comando.</summary>
internal static partial class Program
{
   /// <summary>Nomi attesi degli strumenti nell’ordine esposto dal registro MCP.</summary>
   internal static readonly string[] ReadOnlyNames = ["server_info", "system_info", "diagnostics", "midi_list_devices", "cubase_status", "transport_state", "tracks_list", "mixconsole_channels", "midi_record_targets", "arrangement_state", "recording_state", "snapshot_list", "workflow_list", "project_discover"];
   internal static readonly string[] CompositionNames = ["music_compose_phrase", "music_compare_revisions", "music_preview_midi", "music_arrange_theme"];
   internal static readonly string[] Names = [.. ReadOnlyNames[..5], "transport_state", "transport_play", "transport_stop",
      "transport_record", "transport_set_cycle", "transport_set_metronome", "transport_set_tempo", "project_locate",
      "tracks_list", "tracks_bank", "track_select", "track_create", "track_create_verify", "mixconsole_channels", "mixconsole_bank", "mixconsole_select",
      "mixconsole_read", "mixconsole_set", "mixconsole_meters", "vst_slots", "vst_parameters", "vst_parameter_read", "vst_parameter_set",
      "midi_record_targets", "midi_track_route", "automation_state", "automation_vst_bindings", "automation_read_curve", "automation_set", "automation_write_curve", "arrangement_state", "arrangement_chain_observe", "arrangement_section_add", "arrangement_section_recall", "arrangement_event_trigger", "editing_selection", "editing_apply", "recording_state", "recording_set", "recording_punch_locate", "recording_start", "midi_compose", "midi_record_composition", "midi_readback",
      "snapshot_capture", "snapshot_list", "snapshot_get", "snapshot_compare", "snapshot_restore", "workflow_plan", "workflow_list", "workflow_status", "workflow_validate", "workflow_run", "workflow_recover", "mixing_analyze", "mixing_balance_plan", "supervision_read", "mastering_capture", "mastering_compare", "mastering_chain_plan",
      "project_discover", "project_associate", "project_track_inventory", "midi_capture_playback",
      "music_analyze_harmony", "music_compare_voicings", .. CompositionNames, AudioReportCheck.Name, BlueprintCheck.Validate, BlueprintCheck.Run,
      .. CreativeWorkflowCheck.Names, ProductionPreviewCheck.Name, ProductionRevisionCheck.Name];
   private const string Legacy = "2025-11-25";
   private const string Modern = "2026-07-28";
   private static int checks;

   /// <summary>Registra il controllo superato o interrompe il collaudo se la condizione fallisce.</summary>
   internal static void Check(bool condition, string label)
   {
      if (!condition)
         throw new InvalidDataException(label);
      checks++;
      Console.WriteLine("PASS " + label);
   }

   /// <summary>Avvia i test su pipe e, su richiesta, quelli attraverso Codex.</summary>
   /// <param name="args">Percorso del server e opzioni del collaudo, incluso --stability per le misure ripetute.</param>
   /// <returns>Zero per un collaudo riuscito, uno per un errore e due per argomenti non validi.</returns>
   internal static async Task<int> Main(string[] args)
   {
      if (args.Length < 1 || !File.Exists(args[0]))
      {
         Console.Error.WriteLine("Usage: CubaseMCP.Tests <server.exe> [--expect-aot] [--require-bridge] [--codex] [--stability]");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --score-performance [--playing <observed-context>]");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --production-take <free-start-bar> --confirmed");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --return-take <r4.json> <active-context> --confirmed");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --interrupt-master <insert> --confirmed");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --compare-catalog <stable.exe> | --association-lab <legacy-journal-id>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --inventory-lab | --passive-lab [--expect-mismatch] | --compare-catalog-1.1 <1.1.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --compare-catalog-1.2 <1.2.exe> | --compare-catalog-1.3 <1.3.exe> | --compare-catalog-1.4 <1.4.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --revision-lab <start-bar> [before.log]");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --routing-lab <start-bar> <revised-before.log>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --observe-midi-lab");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --music-offline [--codex]");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --arrangement-offline <r3.json> <r4.json> <evidence-dir> [--codex]");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --audio-offline <evidence-dir> [--codex] | --compare-catalog-1.5 <1.5.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --blueprint-offline <r4.json> <evidence-dir> [--codex] | --compare-catalog-1.6 <1.6.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --creative-offline <evidence-dir> [--codex] | --compare-catalog-1.7 <1.7.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --production-preview-offline <evidence-dir> [--codex] | --compare-catalog-1.8 <1.8.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --production-revision-offline <evidence-dir> [--codex] | --compare-catalog-1.9 <1.9.exe>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --production-routing-lab <document.json> <blueprint.json> <observed-context> <report.json>");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --neon-dreams-take <r4.json> <blueprint.json> <observed-context> <start-bar> --confirmed|--playback-only");
         Console.Error.WriteLine("       CubaseMCP.Tests <server.exe> --neon-dreams-theme-b-take <r6.json> <blueprint.json> <observed-context> --confirmed|--playback-only");
         return 2;
      }
      try
      {
         string exe = Path.GetFullPath(args[0]);
         if (args.ElementAtOrDefault(1) == "--score-performance")
         {
            if (args is not [_, _] && args is not [_, _, "--playing", { Length: > 0 }])
               throw new ArgumentException("Expected optional --playing <observed-context>.");
            await Stability.LongScore(exe, args.ElementAtOrDefault(3));
            return 0;
         }
         if (args.ElementAtOrDefault(1) == "--neon-dreams-theme-b-take")
         {
            if (args is not [_, _, var doc, var plan, var context, var mode] || string.IsNullOrWhiteSpace(context) ||
               mode is not ("--confirmed" or "--playback-only")) throw new ArgumentException("Expected r6, blueprint, context and explicit take or playback mode.");
            await ProductionTake.NeonDreamsPhrase(exe, doc, plan, context, mode == "--playback-only");
            return 0;
         }
         if (args.ElementAtOrDefault(1) == "--neon-dreams-take")
         {
            if (args is not [_, _, var doc, var plan, var context, var start, var mode] ||
               !int.TryParse(start, out int bar) || bar is < 2 or > 9999 || string.IsNullOrWhiteSpace(context) ||
               mode is not ("--confirmed" or "--playback-only")) throw new ArgumentException("Expected r4, blueprint, context, start bar and explicit take or playback mode.");
            await ProductionTake.NeonDreams(exe, doc, plan, context, bar, mode == "--playback-only");
            return 0;
         }
         if (args.ElementAtOrDefault(1) == "--production-routing-lab")
         {
            if (args is not [_, _, var doc, var plan, var context, var reportPath])
               throw new ArgumentException("Expected document.json, blueprint.json, observed mapping context and report.json.");
            await ProjectAssociationCheck.ProductionRoutingLab(exe, doc, plan, context, reportPath);
            return 0;
         }
         if (args is [_, "--return-take", var arrangementPath, var activeContext, "--confirmed"])
         {
            await ProductionTake.Run(exe, 25, ProductionTake.ReturnScore(arrangementPath), activeContext);
            return 0;
         }
         if (args.Contains("--return-take")) throw new ArgumentException("Expected r4.json, active context and --confirmed.");
         if (args.ElementAtOrDefault(1) is "--creative-offline" or "--production-preview-offline" or "--production-revision-offline")
         {
            if (args is not [_, _, var evidenceDir, .. var clientFlags] || clientFlags is not ([] or ["--codex"]))
               throw new ArgumentException("Expected an evidence directory and optional --codex.");
            OfflineCheck verify = args[1] switch
            {
               "--creative-offline" => new CreativeWorkflowCheck(evidenceDir).Verify,
               "--production-preview-offline" => new ProductionPreviewCheck(evidenceDir).Verify,
               _ => new ProductionRevisionCheck(evidenceDir).Verify
            };
            await RunOffline(exe, verify);
            if (clientFlags.Length != 0) await CodexIntegration.Run(exe, false, offlineOnly: true, verify: verify);
            Console.WriteLine($"{checks} checks passed.");
            return 0;
         }
         if (args.ElementAtOrDefault(1) == "--blueprint-offline")
         {
            if (args is not [_, _, var revision, var directory, .. var flags] || flags is not ([] or ["--codex"]))
               throw new ArgumentException("Expected r4.json, evidence directory and optional --codex.");
            var blueprint = new BlueprintCheck(revision, directory);
            foreach (OfflineCheck phase in new OfflineCheck[] { blueprint.Start, blueprint.Resume })
            {
               await RunOffline(exe, phase, blueprint.StateDirectory);
               if (flags.Length != 0) await CodexIntegration.Run(exe, false, true, phase, blueprint.StateDirectory);
            }
            Console.WriteLine($"{checks} checks passed.");
            return 0;
         }
         if (args is [_, "--arrangement-offline", var r3, var r4, var evidence, .. var options])
         {
            if (options is not ([] or ["--codex"])) throw new ArgumentException("Expected optional --codex.");
            var arrangement = new ArrangementCheck(r3, r4, evidence);
            await RunOffline(exe, arrangement.Verify);
            if (options.Length != 0) await CodexIntegration.Run(exe, false, offlineOnly: true, verify: arrangement.Verify);
            Console.WriteLine($"{checks} checks passed.");
            return 0;
         }
         if (args is [_, "--audio-offline", var audioDirectory, .. var audioOptions])
         {
            if (audioOptions is not ([] or ["--codex"])) throw new ArgumentException("Expected optional --codex.");
            var audio = new AudioReportCheck(audioDirectory);
            await RunOffline(exe, audio.Verify);
            if (audioOptions.Length != 0) await CodexIntegration.Run(exe, false, offlineOnly: true, verify: audio.Verify);
            Console.WriteLine($"{checks} checks passed.");
            return 0;
         }
         if (args.Contains("--audio-offline")) throw new ArgumentException("Expected an evidence directory and optional --codex.");
         if (args is [_, "--music-offline"] or [_, "--music-offline", "--codex"])
         {
            await RunOffline(exe);
            if (args.Length == 3) await CodexIntegration.Run(exe, false, offlineOnly: true);
            Console.WriteLine($"{checks} checks passed.");
            return 0;
         }
         if (args is [_, "--observe-midi-lab"])
         {
            await PlaybackObservation.Run();
            return 0;
         }
         if (args.ElementAtOrDefault(1) is "--revision-lab" or "--routing-lab")
         {
            bool restored = args[1] == "--routing-lab";
            if (args.Length is < 3 or > 4 || (restored && args.Length != 4) ||
               !int.TryParse(args[2], out int startBar) || startBar is < 2 or > 9990)
               throw new ArgumentException("Use --revision-lab <start-bar> [before.log] or --routing-lab <start-bar> <revised-before.log>.");
            var baseline = args.Length == 4 ? NoteRevisionCheck.ReadBaseline(args[3], startBar, restored) : null;
            await ProjectAssociationCheck.PassivePlayback(exe, false, startBar, baseline);
            return 0;
         }
         if (args is [_, "--inventory-lab"])
         {
            await ProjectAssociationCheck.Inventory(exe);
            return 0;
         }
         if (args is [_, "--passive-lab"] or [_, "--passive-lab", "--expect-mismatch"])
         {
            await ProjectAssociationCheck.PassivePlayback(exe, args.Length == 3);
            return 0;
         }
         if (args is [_, "--compare-catalog" or "--compare-catalog-1.1" or "--compare-catalog-1.2" or "--compare-catalog-1.3" or "--compare-catalog-1.4" or "--compare-catalog-1.5" or "--compare-catalog-1.6" or "--compare-catalog-1.7" or "--compare-catalog-1.8" or "--compare-catalog-1.9", var stable])
         {
            int count = args[1] switch { "--compare-catalog" => 66, "--compare-catalog-1.1" => 69, "--compare-catalog-1.2" => 70,
               "--compare-catalog-1.3" => 72, "--compare-catalog-1.4" => 75, "--compare-catalog-1.5" => 76, "--compare-catalog-1.6" => 77,
               "--compare-catalog-1.7" => 79, "--compare-catalog-1.8" => 82, _ => 83 };
            await ProjectAssociationCheck.CompareCatalog(exe, Path.GetFullPath(stable), count);
            return 0;
         }
         if (args is [_, "--association-lab", var journal])
         {
            await ProjectAssociationCheck.Run(exe, journal);
            return 0;
         }
         if (args.Contains("--interrupt-master"))
         {
            if (args is not [_, "--interrupt-master", var index, "--confirmed"] || !int.TryParse(index, out int insert) || insert is < 1 or > 16)
               throw new ArgumentException("Use <server.exe> --interrupt-master <insert> --confirmed on the dedicated test bus.");
            await MasteringInterruption.Run(exe, insert);
            return 0;
         }
         if (args.Contains("--production-take"))
         {
            if (args is not [_, "--production-take", var position, "--confirmed"] || !int.TryParse(position, out int bar) || bar is < 2 or > 9990)
               throw new ArgumentException("Use <server.exe> --production-take <free-start-bar> --confirmed on the dedicated test project.");
            await ProductionTake.Run(exe, bar);
            return 0;
         }
         bool requireBridge = args.Contains("--require-bridge");
         await RunProtocol(exe, args.Contains("--expect-aot"), requireBridge);
         if (args.Contains("--codex"))
            await CodexIntegration.Run(exe, requireBridge);
         if (args.Contains("--stability"))
            await Stability.Run(exe, requireBridge);
         Console.WriteLine($"{checks} checks passed.");
         return 0;
      }
      catch (Exception ex)
      {
         Console.Error.WriteLine(ex);
         return 1;
      }
   }

   /// <summary>Verifica le prove restituite dal bridge nel progetto di collaudo attivo.</summary>
   internal static void CheckLiveBridge(JsonObject status)
   {
      Check((bool?)status["connectionVerified"] == true && (string?)status["connection"] == "verified"
         && (string?)status["hostApplication"] == "Cubase" && ((string?)status["hostVersion"])?.StartsWith("16.") == true
         && (int?)status["wireVersion"] == 1 && (string?)status["bridgeVersion"] is "0.8.0" or "0.9.0"
         && (bool?)status["capabilities"]?["mappingActive"] == true, "Correlated bridge handshake with active Cubase 16 mapping");
      Console.WriteLine(status.ToJsonString());
   }

   private static async Task RunProtocol(string exe, bool expectAot, bool requireBridge)
   {
      await using var peer = new JsonProcess(exe);
      int sequence = 1;
      string Request(string method, JsonObject? parameters = null) =>
         new JsonObject { ["jsonrpc"] = "2.0", ["id"] = sequence++, ["method"] = method, ["params"] = parameters ?? new() }.ToJsonString();
      async Task<JsonObject> Rpc(string method, JsonObject? parameters = null) => await peer.Exchange(Request(method, parameters));
      static int? Code(JsonObject reply) => (int?)reply["error"]?["code"];
      static JsonObject Meta(string revision = Modern) => new()
      {
         ["_meta"] = new JsonObject { ["io.modelcontextprotocol/protocolVersion"] = revision,
            ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() }
      };

      Check(Code(await Rpc("tools/list")) == -32602, "Legacy tools require initialization");
      Check(Code(await Rpc("initialize")) == -32602, "Invalid initialize is rejected without advancing session");
      var init = await Rpc("initialize", new JsonObject { ["protocolVersion"] = "2099-01-01",
         ["capabilities"] = new JsonObject(), ["clientInfo"] = new JsonObject { ["name"] = "test", ["version"] = "1" } });
      Check((string?)init["result"]?["protocolVersion"] == Legacy && init["result"]!["capabilities"]!.AsObject().Count == 1
         && init["result"]!["capabilities"]!["tools"] is JsonObject, "Legacy fallback and only tools capability");
      Check(Code(await Rpc("tools/list")) == -32602, "Legacy waits for initialized notification");
      await peer.Send("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
      await peer.Send("""{"jsonrpc":"2.0","method":"notifications/unknown"}""");
      await peer.Send("""{"jsonrpc":"2.0","id":771,"result":{}}""");
      await peer.Send("""{"jsonrpc":"2.0","id":null,"error":{"code":-32700,"message":"bad frame"}}""");
      await peer.Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":"missing"}}""");
      var ping = await peer.Exchange("""{"jsonrpc":"2.0","id":"è-🎹","method":"ping"}""");
      Check(ping["result"]!.AsObject().Count == 0, "Notifications silent, UTF-8 string ID and ping");
      Check(Code(await Rpc("initialize")) == -32600, "Repeated handshake rejected");
      Check(Code(await Rpc("missing")) == -32601, "Unknown method");
      var list = (await Rpc("tools/list"))["result"]!["tools"]!.AsArray();
      Check(list.Select(t => (string?)t!["name"]).SequenceEqual(Names), "Expected tool catalog in deterministic order");
      Check(list.All(t => (bool?)t!["inputSchema"]!["additionalProperties"] == false &&
         (bool?)t["annotations"]!["readOnlyHint"] == (ReadOnlyNames.Contains((string?)t["name"]) || CompositionNames.Contains((string?)t["name"]) ||
            CreativeWorkflowCheck.Names.Contains((string?)t["name"]) || (string?)t["name"] is ProductionPreviewCheck.Name or ProductionRevisionCheck.Name or
            AudioReportCheck.Name or BlueprintCheck.Validate or "music_analyze_harmony" or "music_compare_voicings" or "midi_capture_playback" or "project_track_inventory" or "track_create_verify" or "mixconsole_read" or "mixconsole_meters" or "vst_slots" or "vst_parameters" or "vst_parameter_read" or "midi_compose" or "automation_state" or "automation_vst_bindings" or "automation_read_curve" or "arrangement_chain_observe" or "snapshot_get" or "snapshot_compare" or "workflow_status" or "mixing_analyze" or "supervision_read" or "mastering_compare")),
         "Closed schemas and accurate write annotations");
      foreach (var name in Names)
      {
         var call = (await Rpc("tools/call", new JsonObject { ["name"] = name, ["arguments"] = new JsonObject() }))["result"]!.AsObject();
         bool expectedError = !ReadOnlyNames.Contains(name) || (!requireBridge && name is "transport_state" or "tracks_list" or "mixconsole_channels" or "midi_record_targets" or "arrangement_state" or "recording_state"
            && (string?)call["structuredContent"]?["status"] != "verified");
         Check((bool?)call["isError"] == expectedError && JsonNode.DeepEquals(call["structuredContent"],
            JsonNode.Parse((string)call["content"]![0]!["text"]!)), name + " content matches structuredContent");
         CheckTool(name, call["structuredContent"]!.AsObject(), expectAot);
         if (requireBridge && name == "cubase_status") CheckLiveBridge(call["structuredContent"]!.AsObject());
         if (requireBridge && name == "mixconsole_channels")
         {
            var bank = call["structuredContent"]!;
            Check((string?)bank["status"] == "verified" && bank["observed"]?["tracks"] is JsonArray, "Live MixConsole bank");
            if ((string?)bank["observed"]?["selectedId"] is not { } channelId) continue;
            foreach (string section in new[] { "channel", "eq", "gate", "compressor", "tools", "saturator", "limiter", "sends", "meters" })
            {
               var args = new JsonObject { ["channelId"] = channelId, ["context"] = (string?)bank["context"] };
               if (section != "meters") args["section"] = section;
               var snapshot = await Rpc("tools/call", new JsonObject
               {
                  ["name"] = section == "meters" ? "mixconsole_meters" : "mixconsole_read", ["arguments"] = args
               });
               var observed = snapshot["result"]?["structuredContent"]?["observed"];
               Check((string?)observed?["channelId"] == channelId && (string?)observed["section"] == section &&
                  observed["controls"] is JsonArray { Count: > 0 } controls &&
                  controls.All(p => p?["available"] is JsonValue && ((bool?)p["available"] != true || p["value"] is JsonValue)),
                  "Live MixConsole host feedback for " + section);
            }
            async Task<JsonNode> VstRead(string tool, JsonObject args)
            {
               args["context"] = (string?)bank["context"];
               args["channelId"] = channelId;
               var result = await Rpc("tools/call", new JsonObject { ["name"] = tool, ["arguments"] = args });
               return result["result"]!["structuredContent"]!["observed"]!;
            }
            int offset = 0;
            var slots = new List<JsonNode>();
            do
            {
               var page = await VstRead("vst_slots", new() { ["offset"] = offset });
               slots.AddRange(page["slots"]!.AsArray().OfType<JsonNode>());
               int? next = (int?)page["nextOffset"];
               Check(next is null ? slots.Count == (int?)page["total"] : next > offset && next == slots.Count,
                  "Contiguous VST slot pages");
               if (next is null) break;
               offset = next.Value;
            } while (true);
            Check(slots.Select(s => (string?)s["slot"]).Distinct().Count() == slots.Count, "Unique VST slots");
            foreach (var slot in slots.Where(s => (int?)s["parameterCount"] > 0))
            {
               JsonObject Target() => new() { ["slot"] = (string?)slot["slot"], ["instance"] = (string?)slot["instance"] };
               var args = Target();
               args["offset"] = 0;
               var page = await VstRead("vst_parameters", args);
               Check((int?)page["total"] == (int?)slot["parameterCount"], "VST instance parameter count");
               if (page["parameters"]!.AsArray().FirstOrDefault(p => (bool?)p?["available"] == true) is not { } parameter) continue;
               args = Target();
               args["index"] = (int?)parameter["index"];
               var detail = await VstRead("vst_parameter_read", args);
               Check((string?)detail["parameter"]?["binding"] == (string?)parameter["binding"] &&
                  (string?)detail["instance"] == (string?)slot["instance"], "Independent VST parameter read");
            }
         }
      }
      Check(Code(await Rpc("tools/call", new JsonObject { ["name"] = "missing" })) == -32602, "Unknown tool");
      Check(Code(await Rpc("tools/call", new JsonObject { ["name"] = "diagnostics", ["arguments"] = 7 })) == -32602, "Invalid arguments envelope");
      var invalid = await Rpc("tools/call", new JsonObject { ["name"] = "diagnostics", ["arguments"] = new JsonObject { ["extra"] = 1 } });
      Check((bool?)invalid["result"]?["isError"] == true, "Tool input violates schema");
      Check(Code(await Rpc("tools/list", new JsonObject { ["cursor"] = "bad" })) == -32602, "Invalid cursor");

      foreach (var (frame, code) in new (string, int)[]
      {
         ("{", -32700), ("[]", -32600), ("null", -32600),
         ("""{"jsonrpc":"2.0","id":null,"method":"ping"}""", -32600),
         ("""{"jsonrpc":"2.0","id":1.4,"method":"ping"}""", -32600),
         ("""{"jsonrpc":"1.0","id":3,"method":"ping"}""", -32600),
         ("""{"jsonrpc":"2.0","id":1,"method":"a","method":"b"}""", -32700),
         ("""{"jsonrpc":"2.0","id":1,"method":"\uD800"}""", -32700)
      })
      {
         await peer.Send(frame);
         Check(Code(await peer.Read()) == code, "Reject invalid frame " + frame);
      }
      await peer.Bytes([0xff, 0x0a]);
      Check(Code(await peer.Read()) == -32700, "Invalid UTF-8");
      await peer.Send(new string(' ', 1024 * 1024 + 1));
      Check(Code(await peer.Read()) == -32700, "Oversize line rejected once");
      await peer.Send("""{"jsonrpc":"2.0","id":980,"method":"tools/call","params":{"name":"server_info"}}""");
      await peer.Send("""{"jsonrpc":"2.0","id":981,"method":"tools/call","params":{"name":"cubase_status"}}""");
      var ids = new HashSet<int> { (int)(await peer.Read())["id"]!, (int)(await peer.Read())["id"]! };
      Check(ids.SetEquals([980, 981]), "Pipelined responses correlated after malformed input");
      Check((await peer.Finish()).Contains("listening on stdio"), "EOF exits successfully, diagnostics only on stderr");

      await using var modern = new JsonProcess(exe);
      var inline = Meta();
      inline["name"] = "server_info";
      var direct = await modern.Exchange(Request("tools/call", inline));
      Check((string?)direct["result"]?["structuredContent"]?["protocolVersion"] == Modern
         && (string?)direct["result"]?["resultType"] == "complete", "Modern tool call without handshake or discovery");
      var discovery = (await modern.Exchange(Request("server/discover", Meta())))["result"]!;
      Check(discovery["supportedVersions"]!.AsArray().Count == 2 && discovery["_meta"]!["io.modelcontextprotocol/serverInfo"] is JsonObject
         && discovery["ttlMs"] is not null && discovery["cacheScope"] is not null, "Modern discovery, identity and cache metadata");
      var modernList = (await modern.Exchange(Request("tools/list", Meta())))["result"]!;
      Check(JsonNode.DeepEquals(modernList["tools"], list) && modernList["ttlMs"] is not null, "Modern tool registry");
      var unsupported = await modern.Exchange(Request("tools/list", Meta("2099-01-01")));
      Check(Code(unsupported) == -32022 && unsupported["error"]!["data"]!["supported"]!.AsArray().Count >= 1, "Unsupported modern revision and fallback data");
      var incomplete = Meta();
      incomplete["_meta"]!.AsObject().Remove("io.modelcontextprotocol/clientCapabilities");
      Check(Code(await modern.Exchange(Request("tools/list", incomplete))) == -32602, "Required modern metadata");
      Check(Code(await modern.Exchange(Request("ping", Meta()))) == -32601, "Ping belongs to legacy revision");
      await modern.Finish();
   }

   [DllImport("winmm.dll", EntryPoint = "midiInGetNumDevs")]
   private static extern uint InputCount();
   [DllImport("winmm.dll", EntryPoint = "midiOutGetNumDevs")]
   private static extern uint OutputCount();

   private static void CheckTool(string name, JsonObject data, bool expectAot)
   {
      switch (name)
      {
         case "project_discover":
            Check((int?)data["schemaVersion"] == 1 && data.ContainsKey("persistentProjectId") && data["persistentProjectId"] is null &&
               (bool?)data["association"]?["automaticResumeAllowed"] == false &&
               ((string?)data["status"] == "verified" ? data["observationId"] is JsonValue && data["context"] is JsonValue :
               (string?)data["status"] == "unavailable" && data["context"] is null && data["reason"] is JsonValue),
               "Project discovery distinguishes observed activation and persistent identity");
            break;
         case "server_info":
            Check((string?)data["version"] == typeof(Program).Assembly.GetName().Version!.ToString(3) && (string?)data["architecture"] == "X64"
               && (!expectAot || (string?)data["compilation"] == "NativeAOT"), "Version, architecture and compilation");
            break;
         case "system_info":
            Check((string?)data["osVersion"] == Environment.OSVersion.Version.ToString()
               && (int?)data["logicalProcessorsAvailable"] > 0 && data["cpuFeatures"]?["avx2"] is not null
               && data["processIntrinsics"]?["avx512f"] is not null, "Live OS, hardware and process SIMD features");
            break;
         case "diagnostics":
            Check((string?)data["winmm"] == "available" && (bool?)data["bridgeStatus"]?["bridgeImplemented"] == true, "Live subsystem status");
            break;
         case "midi_list_devices":
            var inputs = data["inputs"]!.AsArray();
            var outputs = data["outputs"]!.AsArray();
            Check(inputs.Count == InputCount() && outputs.Count == OutputCount() && data["errors"]!.AsArray().Count == 0,
               $"Independent WinMM counts ({inputs.Count} inputs, {outputs.Count} outputs)");
            Check(inputs.Concat(outputs).All(d => (int?)d!["id"] >= 0 && d["name"] is JsonValue), "Device IDs and names");
            break;
         case "cubase_status":
            bool verified = (bool)data["connectionVerified"]!;
            Check((bool?)data["bridgeImplemented"] == true && (verified
               ? (string?)data["connection"] == "verified" && data["capabilities"] is JsonObject
               : data["capabilities"] is null && data["reason"] is not null), "Bridge evidence matches connection state");
            break;
      }
   }
}
