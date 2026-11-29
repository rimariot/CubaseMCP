// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Codifica gli scambi JSON su SysEx e correla la risposta di progetto.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CubaseMCP.Cubase;

/// <summary>Definisce i frame delle operazioni di progetto sul collegamento MIDI Remote.</summary>
internal static class ProjectProtocol
{
   internal const int Capacity = 8192;
   /// <summary>Dimensione massima di una richiesta processabile dal bridge ES5.</summary>
   internal const int RequestCapacity = 2048;

   /// <summary>Codifica un comando con testo JSON ASCII e una sfida di quattro byte.</summary>
   internal static byte[] Request(int challenge, string tool, JsonObject args)
   {
      var frame = BridgeProtocol.Hello(challenge);
      frame[5] = 3;
      var payload = new JsonObject { ["tool"] = tool, ["args"] = args.DeepClone() }.ToJsonString();
      return [.. frame[..^1], .. Encoding.ASCII.GetBytes(payload), 0xf7];
   }

   /// <summary>Scarta echo, risposte obsolete, payload malformati e versioni incompatibili.</summary>
   internal static JsonObject? Decode(ReadOnlySpan<byte> frame, ReadOnlySpan<byte> request)
   {
      if (frame.Length is < 14 or > Capacity || request.Length < 12 || frame[5] != 4 || frame[^1] != 0xf7
         || !frame[..5].SequenceEqual(request[..5]) || !frame[6..11].SequenceEqual(request[6..11])) return null;
      var payload = frame[11..^1];
      if (payload.ContainsAnyExceptInRange((byte)32, (byte)126)) return null;
      try
      {
         var data = JsonNode.Parse(payload, documentOptions: new() { AllowDuplicateProperties = false }) as JsonObject;
         return data?["status"] is JsonValue status && status.TryGetValue<string>(out var s)
            && s is "verified" or "sent" or "failed" or "unknown" ? data : null;
      }
      catch (JsonException) { return null; }
   }
}
