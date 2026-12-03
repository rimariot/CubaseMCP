// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies the JSON measurements and A/B deltas of stereo sample windows built in memory.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks offline stereo measurements against known amplitudes and physical limits.</summary>
public sealed class StereoSampleMeasurementTests
{
   private const int SampleRate = 48_000;
   private const string Source = "synthetic_test_signal";

   private static (float[] Left, float[] Right) Sine()
   {
      var left = new float[SampleRate];
      var right = new float[SampleRate];
      for (int n = 0; n < SampleRate; n++)
      {
         double sine = Math.Sin(2 * Math.PI * 1000 * n / SampleRate);
         left[n] = (float)(0.5 * sine);
         right[n] = (float)(0.25 * sine);
      }
      return (left, right);
   }

   private static void Available(JsonNode? metric, string unit, double expected, double tolerance = 0)
   {
      Assert.NotNull(metric);
      Assert.True((bool)metric["available"]!);
      Assert.Equal(unit, (string?)metric["unit"]);
      Assert.InRange((double)metric["value"]!, expected - tolerance, expected + tolerance);
   }

   private static void Unavailable(JsonNode? metric, string unit, string reason)
   {
      Assert.NotNull(metric);
      Assert.False((bool)metric["available"]!);
      Assert.True(metric.AsObject().ContainsKey("value"));
      Assert.Null(metric["value"]);
      Assert.Equal(unit, (string?)metric["unit"]);
      Assert.Equal(reason, (string?)metric["reason"]);
   }

   private static void CheckPass(JsonNode pass, double leftPeak, double leftRms, double rightPeak, double rightRms)
   {
      Assert.Equal(Source, (string?)pass["source"]);
      Assert.Equal(SampleRate, (int)pass["sampleRateHz"]!);
      Assert.Equal(0L, (long)pass["startFrame"]!);
      Assert.Equal(48_000L, (long)pass["endFrameExclusive"]!);
      Assert.Equal(1, (int)pass["fullScaleLinear"]!);
      Assert.Equal(2, pass["channels"]!.AsObject().Count);
      foreach (var (channel, peak, rms) in new[] { ("left", leftPeak, leftRms), ("right", rightPeak, rightRms) })
      {
         var levels = pass["channels"]![channel]!;
         Available(levels["samplePeakDbfs"], "dBFS", peak, 0.001);
         Available(levels["rmsDbfs"], "dBFS", rms, 0.001);
         Available(levels["crestFactorDb"], "dB", 3.0103, 0.001);
         Available(levels["fullScaleSamples"], "samples", 0);
      }
      Available(pass["stereoCorrelation"], "1", 1, 0.000001);
      CheckUnsupportedMetrics(pass);
   }

   private static void CheckUnsupportedMetrics(JsonNode pass)
   {
      Unavailable(pass["integratedLoudness"], "LUFS", "sample_peak_and_rms_only");
      Unavailable(pass["truePeak"], "dBTP", "sample_peak_and_rms_only");
   }

   /// <summary>Checks both passes and all per-channel deltas against the analytical sine levels.</summary>
   [Fact]
   public void HalvingStereoSineReducesPeakAndRmsBySixDecibels()
   {
      var (left, right) = Sine();
      var before = new StereoSampleMeasurement(Source, SampleRate, 0, left, right);
      var after = new StereoSampleMeasurement(Source, SampleRate, 0,
         Array.ConvertAll(left, x => x * 0.5f), Array.ConvertAll(right, x => x * 0.5f));
      var report = before.CompareTo(after);

      Assert.Equal("verified", (string?)report["status"]);
      CheckPass(report["before"]!, -6.0206, -9.0309, -12.0412, -15.0515);
      CheckPass(report["after"]!, -12.0412, -15.0515, -18.0618, -21.0721);
      foreach (string channel in new[] { "left", "right" })
      {
         var delta = report["deltas"]![channel]!;
         Available(delta["samplePeakDb"], "dB", -6.0206, 0.001);
         Available(delta["rmsDb"], "dB", -6.0206, 0.001);
         Available(delta["crestFactorDb"], "dB", 0, 0.001);
      }
   }

