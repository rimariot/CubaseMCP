// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-04
// Descrive gli strumenti MCP di consultazione e ne prepara i risultati.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Studio;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text.Json.Nodes;

namespace CubaseMCP.Protocol;

/// <summary>Associa i nomi degli strumenti MCP agli schemi di input e alle operazioni di lettura.</summary>
/// <param name="midi">Catalogo usato per enumerare le porte e verificare il sottosistema MIDI.</param>
/// <param name="bridge">Sonda condivisa dalle letture di stato e dalla diagnostica.</param>
internal sealed class ToolRegistry(IMidiDeviceCatalog midi, BridgeProbe bridge)
{
   private readonly ComposerSession composer = new(midi, bridge);
   private readonly ProjectDiscovery discovery = new(bridge);
   private readonly TrackInventory inventory = new(bridge);
   private readonly StudioSession studio = new(bridge, new StudioStore(StudioStore.DefaultRoot));
   private readonly AudioSession audio = new(bridge, new StudioStore(StudioStore.DefaultRoot));
   internal ToolRegistry(IMidiDeviceCatalog midi) : this(midi, new BridgeProbe(new WinMmBridgeTransport(midi))) { }
   /// <summary>Associa nome e descrizione pubblicati all’operazione da eseguire.</summary>
   private sealed record Tool(string Name, string Description, Func<string, CancellationToken, JsonObject> Run);
   private readonly Tool[] tools =
   [
      new("server_info", "Report server identity, negotiated protocol and build.", (version, _) => ServerInfo(version)),
      new("system_info", "Report Windows, process architecture and CPU capabilities.", (_, _) => SystemInfo()),
      new("diagnostics", "Check the protocol engine, MIDI inventory and bridge availability.", (_, token) => Diagnostics(midi, bridge, token)),
      new("midi_list_devices", "Enumerate WinMM input and output devices without opening ports.", (_, token) => midi.Scan(token).ToJson()),
      new("cubase_status", "Probe the Cubase MIDI Remote bridge and report observed host capabilities.", (_, token) => bridge.Read(token))
   ];

   /// <summary>Costruisce il catalogo MCP con schema e annotazioni per ogni strumento.</summary>
   internal JsonObject List()
   {
      var list = new JsonArray();
      foreach (var tool in tools)
      {
         JsonNode definition = new JsonObject
         {
            ["name"] = tool.Name, ["description"] = tool.Description,
            ["inputSchema"] = new JsonObject
            {
               ["type"] = "object", ["properties"] = new JsonObject(), ["additionalProperties"] = false
            },
            ["annotations"] = new JsonObject
            {
               ["readOnlyHint"] = true, ["destructiveHint"] = false, ["openWorldHint"] = false
            }
         };
         list.Add(definition);
      }
      foreach (var tool in ProjectTool.All)
      {
         list.Add((JsonNode)new JsonObject
         {
            ["name"] = tool.Name, ["description"] = tool.Description, ["inputSchema"] = tool.Schema(),
            ["annotations"] = new JsonObject { ["readOnlyHint"] = !tool.Writes,
               ["destructiveHint"] = tool.Name is "transport_record" or "recording_start" or "editing_apply" or "automation_write_curve",
               ["openWorldHint"] = false }
         });
      }
      foreach (var name in ComposerSession.Names) list.Add((JsonNode)ComposerSchema.Definition(name));
      foreach (var name in StudioSchema.Names) list.Add((JsonNode)StudioSchema.Definition(name));
      foreach (var name in AudioSchema.Names) list.Add((JsonNode)AudioSchema.Definition(name));
      list.Add((JsonNode)ProjectDiscovery.Definition(ProjectDiscovery.Discover));
      list.Add((JsonNode)ProjectDiscovery.Definition(ProjectDiscovery.Associate));
      list.Add((JsonNode)TrackInventory.Definition());
      list.Add((JsonNode)ComposerSchema.Definition(ComposerSession.Passive));
      foreach (string name in MusicTools.Names) list.Add((JsonNode)MusicTools.Definition(name));
      list.Add((JsonNode)AudioReportTool.Definition());
      list.Add((JsonNode)BlueprintTools.Definition(BlueprintTools.Validate));
      list.Add((JsonNode)BlueprintTools.Definition(BlueprintTools.Run));
      foreach (string name in HarmonizationTools.Names) list.Add((JsonNode)HarmonizationTools.Definition(name));
      list.Add((JsonNode)BlueprintTools.Definition(BlueprintTools.Preview));
      list.Add((JsonNode)BlueprintTools.Definition(BlueprintTools.ReviseThemeB));
      return new JsonObject { ["tools"] = list };
   }

