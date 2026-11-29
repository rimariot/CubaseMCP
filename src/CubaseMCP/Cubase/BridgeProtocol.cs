// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Codifica la sfida e valida identità, versione e capacità della risposta SysEx.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text;
using System.Text.Json.Nodes;

namespace CubaseMCP.Cubase;

/// <summary>Risposta decodificata dal bridge che ha restituito la sfida corrente.</summary>
internal sealed record BridgeReply(int WireVersion, string BridgeVersion, int Flags, string Host, string HostVersion)
{
   /// <summary>Espande i sette bit della risposta in proprietà leggibili dal client MCP.</summary>
   internal JsonObject Capabilities() => new()
   {
      ["mappingActive"] = (Flags & 1) != 0, ["transportValuesExposed"] = (Flags & 2) != 0,
      ["mixConsoleExposed"] = (Flags & 4) != 0, ["commandBindingExposed"] = (Flags & 8) != 0,
      ["directAccessExposed"] = (Flags & 16) != 0, ["selectedChannelRootReadable"] = (Flags & 32) != 0,
      ["rootParameterCountReadable"] = (Flags & 64) != 0
   };
}

/// <summary>Definisce il frame SysEx locale per handshake e discovery in sola lettura.</summary>
internal static class BridgeProtocol
{
   internal const byte Version = 1;

   /// <summary>Scrive una sfida di 28 bit in quattro byte MIDI dal più al meno significativo.</summary>
   internal static byte[] Hello(int challenge) =>
      [0xf0, 0x7d, 67, 77, 80, 1, (byte)((challenge >> 21) & 127), (byte)((challenge >> 14) & 127),
         (byte)((challenge >> 7) & 127), (byte)(challenge & 127), Version, 0xf7];

   /// <summary>Restituisce solo risposte integre che riportano la sfida della richiesta fornita.</summary>
   internal static BridgeReply? Decode(ReadOnlySpan<byte> data, ReadOnlySpan<byte> hello)
   {
      if (data.Length < 18 || data.Length > 114 || hello.Length != 12 || data[5] != 2 ||
         !data[..5].SequenceEqual(hello[..5]) || !data.Slice(6, 4).SequenceEqual(hello.Slice(6, 4)) ||
         data[^1] != 0xf7 || data[1..^1].ContainsAnyInRange((byte)128, byte.MaxValue))
         return null;
      var fields = data[15..^1];
      if (!ReadText(ref fields, out var host) || !ReadText(ref fields, out var hostVersion) || !fields.IsEmpty)
         return null;
      return new(data[10], $"{data[11]}.{data[12]}.{data[13]}", data[14], host, hostVersion);
   }

   private static bool ReadText(ref ReadOnlySpan<byte> fields, out string value)
   {
      value = "";
      if (fields.IsEmpty || fields[0] > 48 || fields.Length <= fields[0]) return false;
      var bytes = fields.Slice(1, fields[0]);
      if (bytes.ContainsAnyExceptInRange((byte)32, (byte)126)) return false;
      value = Encoding.ASCII.GetString(bytes);
      fields = fields[(bytes.Length + 1)..];
      return true;
   }
}
