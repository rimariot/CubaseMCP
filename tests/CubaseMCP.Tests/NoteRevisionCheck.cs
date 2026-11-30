// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Confronta le due riproduzioni della frase e verifica la correzione della sola velocity del primo Do del basso.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Verifica la revisione musicale sui messaggi ricevuti prima e dopo l'editing in Artist.</summary>
internal static class NoteRevisionCheck
{
   /// <summary>Carica dal verbale la sola cattura completa della frase iniziale nella zona indicata.</summary>
   internal static JsonObject ReadBaseline(string path, int startBar)
   {
      const string prefix = "midi_capture_playback ";
      string line = File.ReadLines(path).Single(line => line.StartsWith(prefix, StringComparison.Ordinal));
      var data = JsonNode.Parse(line[prefix.Length..])!.AsObject();
      Program.Check((string?)data["status"] == "verified" && (int?)data["startBar"] == startBar &&
         (int?)data["comparison"]?["matchedCount"] == 40 && (int?)data["comparison"]?["differenceCount"] == 0,
         "Baseline matches all 40 reference notes in the selected region");
      return data;
   }

   /// <summary>Verifica lo scarto dallo spartito e confronta separatamente tutti gli eventi delle due catture.</summary>
   internal static void Verify(JsonObject baseline, JsonObject revised)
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

      var before = OrderedNotes(baseline);
      var after = OrderedNotes(revised);
      double tolerance = (double)baseline["toleranceMs"]!;
      int changes = 0;
      double maxOnsetDelta = 0, maxDurationDelta = 0;
      foreach (var (a, b) in before.Zip(after))
      {
         int channel = (int)a["channel"]!, pitch = (int)a["pitch"]!;
         double onset = (double)a["startMs"]!;
         bool target = channel == 2 && pitch == 48 && Math.Abs(onset) <= tolerance;
         if (target) changes++;
         if (channel != (int)b["channel"]! || pitch != (int)b["pitch"]! ||
            (target ? (int)a["velocity"]! != 104 || (int)b["velocity"]! != 96 : (int)a["velocity"]! != (int)b["velocity"]!))
            throw new InvalidDataException($"Unexpected note change at channel {channel}, pitch {pitch}, onset {onset} ms.");
         maxOnsetDelta = Math.Max(maxOnsetDelta, Math.Abs(onset - (double)b["startMs"]!));
         maxDurationDelta = Math.Max(maxDurationDelta, Math.Abs((double)a["durationMs"]! - (double)b["durationMs"]!));
      }
      Program.Check(changes == 1 && maxOnsetDelta <= tolerance && maxDurationDelta <= tolerance,
         $"Across takes: 24 chords and 15 other bass notes preserved, max onset/duration delta {maxOnsetDelta:F2}/{maxDurationDelta:F2} ms");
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
