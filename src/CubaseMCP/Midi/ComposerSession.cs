// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-04
// Coordina clock musicale, trasporto di Cubase, emissione e rilettura indipendente delle parti.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Esegue una singola registrazione o riproduzione con porta di ritorno indipendente.</summary>
internal sealed partial class ComposerSession(IMidiDeviceCatalog catalog, BridgeProbe bridge)
{
   /// <summary>Nomi pubblicati per anteprima, registrazione e riproduzione delle parti.</summary>
   internal const string Preview = "midi_compose", Record = "midi_record_composition", Readback = "midi_readback";
   /// <summary>Cattura le note mentre il musicista controlla il trasporto.</summary>
   internal const string Passive = "midi_capture_playback";
   /// <summary>Elenco dei comandi gestiti dal sequencer.</summary>
   internal static readonly string[] Names = [Preview, Record, Readback];

   /// <summary>Usa lo spartito compilato dal documento di collaudo oppure compila la richiesta MCP e riserva il trasporto.</summary>
   internal JsonObject Run(string name, JsonObject args, CancellationToken token, Composition? preparedScore = null, double? expectedBpm = null)
   {
      try
      {
         var score = preparedScore ?? Composition.Compile(args["score"], ComposerSchema.ScaleNames);
         if (name == Preview)
            return Composition.Only(args, "score") ? score.Preview() : Failure("invalid_arguments");
         bool record = name == Record;
         if (!Composition.Only(args, "context", "startBar", "score", "targets", "confirmed") || (!record && args.ContainsKey("confirmed")))
            return Failure("invalid_arguments");
         if (record && (args["confirmed"] is not JsonValue confirm || !confirm.TryGetValue<bool>(out var yes) || !yes))
            return Failure("confirmation_required");
         int bar = Composition.Int(args["startBar"], 2, 9999, "startBar");
         string context = Composition.Str(args, "context");
         if (string.IsNullOrWhiteSpace(context) || context.Length > 128) throw Composition.Invalid("context");
         if (args["targets"] is not JsonArray ids || ids.Count != score.Channels.Length ||
            ids.Any(n => n is not JsonValue v || !v.TryGetValue<string>(out var s) || string.IsNullOrWhiteSpace(s) || s.Length > 64) ||
            ids.Select(n => (string)n!).Distinct(StringComparer.Ordinal).Count() != ids.Count) return Failure("invalid_targets");
         using var lease = new Mutex(false, @"Local\CubaseMCP-Composer");
         try { if (!lease.WaitOne(0)) return Failure("composer_busy"); }
         catch (AbandonedMutexException) { /* La successiva verifica del trasporto precede qualsiasi invio. */ }
         try { return name == Passive ? CapturePlayback(context, bar, ids, score, token) : Execute(context, bar, ids, score, record, token, expectedBpm); }
         finally { lease.ReleaseMutex(); }
      }
      catch (ArgumentException ex) { return new() { ["status"] = "failed", ["reason"] = "invalid_arguments", ["detail"] = ex.Message }; }
      catch (BridgeException ex) { return new() { ["status"] = "failed", ["reason"] = ex.State, ["detail"] = ex.Message }; }
   }

   private static JsonObject Failure(string reason) => new() { ["status"] = "failed", ["reason"] = reason };

   private JsonObject Call(string name, JsonObject args, CancellationToken token) =>
      bridge.Execute(ProjectTool.All.Single(t => t.Name == name), args, token);

   private static JsonObject Observed(JsonObject reply, string context)
   {
      if ((string?)reply["status"] != "verified" || (string?)reply["context"] != context || reply["observed"] is not JsonObject state)
         throw new BridgeException((string?)reply["reason"] ?? "context_changed", reply.ToJsonString());
      return state;
   }

