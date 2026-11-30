// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-30
// Ricostruisce e confronta le note riprodotte da Cubase con lo spartito richiesto.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Accoppia gli eventi ricevuti per canale e altezza e confronta l’intera finestra di riproduzione.</summary>
internal static class NoteReadback
{
   private const int MaxDetail = 2048;

   /// <summary>Nota completa osservata, con tempi riferiti all'origine verificata della frase.</summary>
   private readonly record struct Heard(int Channel, int Pitch, int Velocity, double Start, double Duration)
   {
      internal JsonObject ToJson(double msPerTick) => new() { ["channel"] = Channel, ["pitch"] = Pitch, ["velocity"] = Velocity,
         ["startMs"] = Math.Round(Start, 2), ["durationMs"] = Duration, ["tick"] = (int)Math.Round(Start / msPerTick),
         ["durationTicks"] = (int)Math.Round(Duration / msPerTick) };
   }

   /// <summary>Confronta numero, canale, altezza, velocity, posizione e durata senza riallineare le note a posteriori.</summary>
   internal static JsonObject Compare(Composition score, TimedMessage[] messages, double captureOffsetMs, double bpm)
   {
      double msPerTick = 60000 / (bpm * Composition.Quarter);
      double tolerance = Math.Min(60, Composition.Step * msPerTick / 2);
      var held = new Dictionary<(int Channel, int Pitch), Queue<(double Start, int Velocity)>>();
      var notes = new List<Heard>();
      var unpaired = new JsonArray();
      void Unpaired(string kind, int channel, int pitch, double time)
      {
         if (unpaired.Count < MaxDetail)
            unpaired.Add((JsonNode)new JsonObject { ["kind"] = kind, ["channel"] = channel, ["pitch"] = pitch, ["timeMs"] = Math.Round(time, 2) });
      }
      int strayOff = 0;
      foreach (var message in messages)
      {
         int status = (int)message.Message & 0xff, pitch = (int)(message.Message >> 8) & 127, velocity = (int)(message.Message >> 16) & 127;
         var key = (Channel: (status & 15) + 1, Pitch: pitch);
         double time = captureOffsetMs + message.Milliseconds;
         if (!held.TryGetValue(key, out var queue)) held[key] = queue = new();
         if ((status & 0xf0) == 0x90 && velocity > 0) queue.Enqueue((time, velocity));
         else if (queue.TryDequeue(out var on)) notes.Add(new(key.Channel, pitch, on.Velocity, on.Start, time - on.Start));
         else { strayOff++; Unpaired("off", key.Channel, key.Pitch, time); }
      }
      var expected = score.Notes.OrderBy(n => n.Channel).ThenBy(n => n.Pitch).ThenBy(n => n.Tick).ToArray();
      var actual = notes.OrderBy(n => n.Channel).ThenBy(n => n.Pitch).ThenBy(n => n.Start).ToArray();
      int unmatchedOn = held.Values.Sum(q => q.Count);
      foreach (var (key, pending) in held)
         foreach (var on in pending) Unpaired("on", key.Channel, key.Pitch, on.Start);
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
      foreach (var n in notes.OrderBy(n => n.Start).ThenBy(n => n.Channel).ThenBy(n => n.Pitch).Take(MaxDetail))
         observed.Add((JsonNode)n.ToJson(msPerTick));
      return new() { ["status"] = match ? "verified" : "failed", ["reason"] = match ? null : "playback_mismatch",
         ["source"] = NotePorts.Playback, ["expectedCount"] = expected.Length, ["observedCount"] = actual.Length,
         ["unmatchedOn"] = unmatchedOn, ["unmatchedOff"] = strayOff, ["notesTruncated"] = notes.Count > MaxDetail, ["toleranceMs"] = tolerance,
         ["maxOnsetErrorMs"] = actual.Length > 0 ? Math.Round(maxOnset, 2) : null,
         ["maxDurationErrorMs"] = actual.Length > 0 ? Math.Round(maxDuration, 2) : null, ["notes"] = observed,
         ["comparison"] = CompareNotes(expected, actual, msPerTick, tolerance),
         ["unpairedMessages"] = unpaired, ["unpairedTruncated"] = unmatchedOn + strayOff > MaxDetail };
   }

