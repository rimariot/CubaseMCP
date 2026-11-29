// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Gestisce richieste JSON-RPC, negoziazione MCP e cancellazione degli strumenti.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CubaseMCP.Protocol;

/// <summary>Elabora i messaggi MCP del client e correla ogni risposta all’ID ricevuto.</summary>
/// <param name="tools">Registro degli strumenti invocabili.</param>
/// <param name="output">Destinazione delle risposte JSON-RPC, una per riga.</param>
internal sealed class McpSession(ToolRegistry tools, TextWriter output)
{
   private const string MetaPrefix = "io.modelcontextprotocol/";
   private static readonly UTF8Encoding StrictUtf8 = new(false, true);
   private static readonly JsonDocumentOptions DocumentOptions = new() { AllowDuplicateProperties = false };
   private readonly object gate = new();
   private readonly Dictionary<string, CancellationTokenSource> pending = new(StringComparer.Ordinal);
   private const int MaxPending = 16;
   /// <summary>Traccia l’avanzamento dell’handshake per la revisione con inizializzazione.</summary>
   private enum Phase { New, Initializing, Ready }
   private Phase phase;

   /// <summary>Valida un frame UTF-8 e inoltra richieste e notifiche al gestore appropriato.</summary>
   /// <param name="frame">Memoria valida per la durata della chiamata, oppure null se la riga supera il limite.</param>
   internal void Receive(ReadOnlyMemory<byte>? frame)
   {
      if (frame is null)
      {
         WriteError(null, -32700, "Message exceeds the 1 MiB limit.");
         return;
      }

      try
      {
         StrictUtf8.GetCharCount(frame.Value.Span);
         using var document = JsonDocument.Parse(frame.Value, DocumentOptions);
         Dispatch(document.RootElement);
      }
      catch (Exception ex) when (ex is JsonException or DecoderFallbackException)
      {
         WriteError(null, -32700, "Invalid UTF-8 JSON.");
      }
   }

   private void Dispatch(JsonElement request)
   {
      var idElement = Field(request, "id");
      bool hasId = idElement.ValueKind != JsonValueKind.Undefined;
      string? key = RequestKey(idElement);
      JsonNode? id = key is null ? null : JsonNode.Parse(idElement.GetRawText());
      string? method = StringField(request, "method");
      // Il server non origina richieste nella 0.1 e ignora le risposte prive di correlazione.
      if (StringField(request, "jsonrpc") == "2.0" && Field(request, "method").ValueKind == JsonValueKind.Undefined
         && hasId && (Field(request, "result").ValueKind == JsonValueKind.Object
                  || Field(request, "error").ValueKind == JsonValueKind.Object))
         return;
      if (StringField(request, "jsonrpc") != "2.0" || method is null || (hasId && key is null)
         || Field(request, "result").ValueKind != JsonValueKind.Undefined
         || Field(request, "error").ValueKind != JsonValueKind.Undefined)
      {
         WriteError(id, -32600, "Invalid JSON-RPC request.");
         return;
      }

      var parameters = Field(request, "params");
      if (!hasId)
      {
         Notify(method, parameters);
         return;
      }
      try
      {
         lock (gate)
         {
            if (pending.ContainsKey(key!))
               throw new RpcFault(-32600, "Request ID already in flight.");
         }
         if (parameters.ValueKind is not (JsonValueKind.Object or JsonValueKind.Undefined))
            throw InvalidParams("Expected a params object.");
         string version = SelectProtocol(method, parameters);
         JsonObject result;
         switch (method)
         {
            case "initialize" when version == ServerIdentity.Legacy:
               result = Initialize(parameters);
               break;
            case "ping" when version == ServerIdentity.Legacy:
               result = new();
               break;
            case "server/discover" when version == ServerIdentity.Modern:
               result = new() { ["supportedVersions"] = ServerIdentity.Versions(), ["capabilities"] = ServerIdentity.Capabilities() };
               break;
            case "tools/list":
               if (Field(parameters, "cursor").ValueKind != JsonValueKind.Undefined)
                  throw InvalidParams("No continuation cursor is available.");
               result = tools.List();
               break;
            case "tools/call":
               Call(id!, key!, version, parameters);
               return;
            default:
               throw new RpcFault(-32601, "Method not found.");
         }
         if (version == ServerIdentity.Modern && method is "server/discover" or "tools/list")
         {
            result["ttlMs"] = 60000;
            result["cacheScope"] = "public";
         }
         WriteResult(id!, version, result);
      }
      catch (RpcFault fault)
      {
         WriteError(id, fault.Code, fault.Message, fault.Details);
      }
   }

