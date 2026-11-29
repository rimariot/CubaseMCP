// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Pubblica i contratti per le misure audio, il bilanciamento e il confronto di mastering.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;
using static CubaseMCP.Studio.StudioSchema;

namespace CubaseMCP.Studio;

/// <summary>Definisce gli strumenti MCP per il missaggio e il mastering basati sui riscontri di Cubase.</summary>
internal static class AudioSchema
{
   internal static readonly string[] Names = ["mixing_analyze", "mixing_balance_plan", "supervision_read", "mastering_capture", "mastering_compare", "mastering_chain_plan"];

   /// <summary>Descrive i limiti della finestra, la posizione di misura e gli effetti persistenti.</summary>
   internal static JsonObject Definition(string name)
   {
      var input = new JsonObject { ["context"] = Str(), ["channelId"] = Str(64) };
      string description;
      JsonObject schema;
      switch (name)
      {
         case "mixing_analyze":
            description = "Sample the selected MixConsole channel during existing playback. Report sampled meter maxima, stereo levels, clip flag and a gain-staging estimate against targetDb. Does not move transport.";
            input["durationMs"] = Int(500, 10000);
            input["targetDb"] = Number(-60, 0);
            schema = Obj(input, "context", "channelId", "durationMs", "targetDb");
            break;
         case "mixing_balance_plan":
            description = "Prepare a reversible balance across visible tracks or groups at stopped transport. Supply a normalized Cubase volume (0..1) and/or bipolar pan (-1 left, 0 centre, +1 right) per channel. Run the returned workflow with confirmation.";
            schema = Obj(new() { ["context"] = Str(), ["label"] = Str(), ["channels"] = Array(Obj(new() {
               ["channelId"] = Str(64), ["volume"] = Number(0, 1), ["pan"] = Number(-1, 1) }, "channelId")) }, "context", "label", "channels");
            break;
         case "mastering_compare":
            description = "Compare two saved SuperVision captures in the same project and declared programme scope. Returns measured loudness, true-peak and range differences. Use reference=true for a different programme or channel.";
            schema = Obj(new() { ["before"] = Str(32), ["after"] = Str(32), ["reference"] = new JsonObject { ["type"] = "boolean", ["const"] = true } }, "before", "after");
            break;
         case "mastering_chain_plan":
            description = "Prepare ordered changes to bus volume, EQ, dynamics, stereo tools, saturation, limiting or loaded VST parameters on the measured bus. Use the saved capture ID and live native control names. Run the reversible workflow, then remeasure the same scope.";
            var adjustment = new JsonObject { ["oneOf"] = new JsonArray(
               Obj(new() { ["section"] = Choice("channel"), ["parameter"] = Choice("channel.volume"), ["value"] = Number(0,1) }, "section","parameter","value"),
               Obj(new() { ["section"] = Choice("eq","gate","compressor","tools","saturator","limiter"), ["parameter"] = Str(), ["value"] = Number(0,1) }, "section","parameter","value"),
               Obj(new() { ["slot"] = Str(), ["instance"] = Str(), ["index"] = Int(0,int.MaxValue), ["value"] = Number(0,1) }, "slot","instance","index","value")) };
            schema = Obj(new() { ["measurementId"] = Str(32), ["label"] = Str(), ["adjustments"] = Array(adjustment) }, "measurementId","label","adjustments");
            break;
         default:
            input["insert"] = Int(1, 16);
            input["module"] = Int(1, 32);
            if (name == "supervision_read")
            {
               description = "Read Steinberg SuperVision Loudness results from the selected channel insert via VST DirectAccess. Defaults to the first Loudness module. Returns display units, meter pause state and transport.";
               schema = Obj(input, "context", "channelId", "insert");
            }
            else
            {
               description = "From the stopped cursor, play for durationMs, observe changing SuperVision results, stop and save the measurement. Open the Loudness editor, enable reset on start and hold on stop, and disable cycle. Supply a programme label, LUFS target and dBTP ceiling.";
               input["scope"] = Str();
               input["targetLufs"] = Number(-70, 0);
               input["ceilingDbtp"] = Number(-20, 0);
               input["durationMs"] = Int(3000, 3600000);
               schema = Obj(input, "context", "channelId", "insert", "scope", "targetLufs", "ceilingDbtp", "durationMs");
            }
            break;
      }
      return new() { ["name"] = name, ["description"] = description, ["inputSchema"] = schema,
         ["annotations"] = new JsonObject { ["readOnlyHint"] = name is "mixing_analyze" or "supervision_read" or "mastering_compare",
            ["destructiveHint"] = false, ["openWorldHint"] = false } };
   }
}
