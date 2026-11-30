// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Confronta le riproduzioni della frase prima e dopo la correzione del basso o il ripristino del routing MIDI.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Verifica la revisione musicale sui messaggi ricevuti prima e dopo l'editing in Artist.</summary>
internal static class NoteRevisionCheck
{
   /// <summary>Carica dalla zona indicata il riferimento originale per l'editing o quello già rivisto per il routing.</summary>
   internal static JsonObject ReadBaseline(string path, int startBar, bool revised = false)
   {
      const string prefix = "midi_capture_playback ";
      string line = File.ReadLines(path).Single(line => line.StartsWith(prefix, StringComparison.Ordinal));
      var data = JsonNode.Parse(line[prefix.Length..])!.AsObject();
      Program.Check((int?)data["startBar"] == startBar, "Baseline belongs to the selected region");
      if (revised)
         CheckRevisedScore(data);
      else
         Program.Check((string?)data["status"] == "verified" && (int?)data["comparison"]?["matchedCount"] == 40 &&
            (int?)data["comparison"]?["differenceCount"] == 0, "Baseline matches all 40 reference notes");
      return data;
   }

   /// <summary>Richiede che lo spartito originale differisca solo per la velocity del primo Do del basso.</summary>
   private static void CheckRevisedScore(JsonObject revised)
   {
      var comparison = revised["comparison"]!;
      Program.Check((string?)revised["status"] == "failed" && (string?)revised["reason"] == "playback_mismatch" &&
         (int?)comparison["matchedCount"] == 39 && (int?)comparison["differenceCount"] == 1 &&
         comparison["differences"] is JsonArray { Count: 1 } rows && rows[0] is JsonObject diff &&
         (string?)diff["kind"] == "changed" && diff["fields"] is JsonArray { Count: 1 } fields &&
         (string?)fields[0] == "velocity" && (int?)diff["expected"]?["channel"] == 2 &&
         (int?)diff["expected"]?["pitch"] == 48 && (int?)diff["expected"]?["tick"] == 0 &&
         (int?)diff["expected"]?["velocity"] == 104 && (int?)diff["observed"]?["velocity"] == 96,
         "Only the first bass C differs from the original score, velocity 104 to 96");
   }

   /// <summary>Confronta tutti gli eventi con la cattura iniziale o con la frase già rivista prima del cambio di routing.</summary>
   internal static void Verify(JsonObject baseline, JsonObject revised)
   {
      CheckRevisedScore(revised);
      Program.Check(JsonNode.DeepEquals(baseline["startBar"], revised["startBar"]), "Captures cover the same region");
      bool original = (string?)baseline["status"] == "verified";
      var before = OrderedNotes(baseline);
      var after = OrderedNotes(revised);
      double tolerance = (double)baseline["toleranceMs"]!;
      int targetCount = 0;
      double maxOnsetDelta = 0, maxDurationDelta = 0;
      foreach (var (a, b) in before.Zip(after))
      {
         int channel = (int)a["channel"]!, pitch = (int)a["pitch"]!;
         double onset = (double)a["startMs"]!;
         bool target = channel == 2 && pitch == 48 && Math.Abs(onset) <= tolerance;
         int velocity = (int)a["velocity"]!;
         if (target)
         {
            targetCount++;
            if (velocity != (original ? 104 : 96))
               throw new InvalidDataException("Unexpected first bass C velocity in the reference capture.");
         }
         if (channel != (int)b["channel"]! || pitch != (int)b["pitch"]! || (int)b["velocity"]! != (target ? 96 : velocity))
            throw new InvalidDataException($"Unexpected note change at channel {channel}, pitch {pitch}, onset {onset} ms.");
         maxOnsetDelta = Math.Max(maxOnsetDelta, Math.Abs(onset - (double)b["startMs"]!));
         maxDurationDelta = Math.Max(maxDurationDelta, Math.Abs((double)a["durationMs"]! - (double)b["durationMs"]!));
      }
      string result = original ? "24 chords and 15 other bass notes preserved" : "40/40 revised notes preserved after routing";
      Program.Check(targetCount == 1 && maxOnsetDelta <= tolerance && maxDurationDelta <= tolerance,
         $"Across takes: {result}, max onset/duration delta {maxOnsetDelta:F2}/{maxDurationDelta:F2} ms");
   }

   private static JsonNode[] OrderedNotes(JsonObject capture)
   {
      var notes = capture["notes"]!.AsArray().OfType<JsonObject>().ToArray();
      Program.Check((string?)capture["source"] == "CubaseMCP Playback" && (int?)capture["bpm"] == 120 &&
         (double?)capture["toleranceMs"] == 60 && (bool?)capture["notesTruncated"] == false &&
         (int?)capture["unmatchedOn"] == 0 && (int?)capture["unmatchedOff"] == 0 &&
         notes.Length == 40 && notes.Count(n => (int?)n["channel"] == 1) == 24 &&
         notes.Count(n => (int?)n["channel"] == 2) == 16, "Complete two-voice playback at 120 BPM");
      return notes.OrderBy(n => (int)n["channel"]!).ThenBy(n => (int)n["pitch"]!).ThenBy(n => (double)n["startMs"]!).ToArray();
   }
}