   /// <summary>Seleziona la revisione dai metadati della richiesta o dallo stato dell’handshake.</summary>
   private string SelectProtocol(string method, JsonElement parameters)
   {
      var meta = Field(parameters, "_meta");
      if (meta.ValueKind is not (JsonValueKind.Object or JsonValueKind.Undefined))
         throw InvalidParams("Expected an object for _meta.");
      var version = Field(meta, MetaPrefix + "protocolVersion");
      bool modern = version.ValueKind != JsonValueKind.Undefined || method == "server/discover"
         || Field(meta, MetaPrefix + "clientCapabilities").ValueKind != JsonValueKind.Undefined;
      if (modern)
      {
         if (version.ValueKind != JsonValueKind.String)
            throw InvalidParams("Expected per-request protocolVersion.");
         if (ReadString(version) != ServerIdentity.Modern)
         {
            throw new RpcFault(-32022, "Unsupported per-request protocol version.", new JsonObject
            {
               ["requested"] = ReadString(version), ["supported"] = ServerIdentity.Versions()
            });
         }
         if (Field(meta, MetaPrefix + "clientCapabilities").ValueKind != JsonValueKind.Object)
            throw InvalidParams("Expected per-request clientCapabilities.");
         var client = Field(meta, MetaPrefix + "clientInfo");
         if (client.ValueKind != JsonValueKind.Undefined)
            ValidateClient(client);
         return ServerIdentity.Modern;
      }
      if (method is not ("initialize" or "ping") && phase != Phase.Ready)
         throw InvalidParams("Initialize the session or supply per-request MCP metadata.");
      return ServerIdentity.Legacy;
   }

   private JsonObject Initialize(JsonElement parameters)
   {
      if (phase != Phase.New)
         throw new RpcFault(-32600, "Session already initialized.");
      if (string.IsNullOrEmpty(StringField(parameters, "protocolVersion"))
         || Field(parameters, "capabilities").ValueKind != JsonValueKind.Object)
         throw InvalidParams("Expected protocolVersion, capabilities and clientInfo.");
      ValidateClient(Field(parameters, "clientInfo"));
      phase = Phase.Initializing;
      return new()
      {
         ["protocolVersion"] = ServerIdentity.Legacy,
         ["capabilities"] = ServerIdentity.Capabilities(), ["serverInfo"] = ServerIdentity.Info()
      };
   }

   private static void ValidateClient(JsonElement client)
   {
      if (StringField(client, "name") is null || StringField(client, "version") is null)
         throw InvalidParams("Expected clientInfo.name and clientInfo.version strings.");
   }