   /// <summary>Verifica se il nome identifica uno strumento del catalogo.</summary>
   internal bool Contains(string name) => Array.Exists(tools, t => t.Name == name) ||
      Array.Exists(ProjectTool.All, t => t.Name == name) || ComposerSession.Names.Contains(name) || StudioSchema.Names.Contains(name) ||
      AudioSchema.Names.Contains(name) || name is ProjectDiscovery.Discover or ProjectDiscovery.Associate or TrackInventory.Name or
         ComposerSession.Passive or AudioReportTool.Name or BlueprintTools.Validate or BlueprintTools.Run or BlueprintTools.Preview or BlueprintTools.ReviseThemeB ||
      MusicTools.Names.Contains(name) || HarmonizationTools.Names.Contains(name);

   /// <summary>Esegue uno strumento già validato e prepara il risultato MCP.</summary>
   /// <param name="name">Nome dello strumento presente nel registro.</param>
   /// <param name="version">Revisione MCP selezionata per la richiesta.</param>
   /// <param name="cancellation">Token propagato alla scansione MIDI.</param>
   /// <param name="arguments">Argomenti forniti dal client per questa operazione.</param>
   /// <returns>Contenuto testuale e strutturato, con l’eventuale indicazione di errore.</returns>
   internal JsonObject Call(string name, string version, CancellationToken cancellation, JsonObject? arguments = null)
   {
      var operation = Array.Find(ProjectTool.All, t => t.Name == name);
      bool writes = (operation?.Writes == true && name != "transport_stop") ||
         name is ComposerSession.Record or ComposerSession.Readback or "mastering_capture" or "mixing_balance_plan" or "mastering_chain_plan" ||
         (StudioSchema.Names.Contains(name) && !StudioSchema.IsOffline(name));
      if (!writes && name != ProjectDiscovery.Associate) return Dispatch(name, version, cancellation, arguments, operation);
      // I client MCP possono avviare più processi per la stessa DAW. Le letture e lo Stop restano accessibili.
      using var lease = new Mutex(false, @"Local\CubaseMCP-DawOperation");
      try { if (!lease.WaitOne(0)) return Wrap(new JsonObject { ["status"] = "failed", ["reason"] = "daw_operation_busy" }, true); }
      catch (AbandonedMutexException) { /* Il sistema ha assegnato il mutex al chiamante. */ }
      try
      {
         if (writes && discovery.ObservationOnly)
            return Wrap(new JsonObject { ["status"] = "failed", ["reason"] = "project_identity_unverified" }, true);
         return Dispatch(name, version, cancellation, arguments, operation);
      }
      finally { lease.ReleaseMutex(); }
   }

   private JsonObject Dispatch(string name, string version, CancellationToken cancellation, JsonObject? arguments, ProjectTool? operation)
   {
      if (name is BlueprintTools.Validate or BlueprintTools.Run or BlueprintTools.Preview or BlueprintTools.ReviseThemeB)
         return BlueprintTools.Call(name, arguments ?? new(), cancellation);
      if (name == AudioReportTool.Name)
         return AudioReportTool.Call(arguments ?? new(), cancellation);
      if (MusicTools.Names.Contains(name) || HarmonizationTools.Names.Contains(name))
         return MusicTools.Call(name, arguments ?? new(), cancellation);
      if (name == TrackInventory.Name)
      {
         var result = inventory.Read(arguments ?? new(), cancellation);
         return Wrap(result, (string?)result["status"] is "failed" or "unavailable");
      }
      if (name is ProjectDiscovery.Discover or ProjectDiscovery.Associate)
      {
         var result = discovery.Run(name, arguments ?? new(), cancellation);
         return Wrap(result, (string?)result["status"] == "failed");
      }
      if (AudioSchema.Names.Contains(name))
      {
         var result = audio.Run(name, arguments ?? new(), cancellation);
         return Wrap(result, (string?)result["status"] != "verified");
      }
      if (StudioSchema.Names.Contains(name))
      {
         var result = studio.Run(name, arguments ?? new(), cancellation);
         return Wrap(result, (string?)result["status"] != "verified");
      }
      if (ComposerSession.Names.Contains(name) || name == ComposerSession.Passive)
      {
         var result = composer.Run(name, arguments ?? new(), cancellation);
         return Wrap(result, (string?)result["status"] is not ("verified" or "sent"));
      }
      if (operation is not null)
      {
         var observation = bridge.Execute(operation, arguments ?? new(), cancellation);
         return Wrap(observation, (string?)observation["status"] is not ("verified" or "sent"));
      }
      if (arguments?.Count > 0) return Wrap(new JsonObject { ["message"] = "This tool accepts no arguments." }, true);
      var tool = Array.Find(tools, t => t.Name == name)!;
      JsonObject data = tool.Run(version, cancellation);
      bool partial = data["errors"] is JsonArray { Count: > 0 };
      return Wrap(data, partial);
   }