   private JsonObject Execute(string context, int bar, JsonArray ids, Composition score, bool record, CancellationToken token, double? expectedBpm)
   {
      var state = Observed(Call("transport_state", new(), token), context);
      if ((bool?)state["stopped"] != true || (bool?)state["recording"] != false || (bool?)state["cycle"] != false)
         return Failure("stopped_transport_and_cycle_off_required");
      if ((double?)state["bpm"] is not double bpm || bpm is < 20 or > 360 ||
         state["cursor"]?["format"] is not JsonValue fmt || !fmt.TryGetValue<string>(out var format) ||
         !TryTicks((string?)state["cursor"]?["time"], out _)) return Failure("bars_beats_and_fixed_tempo_required");
      if (expectedBpm.HasValue && bpm != expectedBpm.Value) return Failure("score_tempo_mismatch");
      var bank = Observed(Call("midi_record_targets", new(), token), context);
      if (!RoutesMatch(bank, ids, score.Channels, record)) return Failure("check_track_ids_routing_and_record_enable");
      var ports = NotePorts.Open(catalog.Scan(token), score.Channels, record);
      string from = $"{bar - 1}.1.1.0";
      JsonObject result = Failure("transport_not_started");
      bool stop = false;
      try
      {
         Observed(Call("project_locate", new() { ["context"] = context, ["target"] = "cursor", ["time"] = from, ["format"] = format }, token), context);
         token.ThrowIfCancellationRequested();
         stop = true;
         var started = record ? bridge.Execute(ProjectTool.BeginTake, new() { ["context"] = context, ["confirmed"] = true,
            ["targets"] = ids.DeepClone(), ["channels"] = new JsonArray(score.Channels.Select(c => (JsonNode?)c).ToArray()),
            ["time"] = from, ["format"] = format, ["bpm"] = bpm }, token) :
            Call("transport_play", new() { ["context"] = context }, token);
         if ((string?)started["status"] == "failed") stop = false;
         var running = Observed(started, context);
         double msPerTick = 60000 / (bpm * Composition.Quarter);
         long start = Anchor(context, running, bar, bpm, record, token);
         using var watch = CancellationTokenSource.CreateLinkedTokenSource(token);
         var monitor = Task.Run(() => MonitorTransport(context, record, bpm, watch));
         try
         {
            if (record)
            {
               double late = Play(score, start, msPerTick, ports.Send, watch.Token);
               result = new() { ["status"] = "sent", ["sentNotes"] = score.Notes.Length, ["maxDispatchLateMs"] = Math.Round(late, 2) };
            }
            WaitUntil(At(start, score.Bars * Composition.Bar * msPerTick + (record ? 60 : 180)), watch.Token);
            if (!record) result = NoteReadback.Compare(score, ports.Snapshot(), Stopwatch.GetElapsedTime(start, ports.CaptureStart).TotalMilliseconds, bpm);
         }
         catch (OperationCanceledException) when (!token.IsCancellationRequested)
         {
            result = new() { ["status"] = record ? "unknown" : "failed", ["reason"] = "transport_changed" };
         }
         finally { watch.Cancel(); monitor.GetAwaiter().GetResult(); }
      }
      catch (BridgeException ex) { result = new() { ["status"] = stop ? "unknown" : "failed", ["reason"] = ex.State, ["detail"] = ex.Message }; }
      finally
      {
         // Rilasciare le note prima di attendere un eventuale timeout di Stop.
         try { ports.Dispose(); }
         catch (BridgeException ex) { result = new() { ["status"] = "unknown", ["reason"] = ex.State, ["detail"] = ex.Message }; }
         finally
         {
            if (stop)
            {
               var stopped = Call("transport_stop", new() { ["context"] = context }, CancellationToken.None);
               result["transportStopped"] = (string?)stopped["status"] == "verified";
               if ((bool?)result["transportStopped"] != true) { result["status"] = "unknown"; result["reason"] = "stop_unverified"; }
            }
         }
      }
      result["context"] = context;
      result["startBar"] = bar;
      result["bpm"] = bpm;
      return result;
   }

   /// <summary>Verifica identità, porte dedicate e assenza di altre sorgenti MIDI sulla porta di ritorno.</summary>
   internal static bool RoutesMatch(JsonObject bank, JsonArray ids, int[] channels, bool record)
   {
      if ((bool?)bank["complete"] != true || bank["tracks"] is not JsonArray tracks) return false;
      var targets = ids.Select(n => (string)n!).ToArray();
      for (int i = 0; i < targets.Length; i++)
      {
         var track = tracks.FirstOrDefault(t => (string?)t?["channelId"] == targets[i]);
         if (!HasComposerRoute(track, channels[i]) || (bool?)track!["armed"] != record || (!record && (bool?)track["monitor"] != false)) return false;
      }
      return OtherTracksIsolated(tracks, targets, record);
   }

   /// <summary>Controlla che altre tracce non possano contaminare la presa o il ritorno dedicato.</summary>
   internal static bool OtherTracksIsolated(JsonArray tracks, string[] targets, bool record) =>
      tracks.All(t => targets.Contains((string?)t?["channelId"]) ||
         ((!record || (bool?)t?["armed"] == false) && ((bool?)t?["midi"] == false ||
            ((string?)t?["routing"]?["output"] is { Length: > 0 } other && other != NotePorts.Playback))));

