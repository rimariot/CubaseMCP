// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Osserva il playback avviato in Artist e controlla la continuità del clock prima di confrontare le note.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Diagnostics;
using System.Text.Json.Nodes;
using CubaseMCP.Cubase;

namespace CubaseMCP.Midi;

internal sealed partial class ComposerSession
{
   private JsonObject CapturePlayback(string context, int bar, JsonArray ids, Composition score, CancellationToken token)
   {
      JsonObject Read(string name) => Observed(Call(name, new(), token), context);
      void CheckRoutes()
      {
         var bank = Read("midi_record_targets");
         if (!RoutesMatch(bank, ids, score.Channels, false) ||
            bank["tracks"]!.AsArray().Any(t => (bool?)t?["armed"] != false))
            throw new BridgeException("check_track_ids_routing_and_record_enable", "A complete, disarmed playback bank is required.");
      }

      var state = Read("transport_state");
      if ((bool?)state["stopped"] != true || (bool?)state["playing"] != false || (bool?)state["cycle"] != false ||
         (bool?)state["recording"] != false) return Failure("stopped_transport_and_cycle_off_required");
      int first = (bar - 1) * Composition.Bar;
      if ((double?)state["bpm"] is not double bpm || bpm is < 20 or > 360 ||
         !TryTicks((string?)state["cursor"]?["time"], out int initial) || initial < first - Composition.Bar || initial >= first)
         return Failure("position_in_pre_roll_required");
      string? format = (string?)state["cursor"]?["format"];
      if (string.IsNullOrEmpty(format)) return Failure("clock_unavailable");
      CheckRoutes();
      using var ports = NotePorts.Open(catalog.Scan(token), score.Channels, record: false);
      long timeout = At(Stopwatch.GetTimestamp(), 45000);
      var clock = new PlaybackClock(first, bpm);
      double duration = score.Bars * Composition.Bar * clock.MsPerTick;
      bool running = false;
      while (true)
      {
         token.ThrowIfCancellationRequested();
         CheckRoutes();
         state = Read("transport_state");
         long now = Stopwatch.GetTimestamp();
         double elapsed = Stopwatch.GetElapsedTime(ports.CaptureStart, now).TotalMilliseconds;
         JsonObject Interrupted(string reason) => new() { ["status"] = "failed", ["reason"] = reason,
            ["context"] = context, ["observed"] = state.DeepClone(), ["preRollSamples"] = clock.PreRollSamples };
         if ((bool?)state["recording"] != false || (bool?)state["cycle"] != false ||
            (double?)state["bpm"] != bpm || (string?)state["cursor"]?["format"] != format ||
            !TryTicks((string?)state["cursor"]?["time"], out int tick)) return Interrupted("transport_changed");
         if ((bool?)state["playing"] == true && (bool?)state["stopped"] == false)
         {
            running = true;
            long age = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - ((long?)state["cursorSampleMs"] ?? 0);
            // Il callback di posizione può ancora contenere l'ultimo campione a trasporto fermo.
            if (tick != initial || clock.Samples > 0)
            {
               string? error = clock.Observe(tick, age, elapsed);
               if (error is not null) return Interrupted(error);
            }
            if (clock.Samples >= 2 && tick >= first + score.Bars * Composition.Bar &&
               elapsed >= clock.OriginMs + duration + clock.ToleranceMs)
            {
               var messages = ports.Snapshot().Where(m => m.Milliseconds >= clock.OriginMs - clock.ToleranceMs &&
                  m.Milliseconds <= clock.OriginMs + duration + clock.ToleranceMs).ToArray();
               var result = NoteReadback.Compare(score, messages, -clock.OriginMs, bpm);
               result["context"] = context;
               result["startBar"] = bar;
               result["bpm"] = bpm;
               result["preRollSamples"] = clock.PreRollSamples;
               result["transportControl"] = "operator";
               return result;
            }
         }
         // All'avvio Play e Stop arrivano in callback separati. La posizione ancora ferma
         // non vale come campione del pre-roll, anche se il primo flag è già cambiato.
         else if (running || tick != initial || state["stopped"] is null || state["playing"] is null)
            return Interrupted("transport_changed");
         if (clock.Samples < 2 && now >= timeout) return Failure(running ? "clock_unavailable" : "playback_start_timeout");
         token.WaitHandle.WaitOne(45);
      }
   }
}

/// <summary>Stima l'origine in millisecondi sul clock di acquisizione usando posizioni indipendenti del pre-roll.</summary>
internal sealed class PlaybackClock(int firstTick, double bpm)
{
   internal double MsPerTick { get; } = 60000 / (bpm * Composition.Quarter);
   internal double ToleranceMs => Math.Min(60, Composition.Step * MsPerTick / 2);
   internal double OriginMs { get; private set; }
   internal int Samples { get; private set; }
   internal int PreRollSamples { get; private set; }
   private int lastTick = -1;

   /// <summary>Scarta campioni vecchi, salti di posizione e partenze prive di due riscontri nel pre-roll.</summary>
   internal string? Observe(int tick, long ageMs, double elapsedMs)
   {
      if (ageMs is < 0 or >= 350 || tick < lastTick || tick < firstTick - Composition.Bar) return "clock_discontinuity";
      if (Samples < 2 && tick >= firstTick) return "pre_roll_unverified";
      double origin = elapsedMs - ageMs + (firstTick - tick) * MsPerTick;
      if (Samples > 0 && Math.Abs(origin - OriginMs) > ToleranceMs) return "clock_discontinuity";
      if (tick == lastTick) return null;
      if (tick < firstTick) PreRollSamples++;
      if (Samples == 0) OriginMs = origin;
      if (Samples == 1) OriginMs = (OriginMs + origin) / 2;
      lastTick = tick;
      Samples++;
      return null;
   }
}