   /// <summary>Riserva prima gli eventi con tasto e attacco compatibili. Descrive le sostituzioni solo se univoche.</summary>
   private static JsonObject CompareNotes(ScoreNote[] expected, Heard[] actual, double msPerTick, double tolerance)
   {
      var rows = new JsonArray();
      int differences = 0, matched = 0;
      var left = new List<ScoreNote>();
      var right = new List<Heard>();
      void Difference(string kind, ScoreNote? e, Heard? a, JsonArray? fields = null)
      {
         if (++differences <= MaxDetail)
            rows.Add((JsonNode)new JsonObject { ["kind"] = kind, ["expected"] = e?.ToJson(),
               ["observed"] = a?.ToJson(msPerTick), ["fields"] = fields });
      }
      void Pair(ScoreNote e, Heard a)
      {
         var fields = new JsonArray();
         if (e.Channel != a.Channel) fields.Add((JsonNode)"channel");
         if (e.Pitch != a.Pitch) fields.Add((JsonNode)"pitch");
         if (e.Velocity != a.Velocity) fields.Add((JsonNode)"velocity");
         if (Math.Abs(e.Tick * msPerTick - a.Start) > tolerance) fields.Add((JsonNode)"onset");
         if (Math.Abs(e.Duration * msPerTick - a.Duration) > tolerance) fields.Add((JsonNode)"duration");
         if (fields.Count == 0) matched++;
         else Difference("changed", e, a, fields);
      }
      var keys = actual.ToLookup(n => (n.Channel, n.Pitch));
      var expectedKeys = expected.ToLookup(n => (n.Channel, n.Pitch));
      foreach (var key in expectedKeys.Select(g => g.Key).Union(keys.Select(g => g.Key)))
      {
         var wanted = expectedKeys[key].ToArray();
         var heard = keys[key].ToArray();
         int i = 0, j = 0;
         var missing = new List<ScoreNote>();
         var extra = new List<Heard>();
         while (i < wanted.Length && j < heard.Length)
         {
            double delta = heard[j].Start - wanted[i].Tick * msPerTick;
            if (delta > tolerance) missing.Add(wanted[i++]);
            else if (delta < -tolerance) extra.Add(heard[j++]);
            else if (j + 1 < heard.Length && Math.Abs(heard[j + 1].Start - wanted[i].Tick * msPerTick) < Math.Abs(delta))
               extra.Add(heard[j++]);
            else Pair(wanted[i++], heard[j++]);
         }
         missing.AddRange(wanted.AsSpan(i));
         extra.AddRange(heard.AsSpan(j));
         if (missing.Count == 1 && extra.Count == 1) Pair(missing[0], extra[0]);
         else { left.AddRange(missing); right.AddRange(extra); }
      }

      // Un accordo può presentare più sostituzioni plausibili allo stesso istante.
      // Attribuire altezza o canale soltanto quando entrambi gli eventi hanno un unico candidato.
      var candidates = new int[left.Count];
      Array.Fill(candidates, -1);
      var uses = new int[right.Count];
      for (int i = 0; i < left.Count; i++)
         for (int j = 0; j < right.Count; j++)
         {
            var e = left[i];
            var a = right[j];
            if ((e.Pitch == a.Pitch || e.Channel == a.Channel) && Math.Abs(e.Tick * msPerTick - a.Start) <= tolerance)
            {
               candidates[i] = candidates[i] == -1 ? j : -2;
               uses[j]++;
            }
         }
      var paired = new bool[right.Count];
      for (int i = 0; i < left.Count; i++)
      {
         int j = candidates[i];
         if (j >= 0 && uses[j] == 1) { Pair(left[i], right[j]); paired[j] = true; }
         else Difference("missing", left[i], null);
      }
      for (int j = 0; j < right.Count; j++)
         if (!paired[j]) Difference("unexpected", null, right[j]);
      return new() { ["matchedCount"] = matched, ["differenceCount"] = differences,
         ["truncated"] = differences > MaxDetail, ["differences"] = rows };
   }
}