   /// <summary>Confronta ingresso dedicato, uscita di ritorno e canale effettivamente riletti sulla traccia MIDI.</summary>
   internal static bool HasComposerRoute(JsonNode? track, int channel) =>
      (bool?)track?["midi"] == true && (string?)track["routing"]?["input"] == $"CubaseMCP Notes {channel}" &&
      (string?)track["routing"]?["output"] == NotePorts.Playback && (string?)track["routing"]?["channel"] == channel.ToString();

   private long Anchor(string context, JsonObject state, int bar, double bpm, bool record, CancellationToken token)
   {
      long limit = At(Stopwatch.GetTimestamp(), 2200);
      int first = (bar - 1) * Composition.Bar;
      while (Stopwatch.GetTimestamp() < limit)
      {
         if (!Running(state, record, bpm)) throw new BridgeException("transport_changed", "Playback or tempo changed during pre-roll.");
         long age = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - ((long?)state["cursorSampleMs"] ?? 0);
         if (age is >= 0 and < 350 && TryTicks((string?)state["cursor"]?["time"], out int tick) && tick > first - Composition.Bar)
         {
            long start = At(Stopwatch.GetTimestamp(), (first - tick) * 60000 / (bpm * Composition.Quarter) - age);
            if (start <= Stopwatch.GetTimestamp()) throw new BridgeException("missed_start", "Pre-roll elapsed.");
            return start;
         }
         state = Observed(Call("transport_state", new(), token), context);
      }
      throw new BridgeException("clock_unavailable", "No advancing bar/beat sample from Cubase.");
   }

   private void MonitorTransport(string context, bool record, double bpm, CancellationTokenSource watch)
   {
      try
      {
         while (!watch.Token.WaitHandle.WaitOne(250))
            if (!Running(Observed(Call("transport_state", new(), watch.Token), context), record, bpm)) { watch.Cancel(); return; }
      }
      catch (OperationCanceledException) when (watch.IsCancellationRequested) { }
      catch (BridgeException) { watch.Cancel(); }
   }

   private static bool Running(JsonObject state, bool record, double bpm) =>
      (bool?)state["playing"] == true && (bool?)state["recording"] == record && (bool?)state["cycle"] == false &&
      (double?)state["bpm"] is double actual && Math.Abs(actual - bpm) < 0.0001;

   /// <summary>Converte la posizione misure, movimenti, sedicesimi e tick sul reticolo in 4/4.</summary>
   internal static bool TryTicks(string? display, out int tick)
   {
      tick = 0;
      if (display?.Split('.', StringSplitOptions.TrimEntries) is not { Length: 4 } fields) return false;
      if (!int.TryParse(fields[0], out int bar) || bar is < 1 or > 100000 ||
         !int.TryParse(fields[1], out int beat) || beat is < 1 or > 4 ||
         !int.TryParse(fields[2], out int step) || step is < 1 or > 4 ||
         !int.TryParse(fields[3], out int sub) || sub is < 0 or >= Composition.Step) return false;
      tick = (bar - 1) * Composition.Bar + (beat - 1) * Composition.Quarter + (step - 1) * Composition.Step + sub;
      return true;
   }

   private static long At(long origin, double ms) => origin + (long)(ms * Stopwatch.Frequency / 1000);

   /// <summary>Invia gli eventi sul clock monotono e misura il ritardo massimo di dispatch in millisecondi.</summary>
   internal static double Play(Composition score, long start, double msPerTick, Action<int, int, int> send, CancellationToken token)
   {
      var events = score.Notes.SelectMany(n => new[] { (n.Tick, n.Channel, n.Pitch, n.Velocity),
         (Tick: n.Tick + n.Duration, n.Channel, n.Pitch, Velocity: 0) }).OrderBy(e => e.Tick).ThenBy(e => e.Velocity);
      double maxLate = 0;
      foreach (var e in events)
      {
         long deadline = At(start, e.Tick * msPerTick);
         WaitUntil(deadline, token);
         maxLate = Math.Max(maxLate, Stopwatch.GetElapsedTime(deadline).TotalMilliseconds);
         send(e.Channel, e.Pitch, e.Velocity);
      }
      return maxLate;
   }

   private static void WaitUntil(long deadline, CancellationToken token)
   {
      while (true)
      {
         token.ThrowIfCancellationRequested();
         double ms = Stopwatch.GetElapsedTime(Stopwatch.GetTimestamp(), deadline).TotalMilliseconds;
         if (ms <= 0) return;
         if (ms > 3) token.WaitHandle.WaitOne(Math.Clamp((int)ms - 2, 1, 50));
         else Thread.SpinWait(32);
      }
   }
}
