// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Ricostruisce e confronta le note riprodotte da Cubase con lo spartito richiesto.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Accoppia gli eventi ricevuti per canale e altezza e confronta l’intera finestra di riproduzione.</summary>
internal static class NoteReadback
{
   /// <summary>Confronta numero, canale, altezza, velocity, posizione e durata senza riallineare le note a posteriori.</summary>
   internal static JsonObject Compare(Composition score, TimedMessage[] messages, double captureOffsetMs, double bpm)
   {
      double msPerTick = 60000 / (bpm * Composition.Quarter);
      double tolerance = Math.Min(60, Composition.Step * msPerTick / 2);
      var held = new Dictionary<(int Channel, int Pitch), Queue<(double Start, int Velocity)>>();
      var notes = new List<(int Channel, int Pitch, int Velocity, double Start, double Duration)>();
      int strayOff = 0;
      foreach (var message in messages)
      {
         int status = (int)message.Message & 0xff, pitch = (int)(message.Message >> 8) & 127, velocity = (int)(message.Message >> 16) & 127;
         var key = (Channel: (status & 15) + 1, Pitch: pitch);
         double time = captureOffsetMs + message.Milliseconds;
         if (!held.TryGetValue(key, out var queue)) held[key] = queue = new();
         if ((status & 0xf0) == 0x90 && velocity > 0) queue.Enqueue((time, velocity));
         else if (queue.TryDequeue(out var on)) notes.Add((key.Channel, pitch, on.Velocity, on.Start, time - on.Start));
         else strayOff++;
      }
      var expected = score.Notes.OrderBy(n => n.Channel).ThenBy(n => n.Pitch).ThenBy(n => n.Tick).ToArray();
      var actual = notes.OrderBy(n => n.Channel).ThenBy(n => n.Pitch).ThenBy(n => n.Start).ToArray();
      int unmatchedOn = held.Values.Sum(q => q.Count);
      bool match = actual.Length == expected.Length && unmatchedOn == 0 && strayOff == 0;
      double maxOnset = 0, maxDuration = 0;
      for (int i = 0; i < Math.Min(actual.Length, expected.Length); i++)
      {
         var a = actual[i];
         var e = expected[i];
         maxOnset = Math.Max(maxOnset, Math.Abs(a.Start - e.Tick * msPerTick));
         maxDuration = Math.Max(maxDuration, Math.Abs(a.Duration - e.Duration * msPerTick));
         match &= a.Channel == e.Channel && a.Pitch == e.Pitch && a.Velocity == e.Velocity;
      }
      match &= maxOnset <= tolerance && maxDuration <= tolerance;
      var observed = new JsonArray();
      const int maxDetail = 2048;
      foreach (var n in notes.OrderBy(n => n.Start).ThenBy(n => n.Channel).ThenBy(n => n.Pitch).Take(maxDetail))
         observed.Add((JsonNode)new JsonObject { ["channel"] = n.Channel, ["pitch"] = n.Pitch, ["velocity"] = n.Velocity,
            ["startMs"] = Math.Round(n.Start, 2), ["durationMs"] = n.Duration, ["tick"] = (int)Math.Round(n.Start / msPerTick),
            ["durationTicks"] = (int)Math.Round(n.Duration / msPerTick) });
      return new() { ["status"] = match ? "verified" : "failed", ["reason"] = match ? null : "playback_mismatch",
         ["source"] = NotePorts.Playback, ["expectedCount"] = expected.Length, ["observedCount"] = actual.Length,
         ["unmatchedOn"] = unmatchedOn, ["unmatchedOff"] = strayOff, ["notesTruncated"] = notes.Count > maxDetail, ["toleranceMs"] = tolerance,
         ["maxOnsetErrorMs"] = actual.Length > 0 ? Math.Round(maxOnset, 2) : null,
         ["maxDurationErrorMs"] = actual.Length > 0 ? Math.Round(maxDuration, 2) : null, ["notes"] = observed };
   }
}
