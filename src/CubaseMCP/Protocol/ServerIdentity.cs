// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Definisce identità e revisioni MCP offerte al client.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Protocol;

/// <summary>Fornisce identità, revisioni e capacità usate da handshake, discovery e diagnostica.</summary>
internal static class ServerIdentity
{
   /// <summary>Revisione che negozia la sessione con initialize.</summary>
   internal const string Legacy = "2025-11-25";
   /// <summary>Revisione che dichiara il protocollo nei metadati di ogni richiesta.</summary>
   internal const string Modern = "2026-07-28";
   /// <summary>Versione a tre componenti ricavata dai metadati dell’assembly del server.</summary>
   internal static readonly string Version = typeof(ServerIdentity).Assembly.GetName().Version!.ToString(3);
   /// <summary>Restituisce nome e versione in un nuovo nodo JSON.</summary>
   internal static JsonObject Info() => new() { ["name"] = "CubaseMCP", ["version"] = Version };
   /// <summary>Dichiara la capacità MCP tools per il catalogo statico.</summary>
   internal static JsonObject Capabilities() => new() { ["tools"] = new JsonObject() };
   /// <summary>Elenca le revisioni supportate in ordine di preferenza.</summary>
   internal static JsonArray Versions() => new(Modern, Legacy);
}
