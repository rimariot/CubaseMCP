// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-06
// Last-Modified: 2026-12-06
// Misura in sola lettura i mixdown stereo float di Artist nel collaudo di distribuzione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text;
using System.Text.Json.Nodes;

if (args is ["--self-test"])
{
   foreach (int rate in new[] { 44100, 48000 })
   {
      var tone = new float[3 * rate];
      for (int i = 0; i < tone.Length; i++)
         tone[i] = (float)(Math.Pow(10, -23.0 / 20) * Math.Sin(2 * Math.PI * 1000 * i / rate));
      double integrated = StereoExport.Integrated(tone, tone, rate);
      if (Math.Abs(integrated + 23) > .1) throw new InvalidDataException($"Loudness del riferimento: {integrated}");
      var belowGate = Array.ConvertAll(tone, value => value / 1000);
      if (!double.IsNegativeInfinity(StereoExport.Integrated(belowGate, belowGate, rate)))
         throw new InvalidDataException("Gate assoluto sul tono sotto −70 LUFS.");
      var quietIntro = new float[9 * rate];
      for (int i = 0; i < 6 * rate; i++) quietIntro[i] = tone[i % tone.Length] / 10;
      tone.CopyTo(quietIntro, 6 * rate);
      if (Math.Abs(StereoExport.Integrated(quietIntro, quietIntro, rate) - integrated) > .3)
         throw new InvalidDataException("Gate relativo sul programma con introduzione a −20 dB relativi.");
      for (int i = 0; i < tone.Length; i++)
      {
         double envelope = Math.Min(1, Math.Min(i, tone.Length - 1 - i) / (.1 * rate));
         tone[i] = (float)(.5 * envelope * Math.Sin(Math.PI * (.5 * i + .25)));
      }
      var (sample, peak) = StereoExport.Peaks(tone);
      if (Math.Abs(sample + 9.031) > .01 || Math.Abs(peak + 6.021) > .05)
         throw new InvalidDataException($"Picco tra campioni: {sample}, {peak}.");
      Console.WriteLine($"{rate} Hz: tono stereo, gate e picco tra campioni verificati.");
   }
   return 0;
}
if (args is not [var file])
{
   Console.Error.WriteLine("Uso: dotnet run --file eng/Measure-StereoExport.cs -- <mixdown.wav>|--self-test");
   return 2;
}
var (left, right, sampleRate) = StereoExport.Read(file);
var leftPeaks = StereoExport.Peaks(left);
var rightPeaks = StereoExport.Peaks(right);
static double? Level(double db) => double.IsFinite(db) ? Math.Round(db, 3) : null;
Console.WriteLine(new JsonObject {
   ["sampleRateHz"] = sampleRate, ["frames"] = left.Length, ["durationSeconds"] = (double)left.Length / sampleRate,
   ["integratedLufs"] = Level(StereoExport.Integrated(left, right, sampleRate)),
   ["samplePeakLeftDbfs"] = Level(leftPeaks.Sample), ["samplePeakRightDbfs"] = Level(rightPeaks.Sample),
   ["truePeakLeftDbtp"] = Level(leftPeaks.True), ["truePeakRightDbtp"] = Level(rightPeaks.True),
   ["maxTruePeakDbtp"] = Level(Math.Max(leftPeaks.True, rightPeaks.True)), ["oversampling"] = 8 }.ToJsonString());
return 0;

/// <summary>Analizza il formato di esportazione usato nel laboratorio, WAV RIFF stereo IEEE float a 44,1 o 48 kHz.</summary>
internal static class StereoExport
{
   /// <summary>Legge i campioni float finiti dei due canali dall'esportazione RIFF/WAVE di Artist.</summary>
   internal static (float[] Left, float[] Right, int Rate) Read(string file)
   {
      using var stream = File.OpenRead(file);
      using var reader = new BinaryReader(stream, Encoding.ASCII);
      string Tag() => Encoding.ASCII.GetString(reader.ReadBytes(4));
      if (Tag() != "RIFF" || reader.ReadUInt32() + 8L != stream.Length || Tag() != "WAVE")
         throw new InvalidDataException("Contenitore RIFF/WAVE non valido.");
      int rate = 0;
      while (stream.Position + 8 <= stream.Length)
      {
         string tag = Tag();
         uint size = reader.ReadUInt32();
         long next = stream.Position + size + size % 2;
         if (next > stream.Length) throw new InvalidDataException("Chunk troncato.");
         if (tag == "fmt ")
         {
            if (size < 16 || reader.ReadUInt16() != 3 || reader.ReadUInt16() != 2)
               throw new InvalidDataException("Serve un WAV IEEE float stereo.");
            rate = reader.ReadInt32();
            if (rate is not (44100 or 48000) || reader.ReadInt32() != 8 * rate ||
               reader.ReadUInt16() != 8 || reader.ReadUInt16() != 32)
               throw new InvalidDataException("Servono 32 bit float a 44,1 o 48 kHz.");
         }
         if (tag == "data")
         {
            if (rate == 0 || size == 0 || size % 8 != 0) throw new InvalidDataException("Dati stereo non validi.");
            var left = new float[size / 8];
            var right = new float[left.Length];
            for (int i = 0; i < left.Length; i++)
            {
               left[i] = reader.ReadSingle();
               right[i] = reader.ReadSingle();
               if (!float.IsFinite(left[i]) || !float.IsFinite(right[i])) throw new InvalidDataException("Campione non finito.");
            }
            return (left, right, rate);
         }
         stream.Position = next;
      }
      throw new InvalidDataException("Chunk data assente.");
   }

