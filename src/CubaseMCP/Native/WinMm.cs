// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Dichiara funzioni e strutture native di WinMM per l’inventario MIDI.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CubaseMCP.Native;

/// <summary>Dichiara il sottoinsieme dell’ABI WinMM necessario per leggere le capacità delle porte MIDI.</summary>
internal static partial class WinMm
{
   /// <summary>Memorizza il nome WinMM in 32 unità di codice UTF-16, terminatore incluso.</summary>
   [InlineArray(32)]
   internal struct ProductName
   {
      private ushort first;
   }

   /// <summary>Layout nativo MIDIINCAPSW con identificativi del driver, nome Unicode e flag.</summary>
   [StructLayout(LayoutKind.Sequential)]
   internal struct InputCaps
   {
      public ushort ManufacturerId, ProductId;
      public uint DriverVersion;
      public ProductName Name;
      public uint Support;
   }

   /// <summary>Layout nativo MIDIOUTCAPSW con tecnologia, polifonia, canali e flag del driver.</summary>
   [StructLayout(LayoutKind.Sequential)]
   internal struct OutputCaps
   {
      public ushort ManufacturerId, ProductId;
      public uint DriverVersion;
      public ProductName Name;
      public ushort Technology, Voices, Notes, ChannelMask;
      public uint Support;
   }

   /// <summary>Restituisce il numero di ingressi MIDI esposti da WinMM.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInGetNumDevs")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint CountInputs();

   /// <summary>Restituisce il numero di uscite MIDI esposte da WinMM.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutGetNumDevs")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint CountOutputs();

   /// <summary>Legge le capacità Unicode di un ingresso MIDI.</summary>
   /// <param name="index">Indice dell’ingresso nella scansione corrente.</param>
   /// <param name="caps">Struttura compilata dal driver in caso di successo.</param>
   /// <param name="size">Dimensione in byte della struttura di destinazione.</param>
   /// <returns>Codice MMRESULT, zero in caso di successo.</returns>
   [LibraryImport("winmm.dll", EntryPoint = "midiInGetDevCapsW")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint GetInputCaps(nuint index, out InputCaps caps, uint size);

   /// <summary>Legge le capacità Unicode di un’uscita MIDI.</summary>
   /// <param name="index">Indice dell’uscita nella scansione corrente.</param>
   /// <param name="caps">Struttura compilata dal driver in caso di successo.</param>
   /// <param name="size">Dimensione in byte della struttura di destinazione.</param>
   /// <returns>Codice MMRESULT, zero in caso di successo.</returns>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutGetDevCapsW")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint GetOutputCaps(nuint index, out OutputCaps caps, uint size);
}
