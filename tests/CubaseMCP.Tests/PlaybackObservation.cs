// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Rileva sul ritorno di Artist note, modulazione e pitch bend senza convertire il tempo in misure.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Diagnostics;
using CubaseMCP.Midi;

namespace CubaseMCP.Tests;

/// <summary>Osserva la riproduzione sulla porta musicale senza muovere il trasporto o aprire uscite.</summary>
internal static class PlaybackObservation
{
   /// <summary>Attende il primo attacco per un minuto e raccoglie i successivi dodici secondi sul clock del driver.</summary>
   internal static async Task Run()
   {
      using var ports = NotePorts.Open(new WinMmDeviceCatalog().Scan(default), [], record: false, includeExpression: true);
      Console.WriteLine("READY CubaseMCP Playback");
      var waiting = Stopwatch.StartNew();
      while (!ports.Snapshot().Any(m => (m.Message & 0xF0) == 0x90 && (m.Message >> 16 & 127) > 0))
      {
         if (waiting.Elapsed > TimeSpan.FromMinutes(1)) throw new TimeoutException("No note onset on CubaseMCP Playback.");
         await Task.Delay(50);
      }
      await Task.Delay(TimeSpan.FromSeconds(12));
      Console.WriteLine("driverMs,channel,status,data1,data2");
      foreach (var m in ports.Snapshot())
         Console.WriteLine($"{m.Milliseconds},{1 + (m.Message & 15)},{m.Message & 240:X2},{(m.Message >> 8) & 127},{(m.Message >> 16) & 127}");
   }
}
