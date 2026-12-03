// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Descrive unità, punto della catena e finestra delle letture SuperVision e MixConsole.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Qualifica le letture della DAW conservando i campi delle acquisizioni originali.</summary>
internal static class DawMeterReport
{
   /// <summary>Descrive il modulo Loudness e distingue la posizione documentata dai dati letti via DirectAccess.</summary>
   internal static JsonObject SuperVision(JsonObject reading)
   {
      var report = (JsonObject)reading.DeepClone();
      report["units"] = new JsonObject { ["integratedLufs"] = "LUFS", ["truePeakDbtp"] = "dBTP",
         ["shortTermLufs"] = "LUFS", ["momentaryLufs"] = "LUFS", ["rangeLu"] = "LU" };
      report["chainPoint"] = new JsonObject { ["channelId"] = (string?)reading["channelId"],
         ["slot"] = (string?)reading["slot"], ["instance"] = (string?)reading["instance"], ["module"] = (int?)reading["module"],
         ["documentedPlacement"] = reading["chainPoint"]?["documentedPlacement"]?.DeepClone() };
      report["window"] = reading["requestedDurationMs"] is null ? null : new JsonObject
      {
         ["startCursor"] = reading["startCursor"]?.DeepClone(),
         ["requestedDurationMs"] = (int?)reading["requestedDurationMs"],
         ["observedStopCursor"] = reading["transport"]?["cursor"]?.DeepClone()
      };
      return report;
   }

   /// <summary>Identifica il meter del canale e la finestra effettiva dei callback numerici datati.</summary>
   internal static JsonObject MixConsole(JsonObject reading)
   {
      var report = (JsonObject)reading.DeepClone();
      report["units"] = new JsonObject { ["sampledMaxDb"] = "dB", ["leftSampledMaxDb"] = "dB", ["rightSampledMaxDb"] = "dB" };
      report["chainPoint"] = new JsonObject { ["channelId"] = (string?)reading["channelId"], ["section"] = "meters" };
      report["window"] = new JsonObject { ["startCursor"] = reading["start"]?.DeepClone(),
         ["observedEndCursor"] = reading["end"]?.DeepClone(), ["elapsedDurationMs"] = reading["durationMs"]?.DeepClone() };
      report["freshness"] = (int?)reading["samples"] > 0 ? "new_numeric_callbacks" : "no_fresh_numeric_level";
      return report;
   }
}
