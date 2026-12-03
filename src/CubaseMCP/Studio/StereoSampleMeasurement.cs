// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Misura finestre stereo in memoria e confronta i livelli dei campioni per canale.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Misura campioni stereo con fondo scala unitario e conserva fonte e intervallo in frame.</summary>
internal sealed class StereoSampleMeasurement
{
   private readonly string source;
   private readonly int sampleRateHz;
   private readonly long startFrame;
   private readonly long endFrameExclusive;
   private readonly ChannelLevels left;
   private readonly ChannelLevels right;
   private readonly double? correlation;

   /// <summary>Analizza i due canali allineati e conserva solo le misure della finestra.</summary>
   internal StereoSampleMeasurement(string source, int sampleRateHz, long startFrame,
      ReadOnlySpan<float> leftSamples, ReadOnlySpan<float> rightSamples)
   {
      ArgumentException.ThrowIfNullOrWhiteSpace(source);
      ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRateHz);
      ArgumentOutOfRangeException.ThrowIfNegative(startFrame);
      if (leftSamples.IsEmpty || leftSamples.Length != rightSamples.Length)
         throw new ArgumentException("Occorrono due canali della stessa lunghezza con almeno un frame.");

      this.source = source;
      this.sampleRateHz = sampleRateHz;
      this.startFrame = startFrame;
      endFrameExclusive = checked(startFrame + leftSamples.Length);
      left = ChannelLevels.Measure(leftSamples);
      right = ChannelLevels.Measure(rightSamples);

      double leftSquares = 0, rightSquares = 0, crossProducts = 0;
      for (int i = 0; i < leftSamples.Length; i++)
      {
         double x = leftSamples[i] - left.Mean;
         double y = rightSamples[i] - right.Mean;
         leftSquares += x * x;
         rightSquares += y * y;
         crossProducts += x * y;
      }
      if (leftSquares > 0 && rightSquares > 0)
         correlation = Math.Clamp(crossProducts / Math.Sqrt(leftSquares * rightSquares), -1, 1);
   }

   /// <summary>Descrive le misure assolute, le unità e i motivi di indisponibilità.</summary>
   internal JsonObject ToJson() => new()
   {
      ["source"] = source,
      ["sampleRateHz"] = sampleRateHz,
      ["startFrame"] = startFrame,
      ["endFrameExclusive"] = endFrameExclusive,
      ["fullScaleLinear"] = 1,
      ["channels"] = new JsonObject { ["left"] = left.ToJson(), ["right"] = right.ToJson() },
      ["stereoCorrelation"] = Metric(correlation, "1", "zero_variance"),
      ["integratedLoudness"] = Metric(null, "LUFS", "sample_peak_and_rms_only"),
      ["truePeak"] = Metric(null, "dBTP", "sample_peak_and_rms_only")
   };

   /// <summary>Restituisce i due passaggi e, a parità di frequenza e intervallo, i delta B meno A.</summary>
   internal JsonObject CompareTo(StereoSampleMeasurement after)
   {
      var report = new JsonObject { ["before"] = ToJson(), ["after"] = after.ToJson() };
      if (sampleRateHz != after.sampleRateHz || startFrame != after.startFrame || endFrameExclusive != after.endFrameExclusive)
      {
         report["status"] = "incompatible";
         report["reason"] = sampleRateHz != after.sampleRateHz ? "sample_rate_mismatch" : "frame_interval_mismatch";
         return report;
      }

      report["status"] = "verified";
      report["deltas"] = new JsonObject { ["left"] = left.DeltasTo(after.left), ["right"] = right.DeltasTo(after.right) };
      return report;
   }

   /// <summary>Associa il numero all'unità e motiva ogni valore nullo nel JSON.</summary>
   private static JsonObject Metric(double? value, string unit, string? reason = null)
   {
      var metric = new JsonObject { ["value"] = value, ["unit"] = unit, ["available"] = value.HasValue };
      if (value is null) metric["reason"] = reason;
      return metric;
   }

   /// <summary>Riassume un canale in ampiezza lineare, con media per la correlazione centrata.</summary>
   private sealed record ChannelLevels(double Peak, double Rms, int FullScaleSamples, double Mean)
   {
      private double? PeakDbfs => Peak > 0 ? 20 * Math.Log10(Peak) : null;
      private double? RmsDbfs => Rms > 0 ? 20 * Math.Log10(Rms) : null;
      private double? CrestDb => PeakDbfs - RmsDbfs;

      /// <summary>Calcola picco assoluto, RMS e numero di campioni che raggiungono il fondo scala.</summary>
      internal static ChannelLevels Measure(ReadOnlySpan<float> samples)
      {
         double peak = 0, sumSquares = 0, mean = 0;
         int fullScaleSamples = 0;
         for (int i = 0; i < samples.Length; i++)
         {
            double sample = samples[i];
            if (!double.IsFinite(sample)) throw new ArgumentException("I campioni devono essere finiti.", nameof(samples));
            double magnitude = Math.Abs(sample);
            peak = Math.Max(peak, magnitude);
            sumSquares += sample * sample;
            mean += (sample - mean) / (i + 1);
            if (magnitude >= 1) fullScaleSamples++;
         }
         return new(peak, Math.Sqrt(sumSquares / samples.Length), fullScaleSamples, mean);
      }

      /// <summary>Rende espliciti il riferimento unitario di picco e RMS e il silenzio in scala logaritmica.</summary>
      internal JsonObject ToJson() => new()
      {
         ["samplePeakLinear"] = Metric(Peak, "FS"),
         ["rmsLinear"] = Metric(Rms, "FS"),
         ["samplePeakDbfs"] = Metric(PeakDbfs, "dBFS", "silence"),
         ["rmsDbfs"] = Metric(RmsDbfs, "dBFS", "silence"),
         ["crestFactorDb"] = Metric(CrestDb, "dB", "silence"),
         ["fullScaleSamples"] = Metric(FullScaleSamples, "samples")
      };

      /// <summary>Esprime in dB le differenze di livello e di cresta fra i due passaggi.</summary>
      internal JsonObject DeltasTo(ChannelLevels after) => new()
      {
         ["samplePeakDb"] = Metric(after.PeakDbfs - PeakDbfs, "dB", "silence"),
         ["rmsDb"] = Metric(after.RmsDbfs - RmsDbfs, "dB", "silence"),
         ["crestFactorDb"] = Metric(after.CrestDb - CrestDb, "dB", "silence")
      };
   }
}
