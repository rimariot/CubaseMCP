// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-30
// Esegue una sonda correlata e descrive lo stato osservato del collegamento con la DAW.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace CubaseMCP.Cubase;

/// <summary>Scambia una richiesta su due porte dedicate e ignora le risposte estranee.</summary>
internal interface IBridgeTransport
{
   /// <summary>Invia la sfida e attende una risposta correlata fino al timeout o alla cancellazione.</summary>
   BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token);
   /// <summary>Attende la risposta correlata di un comando di progetto.</summary>
   JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token);
}

/// <summary>Riporta la causa osservabile di un errore del percorso MIDI.</summary>
internal sealed class BridgeException(string state, string message) : Exception(message)
{
   /// <summary>Codice stabile della causa restituito al client.</summary>
   internal string State => state;
}

/// <summary>Serializza le sonde e misura nuovamente il collegamento a ogni richiesta.</summary>
internal sealed class BridgeProbe(IBridgeTransport transport)
{
   internal const string ToCubase = "CubaseMCP Control In";
   internal const string FromCubase = "CubaseMCP Control Out";
   private readonly SemaphoreSlim gate = new(1, 1);
   private string? observedContext;
   private long mappingGeneration;

   /// <summary>Contatore locale delle discontinuità rilevate da tutte le operazioni sul bridge.</summary>
   internal long MappingGeneration => Interlocked.Read(ref mappingGeneration);

   private void ObserveContext(string? context)
   {
      if (context == observedContext) return;
      observedContext = context;
      Interlocked.Increment(ref mappingGeneration);
   }

   /// <summary>Esegue una singola transazione senza ripetere una scrittura priva di riscontro.</summary>
   internal JsonObject Execute(ProjectTool tool, JsonObject arguments, CancellationToken token) =>
      Execute(tool, arguments, token, out _);

   /// <summary>Consegna la generazione osservata nella stessa sezione critica della risposta MIDI.</summary>
   internal JsonObject Execute(ProjectTool tool, JsonObject arguments, CancellationToken token, out long observedGeneration)
   {
      observedGeneration = MappingGeneration;
      if (!tool.Accepts(arguments)) return Failure("failed", "invalid_arguments");
      if (!gate.Wait(TimeSpan.FromSeconds(3), token)) return Failure("failed", "busy");
      try
      {
         var request = ProjectProtocol.Request(RandomNumberGenerator.GetInt32(1 << 28), tool.Name, arguments);
         if (request.Length > ProjectProtocol.RequestCapacity) return Failure("failed", "request_too_large");
         var timeout = TimeSpan.FromSeconds(4);
         var retryWindow = TimeSpan.FromMilliseconds(tool.Name == "transport_stop" ? 3500 : 1200);
         var clock = Stopwatch.StartNew();
         while (true)
         {
            var remaining = timeout - clock.Elapsed;
            if (remaining <= TimeSpan.Zero) return Failure("failed", "busy");
            var reply = transport.ExchangeProject(request, remaining, token);
            ObserveContext(reply?["context"] is JsonValue value && value.TryGetValue<string>(out var context) ? context : null);
            if (reply is null) return Failure(tool.Writes ? "unknown" : "failed", "timeout");
            // Il bridge invia failed/busy prima di accettare il comando. Una risposta persa resta ambigua.
            if ((string?)reply["status"] != "failed" || (string?)reply["reason"] != "busy" ||
               (!string.IsNullOrEmpty((string?)arguments["context"]) && !JsonNode.DeepEquals(arguments["context"], reply["context"])))
               return reply;
            if (clock.Elapsed >= retryWindow) return reply;
            if (token.WaitHandle.WaitOne(50)) token.ThrowIfCancellationRequested();
         }
      }
      catch (BridgeException ex)
      {
         ObserveContext(null);
         return Failure(tool.Writes && ex.State == "midi_error" ? "unknown" : "failed", ex.State);
      }
      catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
      {
         ObserveContext(null);
         return Failure("failed", "winmm_unavailable");
      }
      catch (OperationCanceledException) { ObserveContext(null); throw; }
      finally { observedGeneration = MappingGeneration; gate.Release(); }
   }

   private static JsonObject Failure(string status, string reason) => new() { ["status"] = status, ["reason"] = reason };

   /// <summary>Apre una nuova sessione MIDI e restituisce lo stato osservato in questa richiesta.</summary>
   internal JsonObject Read(CancellationToken token)
   {
      var status = new JsonObject
      {
         ["connection"] = "unavailable", ["bridgeImplemented"] = true, ["connectionVerified"] = false,
         ["activeProject"] = null, ["capabilities"] = null, ["sendPort"] = ToCubase, ["receivePort"] = FromCubase
      };
      if (!gate.Wait(TimeSpan.FromSeconds(3), token))
      {
         status["reason"] = "busy";
         return status;
      }
      try
      {
         var started = Stopwatch.GetTimestamp();
         var hello = BridgeProtocol.Hello(RandomNumberGenerator.GetInt32(1 << 28));
         var reply = transport.Exchange(hello, TimeSpan.FromSeconds(2), token);
         if (reply is null) { status["reason"] = "timeout"; return status; }
         status["roundTripMs"] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
         status["wireVersion"] = reply.WireVersion;
         status["bridgeVersion"] = reply.BridgeVersion;
         status["hostApplication"] = reply.Host;
         status["hostVersion"] = reply.HostVersion;
         if (reply.WireVersion != BridgeProtocol.Version)
         {
            status["reason"] = "incompatible_protocol";
            return status;
         }
         if (!reply.Host.Equals("Cubase", StringComparison.OrdinalIgnoreCase))
         {
            status["reason"] = "unverified_host";
            return status;
         }
         status["connection"] = "verified";
         status["connectionVerified"] = true;
         status["capabilities"] = reply.Capabilities();
         return status;
      }
      catch (BridgeException ex) { status["reason"] = ex.State; status["detail"] = ex.Message; return status; }
      catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
      {
         status["reason"] = "winmm_unavailable";
         status["detail"] = ex.GetType().Name;
         return status;
      }
      finally
      {
         if ((bool?)status["capabilities"]?["mappingActive"] != true) ObserveContext(null);
         gate.Release();
      }
   }
}
