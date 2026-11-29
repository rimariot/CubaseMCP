// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Scambia una sonda SysEx sulle porte WinMM dedicate al bridge.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Native;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Risoluzione delle porte per nome e scambio bidirezionale di un singolo frame.</summary>
internal sealed class WinMmBridgeTransport(IMidiDeviceCatalog catalog) : IBridgeTransport
{
   /// <inheritdoc/>
   public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) =>
      Exchange<BridgeReply>(hello, timeout, token, BridgeProtocol.Decode);

   /// <inheritdoc/>
   public JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token) =>
      Exchange<JsonObject>(request, timeout, token, ProjectProtocol.Decode);

   private delegate T? Decoder<T>(ReadOnlySpan<byte> frame, ReadOnlySpan<byte> request) where T : class;

   private T? Exchange<T>(byte[] request, TimeSpan timeout, CancellationToken token, Decoder<T> decode) where T : class
   {
      var ports = catalog.Scan(token);
      uint receiveId = Find(ports.Inputs, BridgeProbe.FromCubase);
      uint sendId = Find(ports.Outputs, BridgeProbe.ToCubase);
      using var input = new Port(input: true);
      using var output = new Port(input: false);
      input.Open(receiveId, BridgeProbe.FromCubase);
      output.Open(sendId, BridgeProbe.ToCubase);
      input.QueueInput();
      Check(WinMm.MidiInStart(input.Handle), "midiInStart");
      token.ThrowIfCancellationRequested();
      output.Send(request);
      long start = Stopwatch.GetTimestamp();
      while (Stopwatch.GetElapsedTime(start) < timeout)
      {
         token.ThrowIfCancellationRequested();
         if (input.Done)
         {
            var response = decode(input.Received, request);
            if (response is not null) return response;
            input.QueueInput();
         }
         token.WaitHandle.WaitOne(10);
      }
      return null;
   }

   /// <summary>Risolve un nome WinMM univoco nella direzione richiesta.</summary>
   internal static uint Find(JsonArray devices, string name)
   {
      uint? found = null;
      foreach (var device in devices)
      {
         if ((string?)device?["name"] != name) continue;
         if (found.HasValue) throw new BridgeException("ambiguous_port", name);
         found = (uint)device!["id"]!;
      }
      return found ?? throw new BridgeException("missing_port", name);
   }

   /// <summary>Converte un codice MMRESULT in un errore di trasporto.</summary>
   internal static void Check(uint result, string operation)
   {
      if (result != 0) throw new BridgeException("midi_error", $"{operation}: MMRESULT {result}");
   }

   /// <summary>Possiede un handle WinMM e un buffer stabile fino alla restituzione dal driver.</summary>
   private sealed unsafe class Port(bool input) : IDisposable
   {
      private const int Capacity = ProjectProtocol.Capacity;
      private WinMm.MidiHeader* header;
      private nint handle;
      private bool prepared, queued;
      private static uint Size => (uint)sizeof(WinMm.MidiHeader);
      internal nint Handle => handle;
      internal bool Done => (Volatile.Read(ref header->Flags) & 1) != 0;
      internal ReadOnlySpan<byte> Received => header->Recorded <= Capacity
         ? new ReadOnlySpan<byte>(header->Data, (int)header->Recorded) : [];

      /// <summary>Apre la porta e controlla il nome associato all’handle prima di inviare dati.</summary>
      internal void Open(uint id, string expectedName)
      {
         uint result = input ? WinMm.MidiInOpen(out var opened, id, 0, 0, 0) : WinMm.MidiOutOpen(out opened, id, 0, 0, 0);
         Check(result, input ? "midiInOpen" : "midiOutOpen");
         handle = opened;
         // L’indice può cambiare tra enumerazione e apertura. Verificare il nome sull’handle.
         string name;
         if (input)
         {
            Check(WinMm.GetInputCaps((nuint)handle, out var caps, (uint)sizeof(WinMm.InputCaps)), "midiInGetDevCapsW");
            name = WinMmDeviceCatalog.ReadName(caps.Name);
         }
         else
         {
            Check(WinMm.GetOutputCaps((nuint)handle, out var caps, (uint)sizeof(WinMm.OutputCaps)), "midiOutGetDevCapsW");
            name = WinMmDeviceCatalog.ReadName(caps.Name);
         }
         if (name != expectedName) throw new BridgeException("port_changed", expectedName);
         header = (WinMm.MidiHeader*)NativeMemory.AllocZeroed(Size + Capacity);
         header->Data = (byte*)(header + 1);
      }

      private void Prepare(uint length)
      {
         header->Length = length;
         Check(input ? WinMm.MidiInPrepareHeader(handle, header, Size) : WinMm.MidiOutPrepareHeader(handle, header, Size),
            input ? "midiInPrepareHeader" : "midiOutPrepareHeader");
         prepared = true;
      }

      /// <summary>Consegna al driver il buffer di ricezione preparato.</summary>
      internal void QueueInput()
      {
         if (!prepared) Prepare(Capacity);
         header->Recorded = 0;
         Check(WinMm.MidiInAddBuffer(handle, header, Size), "midiInAddBuffer");
         queued = true;
      }

      /// <summary>Copia il messaggio nel buffer nativo prima dell’invio asincrono.</summary>
      internal void Send(ReadOnlySpan<byte> bytes)
      {
         bytes.CopyTo(new Span<byte>(header->Data, Capacity));
         Prepare((uint)bytes.Length);
         Check(WinMm.MidiOutLongMsg(handle, header, Size), "midiOutLongMsg");
         queued = true;
      }

      /// <summary>Recupera i buffer in transito e rilascia le risorse di questa porta.</summary>
      public void Dispose()
      {
         if (handle == 0) return;
         uint reset = queued && !Done ? (input ? WinMm.MidiInReset(handle) : WinMm.MidiOutReset(handle)) : 0;
         uint unprepare = prepared ? (input ? WinMm.MidiInUnprepareHeader(handle, header, Size)
            : WinMm.MidiOutUnprepareHeader(handle, header, Size)) : 0;
         uint close = input ? WinMm.MidiInClose(handle) : WinMm.MidiOutClose(handle);
         // Se il driver trattiene il buffer dopo un guasto, il processo non può liberarlo in sicurezza.
         if (unprepare == 0 || close == 0) NativeMemory.Free(header);
         handle = 0;
         Check(reset, "reset control port");
         Check(unprepare, "unprepare control buffer");
         Check(close, "close control port");
      }
   }
}