   private void Notify(string method, JsonElement parameters)
   {
      if (parameters.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object))
         return;
      if (method == "notifications/initialized" && phase == Phase.Initializing)
         phase = Phase.Ready;
      if (method != "notifications/cancelled")
         return;
      var key = RequestKey(Field(parameters, "requestId"));
      lock (gate)
      {
         if (key is not null && pending.TryGetValue(key, out var cancellation))
            cancellation.Cancel();
      }
   }

   private void Call(JsonNode id, string key, string version, JsonElement parameters)
   {
      string? name = StringField(parameters, "name");
      if (name is null || !tools.Contains(name))
         throw InvalidParams("Missing or unknown tool name.");
      var arguments = Field(parameters, "arguments");
      if (arguments.ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Object))
         throw InvalidParams("Expected an arguments object.");
      var args = arguments.ValueKind == JsonValueKind.Object ? JsonNode.Parse(arguments.GetRawText())!.AsObject() : null;

      lock (gate)
      {
         if (pending.Count >= MaxPending)
            throw new RpcFault(-31000, "Too many active tool calls. Retry after a response.");
         var cancellation = new CancellationTokenSource();
         pending.Add(key, cancellation);
         _ = Task.Run(() => RunTool(id, key, name, version, cancellation, args));
      }
   }

   /// <summary>Esegue lo strumento e rilascia lo slot pendente anche in caso di errore o cancellazione.</summary>
   private void RunTool(JsonNode id, string key, string name, string version, CancellationTokenSource cancellation, JsonObject? arguments)
   {
      try
      {
         JsonObject result;
         try
         {
            cancellation.Token.ThrowIfCancellationRequested();
            result = tools.Call(name, version, cancellation.Token, arguments);
         }
         catch (Exception ex) when (ex is not OperationCanceledException)
         {
            Console.Error.WriteLine($"Tool {name} failed ({ex.GetType().Name}).");
            result = ToolRegistry.Wrap(new JsonObject { ["message"] = $"Tool failed: {ex.GetType().Name}." }, true);
         }
         lock (gate)
         {
            if (!cancellation.IsCancellationRequested)
               WriteResult(id, version, result);
         }
      }
      catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { }
      catch (IOException) { /* Il client ha chiuso STDOUT durante la richiesta. */ }
      finally
      {
         lock (gate)
         {
            pending.Remove(key);
            cancellation.Dispose();
            Monitor.PulseAll(gate);
         }
      }
   }

   /// <summary>A fine flusso attende fino a cinque secondi le risposte pendenti, quindi segnala la cancellazione.</summary>
   internal void Drain()
   {
      var deadline = Environment.TickCount64 + 5000;
      lock (gate)
      {
         while (pending.Count != 0)
         {
            long remaining = deadline - Environment.TickCount64;
            if (remaining <= 0)
            {
               foreach (var cancellation in pending.Values)
                  cancellation.Cancel();
               // Lascia concludere i Note Off e lo Stop prima di chiudere il processo.
               long cleanup = Environment.TickCount64 + 12000;
               while (pending.Count != 0 && cleanup > Environment.TickCount64)
                  Monitor.Wait(gate, (int)Math.Max(1, cleanup - Environment.TickCount64));
               return;
            }
            Monitor.Wait(gate, (int)remaining);
         }
      }
   }

   private void WriteResult(JsonNode id, string version, JsonObject result)
   {
      if (version == ServerIdentity.Modern)
      {
         result["resultType"] = "complete";
         result["_meta"] = new JsonObject { [MetaPrefix + "serverInfo"] = ServerIdentity.Info() };
      }
      Write(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result });
   }

   private void WriteError(JsonNode? id, int code, string message, JsonObject? data = null)
   {
      var error = new JsonObject { ["code"] = code, ["message"] = message };
      if (data is not null)
         error["data"] = data;
      Write(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = error });
   }

   private void Write(JsonObject response)
   {
      lock (gate)
         output.WriteLine(response.ToJsonString());
   }

   private static JsonElement Field(JsonElement obj, string key)
      => obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(key, out var value) ? value : default;

   private static string? StringField(JsonElement obj, string key)
   {
      var value = Field(obj, key);
      return value.ValueKind == JsonValueKind.String ? ReadString(value) : null;
   }

   private static string ReadString(JsonElement value)
   {
      try { return value.GetString()!; }
      catch (InvalidOperationException ex) { throw new JsonException("Invalid Unicode string.", ex); }
   }

   /// <summary>Costruisce una chiave di correlazione distinta per ID numerici e testuali.</summary>
   private static string? RequestKey(JsonElement id)
   {
      if (id.ValueKind == JsonValueKind.String)
         return "s" + ReadString(id);
      if (id.ValueKind != JsonValueKind.Number)
         return null;
      string raw = id.GetRawText();
      return raw.AsSpan().IndexOfAny('.', 'e', 'E') >= 0 ? null : "n" + (raw == "-0" ? "0" : raw);
   }

   private static RpcFault InvalidParams(string message) => new(-32602, message);
   /// <summary>Contiene il codice e gli eventuali dati da restituire in un errore JSON-RPC.</summary>
   private sealed class RpcFault(int code, string message, JsonObject? details = null) : Exception(message)
   {
      internal int Code => code;
      internal JsonObject? Details => details;
   }
}
