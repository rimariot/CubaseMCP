// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Genera voci MIDI diatoniche, accordi e pattern sulla griglia comune in sedicesimi.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Nota musicale attesa, in tick relativi all’inizio dello spartito.</summary>
internal readonly record struct ScoreNote(int Tick, int Duration, int Channel, int Pitch, int Velocity)
{
   /// <summary>Restituisce la nota secondo il contratto MCP.</summary>
   internal JsonObject ToJson() => new() { ["tick"] = Tick, ["duration"] = Duration, ["channel"] = Channel, ["pitch"] = Pitch, ["velocity"] = Velocity };
}

/// <summary>Compila un grado armonico per misura in 4/4 alla risoluzione di 480 tick per quarto.</summary>
internal sealed record Composition(int Bars, int[] Channels, ScoreNote[] Notes)
{
   /// <summary>Durate del quarto, della misura in 4/4 e del sedicesimo in tick.</summary>
   internal const int Quarter = 480, Bar = Quarter * 4, Step = Quarter / 4;
   /// <summary>Intervalli in semitoni dalla tonica di ciascuna scala.</summary>
   internal static readonly Dictionary<string, int[]> Scales = new(StringComparer.Ordinal)
   {
      ["major"] = [0, 2, 4, 5, 7, 9, 11], ["natural_minor"] = [0, 2, 3, 5, 7, 8, 10],
      ["dorian"] = [0, 2, 3, 5, 7, 9, 10], ["mixolydian"] = [0, 2, 4, 5, 7, 9, 10]
   };

   /// <summary>Genera le note con intervalli semiaperti; tronca la durata al successivo attacco della stessa voce.</summary>
   internal static Composition Compile(JsonNode? input)
   {
      if (input is not JsonObject score || !Only(score, "root", "scale", "progression", "tracks") ||
         !Scales.TryGetValue(Str(score, "scale"), out var scale) || score["progression"] is not JsonArray { Count: >= 1 and <= 8 } progression ||
         score["tracks"] is not JsonArray { Count: >= 1 and <= 16 } tracks) throw Invalid("score");
      int root = Int(score["root"], 0, 127, "root");
      int[] degrees = progression.Select(n => Int(n, 1, 7, "progression") - 1).ToArray();
      var notes = new List<ScoreNote>();
      var channels = new List<int>();
      foreach (var entry in tracks)
      {
         if (entry is not JsonObject t || !Only(t, "channel", "role", "pattern", "velocity", "gateSteps", "octave", "drumNote"))
            throw Invalid("tracks");
         int channel = Int(t["channel"], 1, 16, "channel");
         if (channels.Contains(channel)) throw Invalid("duplicate_channel");
         channels.Add(channel);
         string role = Str(t, "role"), pattern = Str(t, "pattern");
         if (role is not ("chords" or "bass" or "arpeggio" or "melody" or "drums")) throw Invalid("role");
         if (pattern.Length != 16 || pattern.All(c => c == '.') || pattern.Any(c => c is not ('.' or 'x' or 'X'))) throw Invalid("pattern");
         int velocity = Optional(t, "velocity", 1, 127, 88);
         int gate = Optional(t, "gateSteps", 1, 16, 1);
         int octave = Optional(t, "octave", -3, 3, role == "bass" ? -1 : 0);
         int drum = Optional(t, "drumNote", 0, 127, 36);
         if (role != "drums" && t.ContainsKey("drumNote")) throw Invalid("drumNote");
         if (role == "drums" && t.ContainsKey("octave")) throw Invalid("octave");
         int[] hits = Enumerable.Range(0, 16).Where(i => pattern[i] != '.').ToArray();
         for (int bar = 0; bar < degrees.Length; bar++)
         {
            for (int hit = 0; hit < hits.Length; hit++)
            {
               int step = hits[hit];
               int duration = Math.Min(gate, (hit + 1 < hits.Length ? hits[hit + 1] : 16) - step) * Step;
               int voiceCount = role == "chords" ? 3 : 1;
               for (int voice = 0; voice < voiceCount; voice++)
               {
                  int degree = degrees[bar] + (role switch
                  {
                     "chords" => voice * 2, "arpeggio" => hit % 3 * 2, "melody" => hit % 7, _ => 0
                  });
                  int pitch = role == "drums" ? drum : root + 12 * (octave + degree / 7) + scale[degree % 7];
                  if (pitch is < 0 or > 127) throw Invalid("pitch_out_of_range");
                  notes.Add(new(bar * Bar + step * Step, duration, channel, pitch,
                     Math.Min(127, velocity + (pattern[step] == 'X' ? 12 : 0))));
               }
            }
         }
      }
      if (notes.Count > 2048) throw Invalid("score_too_large");
      return new(degrees.Length, channels.ToArray(), notes.OrderBy(n => n.Tick).ThenBy(n => n.Channel).ThenBy(n => n.Pitch).ToArray());
   }

   /// <summary>Prepara l’anteprima di tutte le note con unità e canali espliciti.</summary>
   internal JsonObject Preview() => new() { ["status"] = "verified", ["ppq"] = Quarter, ["bars"] = Bars,
      ["noteCount"] = Notes.Length, ["notes"] = new JsonArray(Notes.Select(n => (JsonNode)n.ToJson()).ToArray()) };

   /// <summary>Verifica che ogni proprietà sia prevista nel contratto.</summary>
   internal static bool Only(JsonObject obj, params string[] names) => obj.All(p => names.Contains(p.Key, StringComparer.Ordinal));
   /// <summary>Legge una proprietà obbligatoria di tipo testo.</summary>
   internal static string Str(JsonObject obj, string key) => obj[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : throw Invalid(key);
   /// <summary>Legge un intero tra i limiti inclusivi indicati.</summary>
   internal static int Int(JsonNode? node, int min, int max, string key) =>
      node is JsonValue v && v.TryGetValue<int>(out var n) && n >= min && n <= max ? n : throw Invalid(key);
   private static int Optional(JsonObject obj, string key, int min, int max, int fallback) =>
      obj.ContainsKey(key) ? Int(obj[key], min, max, key) : fallback;
   /// <summary>Indica al client quale argomento correggere.</summary>
   internal static ArgumentException Invalid(string field) => new("Invalid composition argument: " + field);
}
