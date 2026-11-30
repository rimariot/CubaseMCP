// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-30
// Invia le note sulle porte musicali e acquisisce messaggi brevi dalla sola uscita di Cubase.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Native;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static CubaseMCP.Midi.WinMmBridgeTransport;

namespace CubaseMCP.Midi;

/// <summary>Messaggio breve con timestamp del driver in millisecondi da midiInStart.</summary>
internal readonly record struct TimedMessage(uint Message, uint Milliseconds);

/// <summary>Tiene traccia dei tasti per cui il driver deve ancora ricevere un Note Off.</summary>
internal sealed class ActiveNotes(Func<int, uint, uint> write)
{
   private readonly HashSet<(int Channel, int Pitch)> held = [];

   /// <summary>Registra ogni attacco prima di trasmetterlo e rimuove il tasto dopo un rilascio riuscito.</summary>
   internal void Send(int channel, int pitch, int velocity)
   {
      var key = (channel, pitch);
      if (velocity > 0) held.Add(key);
      Check(write(channel, Pack(channel, pitch, velocity)), "midiOutShortMsg");
      if (velocity == 0) held.Remove(key);
   }

   /// <summary>Invia un rilascio per ogni tasto ancora attivo, anche se un altro rilascio fallisce.</summary>
   internal uint Release()
   {
      uint error = 0;
      foreach (var key in held) error |= write(key.Channel, Pack(key.Channel, key.Pitch, 0));
      held.Clear();
      return error;
   }

   private static uint Pack(int channel, int pitch, int velocity) =>
      (uint)((velocity > 0 ? 0x90 : 0x80) | (channel - 1) | (pitch << 8) | (velocity << 16));
}

/// <summary>Possiede le porte dedicate di una presa oppure la porta di ritorno di una riproduzione.</summary>
internal sealed class NotePorts : IDisposable
{
   /// <summary>Nome dell’ingresso dedicato alla riproduzione della DAW.</summary>
   internal const string Playback = "CubaseMCP Playback";
   private readonly Dictionary<int, nint> outputs = [];
   private readonly ActiveNotes active;
   private readonly TimedMessage[] capture = new TimedMessage[16384];
   private readonly object sync = new();
   private int count;
   private bool overflow;
   private bool includeExpression;
   private nint input;
   private GCHandle receiver;
   /// <summary>Istante monotono di avvio della ricezione, origine dei timestamp WinMM.</summary>
   internal long CaptureStart { get; private set; }

   private NotePorts() => active = new((channel, message) => WinMm.MidiOutShortMsg(outputs[channel], message));

   /// <summary>Apre gli endpoint necessari prima di muovere il trasporto; un’apertura parziale viene annullata.</summary>
   internal static NotePorts Open(MidiInventory inventory, int[] channels, bool record, bool includeExpression = false)
   {
      var ports = new NotePorts { includeExpression = includeExpression };
      try
      {
         if (record)
         {
            foreach (int channel in channels)
            {
               string name = $"CubaseMCP Notes {channel}";
               Check(WinMm.MidiOutOpen(out var handle, Find(inventory.Outputs, name), 0, 0, 0), "open " + name);
               ports.outputs.Add(channel, handle);
               Check(WinMm.GetOutputCaps((nuint)handle, out var caps, (uint)Unsafe.SizeOf<WinMm.OutputCaps>()), "output caps");
               if (WinMmDeviceCatalog.ReadName(caps.Name) != name) throw new BridgeException("port_changed", name);
            }
         }
         else ports.OpenCapture(Find(inventory.Inputs, Playback));
         return ports;
      }
      catch { ports.Dispose(); throw; }
   }

   private unsafe void OpenCapture(uint id)
   {
      receiver = GCHandle.Alloc(this);
      delegate* unmanaged[Stdcall]<nint, uint, nuint, nuint, nuint, void> callback = &Receive;
      Check(WinMm.MidiInOpen(out input, id, (nuint)callback, (nuint)GCHandle.ToIntPtr(receiver), 0x30000), "open " + Playback);
      Check(WinMm.GetInputCaps((nuint)input, out var caps, (uint)Unsafe.SizeOf<WinMm.InputCaps>()), "input caps");
      if (WinMmDeviceCatalog.ReadName(caps.Name) != Playback) throw new BridgeException("port_changed", Playback);
      CaptureStart = Stopwatch.GetTimestamp();
      Check(WinMm.MidiInStart(input), "midiInStart playback");
   }

   [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
   private static void Receive(nint handle, uint kind, nuint instance, nuint data, nuint milliseconds)
   {
      if (kind is not (0x3C3 or 0x3C5 or 0x3CC)) return;
      var owner = (NotePorts)GCHandle.FromIntPtr((nint)instance).Target!;
      lock (owner.sync)
      {
         if (kind != 0x3C3) { owner.overflow = true; return; }
         var status = data & 0xF0;
         bool expression = status == 0xE0 || (status == 0xB0 && ((data >> 8) & 127) == 1);
         if (status is not (0x80 or 0x90) && !(owner.includeExpression && expression)) return;
         if (owner.count == owner.capture.Length) owner.overflow = true;
         else owner.capture[owner.count++] = new((uint)data, (uint)milliseconds);
      }
   }

   /// <summary>Acquisisce una copia consistente degli eventi realmente ricevuti dal driver.</summary>
   internal TimedMessage[] Snapshot()
   {
      lock (sync)
      {
         if (overflow) throw new BridgeException("capture_incomplete", Playback);
         return capture[..count];
      }
   }

   /// <summary>Trasmette il messaggio e conserva le note da rilasciare anche in caso di interruzione.</summary>
   internal void Send(int channel, int pitch, int velocity) => active.Send(channel, pitch, velocity);

   /// <summary>Rilascia tutti i tasti attivi prima di chiudere le porte e liberare il callback.</summary>
   public void Dispose()
   {
      uint error = active.Release();
      foreach (var handle in outputs.Values)
      {
         if (error != 0) error |= WinMm.MidiOutReset(handle);
         error |= WinMm.MidiOutClose(handle);
      }
      outputs.Clear();
      if (input != 0)
      {
         error |= WinMm.MidiInReset(input);
         uint closed = WinMm.MidiInClose(input);
         if (closed == 0) input = 0;
         error |= closed;
      }
      if (input == 0 && receiver.IsAllocated) receiver.Free();
      Check(error, "release MIDI note ports");
   }
}
