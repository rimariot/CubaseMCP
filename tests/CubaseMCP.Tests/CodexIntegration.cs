// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-03
// Verifica discovery e invocazioni attraverso un profilo temporaneo di Codex.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Diagnostics;
using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Verifica la registrazione del server e le invocazioni tramite il client MCP di Codex.</summary>
internal static class CodexIntegration
{
   /// <summary>Esegue il collaudo del client in un profilo temporaneo eliminato al termine.</summary>
   /// <param name="serverExe">Percorso assoluto dell’eseguibile da registrare nel profilo di prova.</param>
   /// <param name="requireBridge">Richiede una risposta correlata da una mapping page attiva su Cubase 16.</param>
   /// <param name="offlineOnly">Limita le invocazioni a server_info e al percorso offline.</param>
   /// <param name="verify">Collaudo offline specifico da eseguire sul binario nativo.</param>
   /// <param name="stateDirectory">Archivio condiviso tra gli avvii del solo server MCP di collaudo.</param>
   internal static async Task Run(string serverExe, bool requireBridge, bool offlineOnly = false, Program.OfflineCheck? verify = null,
      string? stateDirectory = null)
   {
      string profile = Directory.CreateTempSubdirectory("CubaseMCP-Codex-").FullName;
      string cli = Environment.GetEnvironmentVariable("CODEX_APP_RUNTIME_CLI_PATH") ?? "codex.exe";
      try
      {
         var register = new ProcessStartInfo(cli) { UseShellExecute = false, CreateNoWindow = true };
         foreach (string arg in new[] { "mcp", "add", "cubase-local" })
            register.ArgumentList.Add(arg);
         if (stateDirectory is not null)
         {
            register.ArgumentList.Add("--env");
            register.ArgumentList.Add("CUBASEMCP_STATE_DIR=" + stateDirectory);
         }
         register.ArgumentList.Add("--");
         register.ArgumentList.Add(serverExe);
         register.Environment["CODEX_HOME"] = profile;
         using (var setup = Process.Start(register)!)
         {
            await setup.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
            Program.Check(setup.ExitCode == 0 && File.Exists(Path.Combine(profile, "config.toml")), "Codex registers in isolated profile");
         }

         await using var peer = new JsonProcess(cli, ["app-server", "--listen", "stdio://"], profile);
         int id = 0;
         async Task<JsonNode> Call(string method, JsonObject parameters)
         {
            id++;
            await peer.Send(new JsonObject { ["id"] = id, ["method"] = method, ["params"] = parameters }.ToJsonString());
            while (true)
            {
               var reply = await peer.Read();
               if (reply["id"] is null)
                  continue;
               if (reply["method"] is not null || (int?)reply["id"] != id)
                  throw new InvalidDataException("Unexpected app-server request or ID: " + reply);
               if (reply["error"] is not null)
                  throw new InvalidDataException(method + " failed: " + reply["error"]);
               return reply["result"]!;
            }
         }

         await Call("initialize", new JsonObject
         {
            ["clientInfo"] = new JsonObject { ["name"] = "cubasemcp_test", ["version"] = typeof(Program).Assembly.GetName().Version!.ToString(3) },
            ["capabilities"] = new JsonObject { ["experimentalApi"] = true }
         });
         await peer.Send("""{"method":"initialized"}""");
         var started = await Call("thread/start", new JsonObject
         {
            ["cwd"] = Environment.CurrentDirectory, ["ephemeral"] = true, ["sandbox"] = "read-only",
            ["approvalPolicy"] = "never"
         });
         string thread = (string)started["thread"]!["id"]!;
         var inventory = await Call("mcpServerStatus/list", new JsonObject { ["threadId"] = thread, ["serverName"] = "cubase-local" });
         var server = inventory["data"]!.AsArray().Single(x => (string?)x!["name"] == "cubase-local")!;
         if (server["tools"] is not JsonObject tools || tools.Count != Program.Names.Length)
            throw new InvalidDataException("Codex did not discover the expected tools: " + server);
         Program.Check(Program.Names.All(tools.ContainsKey), "Codex discovers all tool names");
         foreach (string name in Program.Names)
         {
            if (Program.CompositionNames.Contains(name) || (offlineOnly && name != "server_info")) continue;
            bool musicAnalysis = name is "music_analyze_harmony" or "music_compare_voicings";
            var result = await Call("mcpServer/tool/call", new JsonObject
            {
               ["threadId"] = thread, ["server"] = "cubase-local", ["tool"] = name,
               ["arguments"] = musicAnalysis ? Program.MusicArguments(name) : new JsonObject()
            });
            var data = JsonNode.Parse((string)result["content"]![0]!["text"]!);
            bool expectedError = (!musicAnalysis && !Program.ReadOnlyNames.Contains(name)) || (!requireBridge && name is "transport_state" or "tracks_list" or "mixconsole_channels" or "midi_record_targets" or "arrangement_state" or "recording_state"
               && (string?)data?["status"] != "verified");
            Program.Check(((bool?)result["isError"] == true) == expectedError && data is JsonObject, "Codex invokes " + name);
            if (musicAnalysis) Program.CheckMusicReport(name, data!);
            if (requireBridge && name == "cubase_status") Program.CheckLiveBridge(data!.AsObject());
            if (name == "server_info")
            {
               Console.WriteLine($"Codex negotiated {data!["protocolVersion"]} with {data["compilation"]}.");
               if (verify is not null) Program.Check((string?)data["compilation"] == "NativeAOT", "Codex is connected to the native executable");
            }
         }
         async Task<JsonNode> OfflineCall(string name, JsonObject args, bool expectError)
         {
            var result = await Call("mcpServer/tool/call", new JsonObject
            {
               ["threadId"] = thread, ["server"] = "cubase-local", ["tool"] = name, ["arguments"] = args.DeepClone()
            });
            var data = JsonNode.Parse((string)result["content"]![0]!["text"]!)!;
            Program.Check(((bool?)result["isError"] == true) == expectError &&
               (result["structuredContent"] is null || JsonNode.DeepEquals(data, result["structuredContent"])),
               "Codex invokes " + name + (expectError ? " (expected rejection)" : ""));
            return data;
         }
         if (verify is not null) await verify(OfflineCall, "codex");
         else await Program.CheckCompositionWorkflow(OfflineCall);
         if (offlineOnly) return;
         if (requireBridge)
         {
            var channels = await Call("mcpServer/tool/call", new JsonObject { ["threadId"] = thread,
               ["server"] = "cubase-local", ["tool"] = "project_track_inventory", ["arguments"] = new JsonObject { ["view"] = "tracks" } });
            var data = JsonNode.Parse((string)channels["content"]![0]!["text"]!);
            Program.Check(data?["currentBank"] is JsonObject && (string?)data["status"] is "verified" or "partial",
               "Codex reads live project track inventory");
         }
         var preview = await Call("mcpServer/tool/call", new JsonObject
         {
            ["threadId"] = thread, ["server"] = "cubase-local", ["tool"] = "midi_compose",
            ["arguments"] = JsonNode.Parse("""
               {"score":{"root":60,"scale":"major","progression":[1,4,5,1],"tracks":[
                  {"channel":1,"role":"chords","pattern":"X.......x......."},
                  {"channel":2,"role":"bass","pattern":"X...x.....x.x..."}]}}
               """)
         });
         var music = JsonNode.Parse((string)preview["content"]![0]!["text"]!);
         Program.Check((string?)music?["status"] == "verified" && (int?)music["noteCount"] == 40 &&
            (int?)music["ppq"] == 480, "Codex composes four bars on two MIDI channels");
      }
      finally
      {
         // Un processo figlio può rilasciare il log SQLite subito dopo la terminazione del peer.
         for (int attempt = 0; ; attempt++)
         {
            try { Directory.Delete(profile, recursive: true); break; }
            catch (UnauthorizedAccessException) when (attempt < 20 && Directory.Exists(profile))
            {
               // Il profilo temporaneo può contenere pack Git marcati in sola lettura su Windows.
               var options = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint };
               foreach (var file in new DirectoryInfo(profile).EnumerateFiles("*", options))
                  if (file.IsReadOnly) file.IsReadOnly = false;
               await Task.Delay(100);
            }
            catch (IOException ex) when (attempt < 20 && (ex.HResult & 0xffff) is 32 or 33 or 145)
            {
               await Task.Delay(100);
            }
         }
      }
   }
}
