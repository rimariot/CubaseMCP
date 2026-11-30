// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-30
// Pubblica gli schemi MCP della composizione, della registrazione e della rilettura.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Collections.Immutable;
using System.Text.Json.Nodes;

namespace CubaseMCP.Midi;

/// <summary>Contratti musicali esposti a Codex; tutti gli schemi oggetto rifiutano proprietà estranee.</summary>
internal static class ComposerSchema
{
   /// <summary>Scale dichiarate, nello stesso ordine, dai contratti MCP pubblicati dalla 1.0.0.</summary>
   internal static readonly ImmutableArray<string> ScaleNames = ["major", "natural_minor", "dorian", "mixolydian"];

   /// <summary>Descrive gli argomenti, le precondizioni e gli effetti del singolo comando.</summary>
   internal static JsonObject Definition(string name)
   {
      var track = Object(new()
      {
         ["channel"] = Integer(1, 16), ["role"] = Choices(["chords", "bass", "arpeggio", "melody", "drums"]),
         ["pattern"] = new JsonObject { ["type"] = "string", ["pattern"] = "^[.xX]{16}$",
            ["description"] = "Sixteen sixteenths per bar. Dot rests, x plays and X accents." },
         ["velocity"] = Integer(1, 127), ["gateSteps"] = Integer(1, 16), ["octave"] = Integer(-3, 3), ["drumNote"] = Integer(0, 127)
      }, ["channel", "role", "pattern"]);
      var score = Object(new() { ["root"] = Integer(0, 127), ["scale"] = Choices(ScaleNames),
         ["progression"] = ArrayOf(Integer(1, 7), 8), ["tracks"] = ArrayOf(track, 16) }, ["root", "scale", "progression", "tracks"]);
      var fields = new JsonObject { ["score"] = score };
      if (name != ComposerSession.Preview)
      {
         fields["context"] = new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 128 };
         fields["startBar"] = Integer(2, 9999);
         fields["targets"] = ArrayOf(new JsonObject { ["type"] = "string", ["minLength"] = 1, ["maxLength"] = 64 }, 16);
      }
      if (name == ComposerSession.Record) fields["confirmed"] = new JsonObject { ["type"] = "boolean", ["const"] = true };
      string description = name switch
      {
         ComposerSession.Preview => "Generate a multitrack 4/4 score at 480 PPQ. Use one scale degree per bar and a unique MIDI channel per voice. Preview all notes without opening ports.",
         ComposerSession.Passive => "Listen only on CubaseMCP Playback. In fixed 4/4, stop in the preceding bar, disarm tracks, turn monitoring and cycle off. Start playback manually within 45 seconds and let it run beyond the phrase. Verifies timing, routing and individual notes. Never starts, stops or locates transport.",
         ComposerSession.Record => "Record the score after explicit confirmation into the supplied armed MIDI track IDs in score order. Use fixed tempo, a clear recording range starting one bar before startBar and dedicated Notes N ports. Stops afterwards. Run midi_readback separately.",
         _ => "Play the recorded range from Cubase, capture notes on CubaseMCP Playback and compare them with the score. Disarm the target tracks and switch their input monitoring off first. Moves and stops transport. Supply track IDs in score order."
      };
      return new() { ["name"] = name, ["description"] = description, ["inputSchema"] = Object(fields, fields.Select(p => p.Key)),
         ["annotations"] = new JsonObject { ["readOnlyHint"] = name is ComposerSession.Preview or ComposerSession.Passive,
            ["destructiveHint"] = name == ComposerSession.Record, ["openWorldHint"] = false } };
   }

   private static JsonObject Integer(int min, int max) => new() { ["type"] = "integer", ["minimum"] = min, ["maximum"] = max };
   private static JsonObject ArrayOf(JsonObject item, int max) => new() { ["type"] = "array", ["items"] = item, ["minItems"] = 1, ["maxItems"] = max };
   private static JsonArray Strings(IEnumerable<string> values) => new(values.Select(s => (JsonNode?)s).ToArray());
   private static JsonObject Choices(IEnumerable<string> values) => new() { ["type"] = "string", ["enum"] = Strings(values) };
   private static JsonObject Object(JsonObject fields, IEnumerable<string> required) =>
      new() { ["type"] = "object", ["properties"] = fields, ["required"] = Strings(required), ["additionalProperties"] = false };
}