   /// <summary>Calcola i blocchi K-weighted di 400 ms ogni 100 ms e applica i gate di −70 LUFS e −10 LU.</summary>
   internal static double Integrated(float[] left, float[] right, int rate)
   {
      int hop = rate / 10;
      var energy = new double[left.Length / hop];
      foreach (var channel in new[] { left, right })
      {
         var shelf = Biquad.Shelf(rate);
         var highPass = Biquad.HighPass(rate);
         for (int block = 0; block < energy.Length; block++)
         {
            double sum = 0;
            for (int i = block * hop; i < (block + 1) * hop; i++)
            {
               double filtered = highPass.Apply(shelf.Apply(channel[i]));
               sum += filtered * filtered;
            }
            energy[block] += sum / hop;
         }
      }
      var blocks = new List<double>();
      double absoluteGate = Math.Pow(10, (-70 + .691) / 10);
      for (int i = 3; i < energy.Length; i++)
      {
         double block = (energy[i - 3] + energy[i - 2] + energy[i - 1] + energy[i]) / 4;
         if (block > absoluteGate) blocks.Add(block);
      }
      if (blocks.Count == 0) return double.NegativeInfinity;
      double relativeGate = blocks.Average() / 10;
      return -.691 + 10 * Math.Log10(blocks.Where(b => b > relativeGate).Average());
   }

   /// <summary>Misura i massimi sui campioni originali e su otto fasi di interpolazione sinc con finestra Blackman.</summary>
   internal static (double Sample, double True) Peaks(float[] samples)
   {
      const int radius = 32;
      double sample = 0;
      foreach (float value in samples) sample = Math.Max(sample, Math.Abs(value));
      var padded = new float[samples.Length + 4 * radius];
      samples.CopyTo(padded, 2 * radius);
      double peak = sample;
      for (int phase = 1; phase < 8; phase++)
      {
         var weights = new double[2 * radius];
         for (int tap = 0; tap < weights.Length; tap++)
         {
            double offset = tap - radius + 1 - phase / 8.0;
            double angle = Math.PI * offset;
            double window = .42 + .5 * Math.Cos(angle / radius) + .08 * Math.Cos(2 * angle / radius);
            weights[tap] = window * Math.Sin(angle) / angle;
         }
         double gain = weights.Sum();
         for (int i = 0; i <= padded.Length - weights.Length; i++)
         {
            double interpolated = 0;
            for (int j = 0; j < weights.Length; j++) interpolated += padded[i + j] * weights[j];
            peak = Math.Max(peak, Math.Abs(interpolated / gain));
         }
      }
      return (20 * Math.Log10(sample), 20 * Math.Log10(peak));
   }

   /// <summary>Applica uno stadio del filtro K, con coefficienti calcolati alla frequenza nativa del mixdown.</summary>
   private sealed class Biquad(double b0, double b1, double b2, double a1, double a2)
   {
      private double z1, z2;
      /// <summary>Applica il filtro IIR aggiornando le due memorie di ritardo.</summary>
      internal double Apply(double x)
      {
         double y = b0 * x + z1;
         z1 = b1 * x - a1 * y + z2;
         z2 = b2 * x - a2 * y;
         return y;
      }

      /// <summary>Crea il primo stadio della pesatura K per la frequenza di campionamento del programma.</summary>
      internal static Biquad Shelf(int rate)
      {
         double k = Math.Tan(Math.PI * 1681.974450955533 / rate);
         double q = .7071752369554196, h = Math.Pow(10, 3.999843853973347 / 20), mid = Math.Pow(h, .4996667741545416);
         double a = 1 + k / q + k * k;
         return new((h + mid * k / q + k * k) / a, 2 * (k * k - h) / a, (h - mid * k / q + k * k) / a,
            2 * (k * k - 1) / a, (1 - k / q + k * k) / a);
      }

      /// <summary>Crea lo stadio passa-alto RLB della pesatura K.</summary>
      internal static Biquad HighPass(int rate)
      {
         double k = Math.Tan(Math.PI * 38.13547087602444 / rate), q = .5003270373238773;
         double a = 1 + k / q + k * k;
         return new(1, -2, 1, 2 * (k * k - 1) / a, (1 - k / q + k * k) / a);
      }
   }
}