   /// <summary>Recomputes both measurements from the same buffers and compares the entire serialized report.</summary>
   [Fact]
   public void RepeatingAnalysisReproducesMeasurementsMetadataAndDeltas()
   {
      var (left, right) = Sine();
      var halfLeft = Array.ConvertAll(left, x => x * 0.5f);
      var halfRight = Array.ConvertAll(right, x => x * 0.5f);
      string Run()
      {
         var before = new StereoSampleMeasurement(Source, SampleRate, 0, left, right);
         var after = new StereoSampleMeasurement(Source, SampleRate, 0, halfLeft, halfRight);
         return before.CompareTo(after).ToJsonString();
      }
      Assert.Equal(Run(), Run());
   }

   /// <summary>Checks measured zeros and the distinct reasons for undefined and unsupported metrics in JSON.</summary>
   [Fact]
   public void SilenceHasZeroLinearLevelsAndExplicitlyUnavailableLogLevels()
   {
      var zeros = new float[SampleRate];
      var (left, right) = Sine();
      var before = new StereoSampleMeasurement(Source, SampleRate, 0, left, right);
      var silent = new StereoSampleMeasurement(Source, SampleRate, 0, zeros, zeros);
      var report = JsonNode.Parse(before.CompareTo(silent).ToJsonString())!;
      var pass = report["after"]!;
      Assert.Equal("verified", (string?)report["status"]);
      foreach (string channel in new[] { "left", "right" })
      {
         var levels = pass["channels"]![channel]!;
         Available(levels["samplePeakLinear"], "FS", 0);
         Available(levels["rmsLinear"], "FS", 0);
         Available(levels["fullScaleSamples"], "samples", 0);
         Unavailable(levels["samplePeakDbfs"], "dBFS", "silence");
         Unavailable(levels["rmsDbfs"], "dBFS", "silence");
         Unavailable(levels["crestFactorDb"], "dB", "silence");
         var delta = report["deltas"]![channel]!;
         Unavailable(delta["samplePeakDb"], "dB", "silence");
         Unavailable(delta["rmsDb"], "dB", "silence");
         Unavailable(delta["crestFactorDb"], "dB", "silence");
      }
      Unavailable(pass["stereoCorrelation"], "1", "zero_variance");
      CheckUnsupportedMetrics(pass);
   }

   /// <summary>Requires matching sample rates and frame intervals before computing deltas.</summary>
   [Theory]
   [InlineData(44_100, 0, 48_000, "sample_rate_mismatch")]
   [InlineData(48_000, 1, 48_000, "frame_interval_mismatch")]
   [InlineData(48_000, 0, 47_999, "frame_interval_mismatch")]
   public void IncompatibleWindowsOmitAllDeltas(int rate, int start, int count, string reason)
   {
      var (left, right) = Sine();
      var before = new StereoSampleMeasurement(Source, SampleRate, 0, left, right);
      var after = new StereoSampleMeasurement(Source, rate, start, left.AsSpan(0, count), right.AsSpan(0, count));
      var report = before.CompareTo(after);
      Assert.Equal("incompatible", (string?)report["status"]);
      Assert.Equal(reason, (string?)report["reason"]);
      Assert.False(report.ContainsKey("deltas"));
      Assert.Equal(rate, (int)report["after"]!["sampleRateHz"]!);
      Assert.Equal((long)start, (long)report["after"]!["startFrame"]!);
      Assert.Equal((long)start + count, (long)report["after"]!["endFrameExclusive"]!);
   }

   /// <summary>Checks mean-centered correlation, absolute peaks and inclusive full-scale counts on asymmetric samples.</summary>
   [Fact]
   public void CorrelationRemovesDcOffsetsAndFullScaleCountsBothPolarities()
   {
      var pass = new StereoSampleMeasurement(Source, SampleRate, 0, [-2, -1, 0], [1, 0, -1]).ToJson();
      Available(pass["stereoCorrelation"], "1", -1, 0.000001);
      Available(pass["channels"]!["left"]!["samplePeakLinear"], "FS", 2);
      Available(pass["channels"]!["left"]!["fullScaleSamples"], "samples", 2);
      Available(pass["channels"]!["right"]!["fullScaleSamples"], "samples", 2);

      var constant = new StereoSampleMeasurement(Source, SampleRate, 0, [0.25f, 0.25f], [0, 1]).ToJson();
      Unavailable(constant["stereoCorrelation"], "1", "zero_variance");
      Available(constant["channels"]!["left"]!["crestFactorDb"], "dB", 0);
   }
}
