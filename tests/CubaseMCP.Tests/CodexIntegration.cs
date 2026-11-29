// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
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
   internal static async Task Run(string serverExe, bool requireBridge)
   {
      string profile = Directory.CreateTempSubdirectory("CubaseMCP-Codex-").FullName;
      string cli = Environment.GetEnvironmentVariable("CODEX_APP_RUNTIME_CLI_PATH") ?? "codex.exe";
      try
      {
         var register = new ProcessStartInfo(cli) { UseShellExecute = false, CreateNoWindow = true };
         foreach (string arg in new[] { "mcp", "add", "cubase-local", "--", serverExe })
            register.ArgumentList.Add(arg);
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
            ["clientInfo"] = new JsonObject { ["name"] = "cubasemcp_test", ["version"] = "0.4.0" },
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
            var result = await Call("mcpServer/tool/call", new JsonObject
            {
               ["threadId"] = thread, ["server"] = "cubase-local", ["tool"] = name, ["arguments"] = new JsonObject()
            });
            var data = JsonNode.Parse((string)result["content"]![0]!["text"]!);
            bool expectedError = !Program.ReadOnlyNames.Contains(name) || (!requireBridge && name is "transport_state" or "tracks_list" or "mixconsole_channels"
               && (string?)data?["status"] != "verified");
            Program.Check(((bool?)result["isError"] == true) == expectedError && data is JsonObject, "Codex invokes " + name);
            if (requireBridge && name == "cubase_status") Program.CheckLiveBridge(data!.AsObject());
            if (name == "server_info")
               Console.WriteLine($"Codex negotiated {data!["protocolVersion"]} with {data["compilation"]}.");
         }
      }
      finally
      {
         Directory.Delete(profile, recursive: true);
      }
   }
}
