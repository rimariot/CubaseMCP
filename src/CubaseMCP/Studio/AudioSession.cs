// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-03
// Campiona i meter di Cubase, prepara bilanciamenti reversibili e confronta misure di mastering.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Coordina letture di livello, misure SuperVision e workflow di bilanciamento.</summary>
internal sealed class AudioSession(BridgeProbe bridge, StudioStore store)
{
   /// <summary>Esegue le letture e i piani richiesti. La cattura gestisce il trasporto per il passaggio di misura.</summary>
   internal JsonObject Run(string name, JsonObject args, CancellationToken token)
   {
      if (!StudioSchema.Accepts(AudioSchema.Definition(name)["inputSchema"]!, args)) return Failure("invalid_arguments");
      string? context = (string?)args["context"];
      JsonObject Exchange(string tool, JsonObject fields, CancellationToken cancellation)
      {
         var operation = ProjectTool.All.First(t => t.Name == tool);
         if (operation.Writes || operation.Fields.Contains("context")) fields["context"] = context;
         var result = bridge.Execute(operation, fields, cancellation);
         if ((string?)result["status"] != "verified") throw new StudioFault((string?)result["reason"] ?? "missing_readback", (string?)result["status"] == "unknown");
         if ((string?)result["context"] != context) throw new StudioFault("stale_context");
         return result["observed"]!.AsObject();
      }
      JsonObject Call(string tool, JsonObject fields) => Exchange(tool, fields, token);
      JsonObject Cleanup(string tool, JsonObject fields) => Exchange(tool, fields, CancellationToken.None);
      try
      {
         if (name == "mixing_balance_plan") return Balance(args, token);
         if (name == "mastering_chain_plan") return Chain(args, token);
         if (name == "mastering_compare")
         {
            using var held = store.Lock();
            var a = store.Get("measurement", (string)args["before"]!);
            var b = store.Get("measurement", (string)args["after"]!);
            return Compare(a, b, (bool?)args["reference"] == true);
         }
         if (name == "mixing_analyze") return Analyze(args, Call("transport_state", new()), Call, token);
         bool save = name == "mastering_capture";
         using var exclusive = save ? store.Lock() : null;
         var reading = save ? Capture(args, Call, Cleanup, token) : SuperVision.Read(args, Call);
         if (!save) reading["transport"] = Call("transport_state", new()).DeepClone();
         reading["observedUtc"] = DateTimeOffset.UtcNow.ToString("O");
         reading = DawMeterReport.SuperVision(reading);
         if (!save) return new() { ["status"] = "verified", ["measurement"] = reading };
         if (reading["integratedLufs"] is null || reading["truePeakDbtp"] is null)
            return new() { ["status"] = "unknown", ["reason"] = "absolute_measurement_unavailable", ["measurement"] = reading };
         reading["assessment"] = Assess((double)reading["integratedLufs"]!, (double)reading["truePeakDbtp"]!,
            (double)args["targetLufs"]!, (double)args["ceilingDbtp"]!);
         reading["id"] = Guid.NewGuid().ToString("N");
         reading["formatVersion"] = 1;
         reading["kind"] = "measurement";
         reading["context"] = context;
         reading["declaredScope"] = (string?)args["scope"];
         reading["scopeSource"] = "caller";
         store.Save(reading);
         return new() { ["status"] = "verified", ["measurement"] = reading };
      }
      catch (StudioFault e) { return new() { ["status"] = e.Uncertain ? "unknown" : "failed", ["reason"] = e.Message }; }
      catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return Failure("studio_storage_error"); }
   }

   private static JsonObject Failure(string reason) => new() { ["status"] = "failed", ["reason"] = reason };
   private static double Round(double value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);

   /// <summary>Verifica durante il passaggio che il plugin stia elaborando il segnale e arresta il trasporto anche su errore.</summary>
   internal static JsonObject Capture(JsonObject args, Func<string, JsonObject, JsonObject> call,
      Func<string, JsonObject, JsonObject> cleanup, CancellationToken token)
   {
      var initial = SuperVision.Read(args, call);
      if ((string?)initial["autoReset"] != "On" || (string?)initial["holdOnStop"] != "On" || (string?)initial["unit"] != "LUFS")
         throw new StudioFault("lufs_auto_reset_and_hold_required");
      var start = call("transport_state", new());
      if ((bool?)start["stopped"] != true || (bool?)start["recording"] != false || (bool?)start["cycle"] != false || start["cursor"] is null)
         throw new StudioFault("stopped_transport_without_cycle_required");
      JsonObject? previous = null, stop = null;
      int updates = 0, samples = 0, duration = (int)args["durationMs"]!;
      long lastChange = 0;
      var elapsed = new Stopwatch();
      bool ownsPlayback = false;
      try
      {
         token.ThrowIfCancellationRequested();
         JsonObject play;
         try
         {
            ownsPlayback = true;
            play = call("transport_play", new());
         }
         catch (StudioFault e) when (!e.Uncertain)
         {
            ownsPlayback = false;
            throw;
         }
         if ((bool?)play["playing"] != true) throw new StudioFault("playback_unverified");
         elapsed.Start();
         do
         {
            var sample = SuperVision.Refresh(initial, call);
            ++samples;
            if (previous is not null && Changed(previous, sample))
            {
               ++updates;
               lastChange = elapsed.ElapsedMilliseconds;
            }
            previous = sample;
            var transport = call("transport_state", new());
            if ((bool?)transport["playing"] != true || (bool?)transport["recording"] != false || (bool?)transport["cycle"] != false)
               throw new StudioFault("playback_interrupted");
            int remaining = (int)Math.Max(0, duration - elapsed.ElapsedMilliseconds);
            if (token.WaitHandle.WaitOne(Math.Min(100, remaining))) token.ThrowIfCancellationRequested();
         } while (elapsed.ElapsedMilliseconds < duration);
      }
      finally
      {
         if (ownsPlayback)
         {
            var state = cleanup("transport_state", new());
            if ((bool?)state["recording"] != false) throw new StudioFault("transport_cleanup_unverified", true);
            stop = (bool?)state["stopped"] == true ? state : cleanup("transport_stop", new());
            if ((bool?)stop["stopped"] != true) throw new StudioFault("transport_cleanup_unverified", true);
         }
      }
      if (updates == 0) throw new StudioFault("no_live_supervision_updates", true);
      var final = SuperVision.Read(args, call);
      if (new[] { "instance", "module", "truePeakBinding", "integratedBinding", "autoReset", "holdOnStop", "unit" }
         .Any(k => !JsonNode.DeepEquals(initial[k], final[k]))) throw new StudioFault("loudness_layout_changed");
      var check = call("transport_state", new());
      if ((bool?)check["stopped"] != true || !JsonNode.DeepEquals(check["cursorSampleMs"], stop!["cursorSampleMs"]))
         throw new StudioFault("transport_changed");
      final["freshness"] = "changes_observed_during_pass";
      final["startCursor"] = start["cursor"]!.DeepClone();
      final["transport"] = stop.DeepClone();
      final["requestedDurationMs"] = duration;
      final["polls"] = samples;
      final["changedPolls"] = updates;
      final["lastChangeMs"] = lastChange;
      return final;
   }

   internal static bool Changed(JsonObject a, JsonObject b) =>
      new[] { "integratedLufs", "truePeakDbtp", "shortTermLufs", "momentaryLufs" }.Any(k => !JsonNode.DeepEquals(a[k], b[k]));

   /// <summary>Stima una variazione statica a monte del punto di misura e la limita al margine di true peak.</summary>
   internal static JsonObject Assess(double integrated, double peak, double target, double ceiling)
   {
      double toTarget = target - integrated, headroom = ceiling - peak;
      double gain = Math.Min(toTarget, headroom);
      return new() { ["targetLufs"] = target, ["ceilingDbtp"] = ceiling, ["gainToTargetDb"] = Round(toTarget),
         ["headroomDb"] = Round(headroom), ["suggestedStaticGainDb"] = Round(gain), ["peakLimited"] = toTarget > headroom,
         ["estimatedIntegratedLufs"] = Round(integrated + gain), ["estimatedTruePeakDbtp"] = Round(peak + gain),
         ["remeasureRequired"] = true };
   }

   /// <summary>Confronta passaggi aggiornati con la stessa finestra richiesta. Il riferimento può cambiare programma o catena.</summary>
   internal static JsonObject Compare(JsonObject a, JsonObject b, bool reference)
   {
      static bool Fresh(JsonObject pass) => (string?)pass["freshness"] == "changes_observed_during_pass"
         && (int?)pass["changedPolls"] is int changes && changes > 0 && changes < (int?)pass["polls"];
      if (!Fresh(a) || !Fresh(b))
         return Failure("unverified_measurement");
      if ((string?)a["source"] != "SuperVision/DirectAccess" || (string?)b["source"] != "SuperVision/DirectAccess"
         || (string?)a["unit"] != "LUFS" || (string?)b["unit"] != "LUFS") return Failure("incompatible_measurement_source_or_unit");
      if (a["context"] is null || !JsonNode.DeepEquals(a["context"], b["context"])) return Failure("context_mismatch");
      bool Matches(string key) => a[key] is not null && JsonNode.DeepEquals(a[key], b[key]);
      if (a["startCursor"]?["time"] is null || (int?)a["requestedDurationMs"] is not > 0
         || !Matches("startCursor") || !Matches("requestedDurationMs"))
         return Failure("measurement_scope_mismatch");
      if (!reference)
      {
         var positionA = a["chainPoint"]?["documentedPlacement"]?["faderPosition"];
         var positionB = b["chainPoint"]?["documentedPlacement"]?["faderPosition"];
         if (!new[] { "declaredScope", "channelId", "slot", "instance", "module" }.All(Matches)
            || (positionA is not null && positionB is not null && !JsonNode.DeepEquals(positionA, positionB)))
            return Failure("measurement_scope_mismatch");
      }
      double? Delta(string key) => a[key] is null || b[key] is null ? null : Round((double)b[key]! - (double)a[key]!);
      return new() { ["status"] = "verified", ["comparison"] = reference ? "reference" : "same_declared_scope",
         ["before"] = DawMeterReport.SuperVision(a), ["after"] = DawMeterReport.SuperVision(b),
         ["deltaUnits"] = new JsonObject { ["integratedDeltaLu"] = "LU", ["truePeakDeltaDb"] = "dB", ["rangeDeltaLu"] = "LU" },
         ["integratedDeltaLu"] = Delta("integratedLufs"),
         ["truePeakDeltaDb"] = Delta("truePeakDbtp"), ["rangeDeltaLu"] = Delta("rangeLu") };
   }

   private JsonObject Balance(JsonObject args, CancellationToken token)
   {
      var steps = new JsonArray();
      var ids = new HashSet<string>(StringComparer.Ordinal);
      foreach (var row in args["channels"]!.AsArray().OfType<JsonObject>())
      {
         string id = (string)row["channelId"]!;
         if (!ids.Add(id) || row.Count < 2) return Failure("duplicate_or_empty_channel");
         foreach (string control in new[] { "volume", "pan" })
         {
            if (row[control] is null) continue;
            double value = (double)row[control]!;
            if (control == "pan") value = (value + 1) / 2;
            steps.Add((JsonNode)new JsonObject { ["target"] = new JsonObject { ["channelId"] = id,
               ["section"] = "channel", ["parameter"] = "channel." + control }, ["value"] = value });
         }
      }
      if (steps.Count > 32) return Failure("too_many_workflow_steps");
      return new StudioSession(bridge, store).Run("workflow_plan", new() { ["context"] = (string?)args["context"],
         ["label"] = (string?)args["label"], ["steps"] = steps }, token);
   }

   private JsonObject Chain(JsonObject args, CancellationToken token)
   {
      JsonObject measurement;
      using (store.Lock()) measurement = store.Get("measurement", (string)args["measurementId"]!);
      if ((string?)measurement["freshness"] != "changes_observed_during_pass") return Failure("unverified_measurement");
      var steps = new JsonArray();
      foreach (var adjustment in args["adjustments"]!.AsArray().OfType<JsonObject>())
      {
         var target = (JsonObject)adjustment.DeepClone();
         target.Remove("value");
         target["channelId"] = (string?)measurement["channelId"];
         steps.Add((JsonNode)new JsonObject { ["target"] = target, ["value"] = adjustment["value"]!.DeepClone() });
      }
      var result = new StudioSession(bridge, store).Run("workflow_plan", new() { ["context"] = (string?)measurement["context"],
         ["label"] = (string?)args["label"], ["steps"] = steps }, token);
      result["measurementId"] = (string?)args["measurementId"];
      return result;
   }

   /// <summary>Conserva solo cambiamenti di meter datati dopo l'inizio della finestra.</summary>
   internal sealed class MeterWindow
   {
      private readonly Dictionary<string, long> times = new();
      private readonly Dictionary<string, double> peaks = new();
      private readonly Dictionary<string, int> counts = new();
      private bool? clipped;

      internal void Observe(JsonArray controls, bool baseline)
      {
         foreach (var p in controls.OfType<JsonObject>())
         {
            string? key = (string?)p["parameter"];
            if ((bool?)p["available"] != true) continue;
            if (key == "meters.clip" && p["value"] is not null)
               clipped = clipped == true || (double)p["value"]! > 0.5;
            if (key is not ("meters.vu" or "meters.vu1" or "meters.vu2") || p["sampleTimeMs"] is null) continue;
            long time = (long)p["sampleTimeMs"]!;
            if (time <= times.GetValueOrDefault(key)) continue;
            bool known = times.ContainsKey(key);
            times[key] = time;
            if (baseline || !known || !double.TryParse(((string?)p["display"])?.Replace(',', '.'), NumberStyles.Float,
               CultureInfo.InvariantCulture, out var db) || !double.IsFinite(db)) continue;
            peaks[key] = Math.Max(peaks.GetValueOrDefault(key, double.NegativeInfinity), db);
            counts[key] = counts.GetValueOrDefault(key) + 1;
         }
      }

      internal JsonObject Result(double target)
      {
         bool measured = peaks.TryGetValue("meters.vu", out double db);
         double? gain = measured && clipped.HasValue ? Round(clipped.Value ? Math.Min(0, target - db) : target - db) : null;
         double? Peak(string key) => peaks.TryGetValue(key, out var peak) ? peak : null;
         return new() { ["status"] = measured ? "verified" : "unknown", ["reason"] = measured ? null : "no_fresh_numeric_level",
            ["source"] = "MixConsole/meter_callback", ["sampledMaxDb"] = Peak("meters.vu"), ["samples"] = counts.GetValueOrDefault("meters.vu"),
            ["leftSampledMaxDb"] = Peak("meters.vu1"), ["rightSampledMaxDb"] = Peak("meters.vu2"), ["clipFlagSeen"] = clipped,
            ["targetDb"] = target, ["suggestedGainDb"] = gain };
      }
   }

   private static JsonObject Analyze(JsonObject args, JsonObject start, Func<string, JsonObject, JsonObject> call, CancellationToken token)
   {
      if ((bool?)start["playing"] != true || (bool?)start["recording"] != false) return Failure("playback_required");
      var window = new MeterWindow();
      JsonArray Sample() => call("mixconsole_meters", new() { ["channelId"] = (string?)args["channelId"] })["controls"]!.AsArray();
      window.Observe(Sample(), true);
      var watch = Stopwatch.StartNew();
      do
      {
         if (token.WaitHandle.WaitOne(60)) token.ThrowIfCancellationRequested();
         window.Observe(Sample(), false);
      } while (watch.ElapsedMilliseconds < (int)args["durationMs"]!);
      var end = call("transport_state", new());
      if ((bool?)end["playing"] != true || (bool?)end["recording"] != false ||
         JsonNode.DeepEquals(start["cursor"], end["cursor"])) return Failure("playback_unverified");
      var result = window.Result((double)args["targetDb"]!);
      result["context"] = (string?)args["context"];
      result["channelId"] = (string?)args["channelId"];
      result["start"] = start["cursor"]?.DeepClone();
      result["end"] = end["cursor"]?.DeepClone();
      result["durationMs"] = watch.ElapsedMilliseconds;
      return DawMeterReport.MixConsole(result);
   }
}
