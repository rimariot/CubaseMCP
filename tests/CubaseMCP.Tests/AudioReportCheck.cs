// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Ripete il caso stereo di riferimento attraverso STDIO e il client MCP di Codex.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Controlla le risposte audio del server nativo e archivia i rapporti dei singoli client.</summary>
internal sealed class AudioReportCheck(string evidenceDirectory)
{
   internal const string Name = "audio_compare_samples";

   private static JsonObject Window(string source, double amplitude)
   {
      var left = new JsonArray();
      var right = new JsonArray();
      for (int n = 0; n < 48; n++)
      {
         double sine = Math.Sin(2 * Math.PI * 1000 * n / 48_000);
         left.Add((float)(amplitude * sine));
         right.Add((float)(amplitude * 0.5 * sine));
      }
      return new() { ["source"] = source, ["sampleRateHz"] = 48_000, ["startFrame"] = 0,
         ["left"] = left, ["right"] = right, ["repeat"] = 1000 };
   }

   private static bool Available(JsonNode? metric, string unit, double value, double tolerance = 0.001) =>
      (bool?)metric?["available"] == true && (string?)metric["unit"] == unit &&
      metric["value"] is JsonValue number && Math.Abs((double)number - value) <= tolerance;

   private static bool Unavailable(JsonNode? metric, string unit, string reason) =>
      metric is JsonObject obj && obj.ContainsKey("value") && obj["value"] is null && (bool?)obj["available"] == false &&
      (string?)obj["unit"] == unit && (string?)obj["reason"] == reason;

   /// <summary>Misura la sinusoide a due ampiezze, il silenzio e le condizioni che impediscono il confronto.</summary>
   internal async Task Verify(Func<string, JsonObject, bool, Task<JsonNode>> call, string client)
   {
      Console.WriteLine("Audio report on " + client);
      var directory = Directory.CreateDirectory(Path.Combine(evidenceDirectory, client));
      var args = new JsonObject { ["before"] = Window("synthetic_1kHz_A", 0.5), ["after"] = Window("synthetic_1kHz_B", 0.25) };
      var report = await call(Name, args, false);
      Program.Check((string?)report["status"] == "verified" && (string?)report["inputKind"] == "inline_stereo_samples" &&
         (string?)report["deltaDirection"] == "after_minus_before", "Inline stereo comparison B minus A");
      foreach (var (pass, source, leftPeak) in new[] { ("before", "synthetic_1kHz_A", -6.0206), ("after", "synthetic_1kHz_B", -12.0412) })
      {
         var window = report[pass]!;
         Program.Check((string?)window["source"] == source && (int?)window["sampleRateHz"] == 48_000 &&
            (long?)window["startFrame"] == 0 && (long?)window["endFrameExclusive"] == 48_000 && (double?)window["fullScaleLinear"] == 1,
            pass + " source, rate, one-second window and full scale");
         Program.Check(Available(window["stereoCorrelation"], "1", 1, 0.000001) &&
            Unavailable(window["integratedLoudness"], "LUFS", "sample_peak_and_rms_only") &&
            Unavailable(window["truePeak"], "dBTP", "sample_peak_and_rms_only"), pass + " correlation and unavailable metrics");
         foreach (var (side, peak) in new[] { ("left", leftPeak), ("right", leftPeak - 6.0206) })
         {
            var channel = window["channels"]![side]!;
            Program.Check(Available(channel["samplePeakDbfs"], "dBFS", peak) && Available(channel["rmsDbfs"], "dBFS", peak - 3.0103) &&
               Available(channel["crestFactorDb"], "dB", 3.0103) && Available(channel["fullScaleSamples"], "samples", 0, 0),
               pass + " " + side + " absolute levels, crest and full-scale count");
         }
      }
      foreach (string side in new[] { "left", "right" })
      {
         var deltas = report["deltas"]![side]!;
         Program.Check(Available(deltas["samplePeakDb"], "dB", -6.0206) && Available(deltas["rmsDb"], "dB", -6.0206) &&
            Available(deltas["crestFactorDb"], "dB", 0), side + " peak and RMS fall by 6.0206 dB, crest is stable");
      }
      Program.Check(JsonNode.DeepEquals(report, await call(Name, args, false)), "Repeated comparison matches in full");
      File.WriteAllText(Path.Combine(directory.FullName, "sinusoid.json"), report.ToJsonString());

      args["after"]!["sampleRateHz"] = 44_100;
      var rejected = await call(Name, args, true);
      Program.Check((string?)rejected["status"] == "incompatible" && (string?)rejected["reason"] == "sample_rate_mismatch" &&
         !rejected.AsObject().ContainsKey("deltas"), "Incompatible rate prevents deltas");
      File.WriteAllText(Path.Combine(directory.FullName, "incompatible.json"), rejected.ToJsonString());

      args["after"] = Window("synthetic_silence", 0);
      var silence = await call(Name, args, false);
      var silent = silence["after"]!;
      foreach (string side in new[] { "left", "right" })
      {
         var channel = silent["channels"]![side]!;
         Program.Check(Available(channel["samplePeakLinear"], "FS", 0, 0) && Available(channel["rmsLinear"], "FS", 0, 0) &&
            Unavailable(channel["samplePeakDbfs"], "dBFS", "silence") && Unavailable(channel["rmsDbfs"], "dBFS", "silence") &&
            Unavailable(channel["crestFactorDb"], "dB", "silence") && Unavailable(silence["deltas"]![side]!["rmsDb"], "dB", "silence"),
            side + " silence has zero linear amplitude and undefined log levels");
      }
      Program.Check(Unavailable(silent["stereoCorrelation"], "1", "zero_variance"), "Silence has undefined correlation");
      File.WriteAllText(Path.Combine(directory.FullName, "silence.json"), silence.ToJsonString());
   }
}
