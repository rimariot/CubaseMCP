// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Definisce le firme WinMM e il layout packed di MIDIHDR per Windows x64.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace CubaseMCP.Native;

internal static unsafe partial class WinMm
{
   /// <summary>Campi DWORD_PTR riservati al driver nel layout MIDIHDR.</summary>
   [InlineArray(8)]
   internal struct ReservedWords { private nuint first; }

   /// <summary>Layout di MIDIHDR del Windows SDK, con packing a un byte.</summary>
   [StructLayout(LayoutKind.Sequential, Pack = 1)]
   internal struct MidiHeader
   {
      internal byte* Data;
      internal uint Length, Recorded;
      internal nuint User;
      internal uint Flags;
      internal nint Next;
      internal nuint Reserved;
      internal uint Offset;
      internal ReservedWords Tail;
   }

   /// <summary>Apre una porta MIDI in ingresso.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInOpen")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInOpen(out nint handle, uint index, nuint callback, nuint instance, uint flags);

   /// <summary>Apre una porta MIDI in uscita.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutOpen")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutOpen(out nint handle, uint index, nuint callback, nuint instance, uint flags);

   /// <summary>Invia un singolo messaggio MIDI corto sulla porta musicale.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutShortMsg")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutShortMsg(nint handle, uint message);

   /// <summary>Prepara l’intestazione del buffer di ricezione SysEx.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInPrepareHeader")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInPrepareHeader(nint handle, MidiHeader* header, uint size);

   /// <summary>Rilascia l’intestazione del buffer di ricezione restituito dal driver.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInUnprepareHeader")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInUnprepareHeader(nint handle, MidiHeader* header, uint size);

   /// <summary>Prepara l’intestazione del buffer di trasmissione SysEx.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutPrepareHeader")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutPrepareHeader(nint handle, MidiHeader* header, uint size);

   /// <summary>Rilascia l’intestazione del buffer di trasmissione restituito dal driver.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutUnprepareHeader")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutUnprepareHeader(nint handle, MidiHeader* header, uint size);

   /// <summary>Accoda un buffer preparato per ricevere messaggi SysEx.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInAddBuffer")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInAddBuffer(nint handle, MidiHeader* header, uint size);

   /// <summary>Accoda un messaggio SysEx sul dispositivo di uscita.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutLongMsg")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutLongMsg(nint handle, MidiHeader* header, uint size);

   /// <summary>Avvia la ricezione sulla porta aperta.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInStart")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInStart(nint handle);

   /// <summary>Ferma la ricezione e richiede la restituzione dei buffer in ingresso.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInReset")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInReset(nint handle);

   /// <summary>Interrompe i messaggi pendenti e restituisce i buffer in uscita.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutReset")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutReset(nint handle);

   /// <summary>Chiude la porta di ingresso.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiInClose")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiInClose(nint handle);

   /// <summary>Chiude la porta di uscita.</summary>
   [LibraryImport("winmm.dll", EntryPoint = "midiOutClose")]
   [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
   internal static partial uint MidiOutClose(nint handle);
}
