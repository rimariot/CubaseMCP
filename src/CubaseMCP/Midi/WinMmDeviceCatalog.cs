// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Raccoglie le porte MIDI leggibili e gli errori restituiti da WinMM.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Native;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Fornisce un inventario puntuale degli ingressi e delle uscite MIDI.</summary>
internal interface IMidiDeviceCatalog
{
   /// <summary>Enumera le periferiche e conserva gli errori relativi ai singoli indici.</summary>
   /// <param name="cancellation">Token osservato tra le interrogazioni al driver.</param>
   /// <returns>Porte leggibili ed eventuali errori della scansione.</returns>
   /// <exception cref="OperationCanceledException">La scansione è stata annullata.</exception>
   MidiInventory Scan(CancellationToken cancellation);
}

/// <summary>Contiene i risultati di una singola enumerazione, inclusi quelli parziali.</summary>
/// <param name="Inputs">Porte di ingresso leggibili.</param>
/// <param name="Outputs">Porte di uscita leggibili.</param>
/// <param name="Errors">Errori WinMM con direzione, indice e codice MMRESULT.</param>
internal sealed record MidiInventory(JsonArray Inputs, JsonArray Outputs, JsonArray Errors)
{
   /// <summary>Inserisce i tre elenchi della scansione nel payload JSON di WinMM.</summary>
   internal JsonObject ToJson() => new()
   {
      ["backend"] = "winmm", ["inputs"] = Inputs, ["outputs"] = Outputs, ["errors"] = Errors
   };
}

/// <summary>Interroga le capacità delle porte WinMM senza aprire dispositivi MIDI.</summary>
internal sealed class WinMmDeviceCatalog : IMidiDeviceCatalog
{
   /// <inheritdoc/>
   public MidiInventory Scan(CancellationToken cancellation)
   {
      var inventory = new MidiInventory([], [], []);
      cancellation.ThrowIfCancellationRequested();
      uint inputs = WinMm.CountInputs();
      for (uint index = 0; index < inputs; index++)
      {
         cancellation.ThrowIfCancellationRequested();
         uint code = WinMm.GetInputCaps(index, out var caps, (uint)Unsafe.SizeOf<WinMm.InputCaps>());
         Add(inventory, inventory.Inputs, "input", index, code, caps.Name);
      }
      cancellation.ThrowIfCancellationRequested();
      uint outputs = WinMm.CountOutputs();
      for (uint index = 0; index < outputs; index++)
      {
         cancellation.ThrowIfCancellationRequested();
         uint code = WinMm.GetOutputCaps(index, out var caps, (uint)Unsafe.SizeOf<WinMm.OutputCaps>());
         Add(inventory, inventory.Outputs, "output", index, code, caps.Name);
      }
      return inventory;
   }

   private static void Add(MidiInventory inventory, JsonArray devices, string direction,
      uint index, uint code, ReadOnlySpan<ushort> name)
   {
      if (code != 0)
      {
         JsonNode error = new JsonObject { ["direction"] = direction, ["id"] = index, ["mmResult"] = code };
         inventory.Errors.Add(error);
         return;
      }
      JsonNode device = new JsonObject { ["id"] = index, ["name"] = ReadName(name) };
      devices.Add(device);
   }

   /// <summary>Decodifica un nome WinMM Unicode, limitato alla capacità di szPname.</summary>
   internal static string ReadName(ReadOnlySpan<ushort> name)
   {
      var chars = MemoryMarshal.Cast<ushort, char>(name);
      int terminator = chars.IndexOf('\0');
      return (terminator < 0 ? chars : chars[..terminator]).ToString();
   }
}