   /// <summary>Rende disponibili gli stessi dati come testo JSON e come contenuto strutturato MCP.</summary>
   internal static JsonObject Wrap(JsonObject data, bool error) => new()
   {
      ["content"] = new JsonArray(new JsonObject { ["type"] = "text", ["text"] = data.ToJsonString() }),
      ["structuredContent"] = data, ["isError"] = error
   };

   private static JsonObject ServerInfo(string version)
   {
      var info = ServerIdentity.Info();
      info["protocolVersion"] = version;
      info["supportedVersions"] = ServerIdentity.Versions();
      info["architecture"] = RuntimeInformation.ProcessArchitecture.ToString();
      info["runtime"] = RuntimeInformation.FrameworkDescription;
      info["compilation"] = RuntimeFeature.IsDynamicCodeSupported ? "JIT" : "NativeAOT";
#if DEBUG
      info["configuration"] = "Debug";
#else
      info["configuration"] = "Release";
#endif
      return info;
   }

   private static JsonObject SystemInfo()
   {
      // CPUID descrive la CPU anche quando il compilatore AOT limita gli intrinsics utilizzabili.
      int maxLeaf = X86Base.CpuId(0, 0).Eax;
      int leaf1 = maxLeaf >= 1 ? X86Base.CpuId(1, 0).Ecx : 0;
      int leaf7 = maxLeaf >= 7 ? X86Base.CpuId(7, 0).Ebx : 0;
      return new()
      {
         ["os"] = RuntimeInformation.OSDescription,
         ["osVersion"] = Environment.OSVersion.Version.ToString(),
         ["osArchitecture"] = RuntimeInformation.OSArchitecture.ToString(),
         ["processArchitecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
         ["logicalProcessorsAvailable"] = Environment.ProcessorCount,
         ["cpuFeatures"] = new JsonObject
         {
            ["sse42"] = (leaf1 & (1 << 20)) != 0,
            ["avx2"] = (leaf7 & (1 << 5)) != 0,
            ["avx512f"] = (leaf7 & (1 << 16)) != 0
         },
         ["processIntrinsics"] = new JsonObject
         {
            ["sse42"] = Sse42.IsSupported, ["avx2"] = Avx2.IsSupported, ["avx512f"] = Avx512F.IsSupported
         },
         ["timerFrequencyHz"] = Stopwatch.Frequency
      };
   }

   private static JsonObject Diagnostics(IMidiDeviceCatalog catalog, BridgeProbe bridge, CancellationToken token)
   {
      var result = new JsonObject
      {
         ["protocol"] = "serving", ["transport"] = "stdio"
      };
      try
      {
         var devices = catalog.Scan(token);
         result["winmm"] = devices.Errors.Count == 0 ? "available" : "partial";
         result["inputCount"] = devices.Inputs.Count;
         result["outputCount"] = devices.Outputs.Count;
         result["errors"] = devices.Errors;
      }
      catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
      {
         result["winmm"] = "unavailable";
         result["errors"] = new JsonArray(new JsonObject { ["reason"] = ex.GetType().Name });
      }
      var status = bridge.Read(token);
      result["cubaseBridge"] = (string?)status["connection"];
      result["bridgeStatus"] = status;
      return result;
   }
}
