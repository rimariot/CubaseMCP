// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Replays the archived Ring05 captures and checks the evidence required for a mastering comparison.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks archived SuperVision captures and independent MixConsole evidence offline.</summary>
public sealed class Ring05MeasurementTests
{
   private static JsonObject Read(string pass)
   {
      string name = $"Audio.ring05-{pass}.json";
      using var file = typeof(Ring05MeasurementTests).Assembly.GetManifestResourceStream(name)
         ?? throw new FileNotFoundException(name);
      return JsonNode.Parse(file)!.AsObject();
   }

   private static void Rejected(JsonObject result, string reason)
   {
      Assert.Equal("failed", (string?)result["status"]);
      Assert.Equal(reason, (string?)result["reason"]);
      Assert.False(result.ContainsKey("integratedDeltaLu"));
      Assert.False(result.ContainsKey("truePeakDeltaDb"));
      Assert.False(result.ContainsKey("rangeDeltaLu"));
   }

   /// <summary>Checks the measured levels, B minus A and the acquisition conditions of both passes.</summary>
   [Fact]
   public void ComparesArchivedPostFaderPassesWithTheirObservedStops()
   {
      var result = AudioSession.Compare(Read("a"), Read("b"), false);
      Assert.Equal("verified", (string?)result["status"]);
      Assert.Equal("same_declared_scope", (string?)result["comparison"]);
      Assert.Equal(-3.5, (double)result["integratedDeltaLu"]!);
      Assert.Equal(-3.60, (double)result["truePeakDeltaDb"]!);
      Assert.Equal(0, (double)result["rangeDeltaLu"]!);
      Assert.Equal("LU", (string?)result["deltaUnits"]!["integratedDeltaLu"]);
      Assert.Equal("dB", (string?)result["deltaUnits"]!["truePeakDeltaDb"]);
      foreach (var (key, integrated, peak, stop, lastChange) in new[] {
         ("before", -25.4, -8.24, "9. 2. 1. 33", 16103), ("after", -28.9, -11.84, "9. 1. 4. 99", 16027) })
      {
         var pass = result[key]!;
         Assert.Equal("SuperVision/DirectAccess", (string?)pass["source"]);
         Assert.Equal("Ring05 / 120 BPM / from bar 1", (string?)pass["declaredScope"]);
         Assert.Equal(integrated, (double)pass["integratedLufs"]!);
         Assert.Equal(peak, (double)pass["truePeakDbtp"]!);
         Assert.Equal("LUFS", (string?)pass["units"]!["integratedLufs"]);
         Assert.Equal("dBTP", (string?)pass["units"]!["truePeakDbtp"]);
         var point = pass["chainPoint"]!;
         Assert.Equal("604DE95A858E93754BEA0BE43A9D6B2", (string?)point["channelId"]);
         Assert.Equal("insert.15", (string?)point["slot"]);
         Assert.Equal(2, (int)point["module"]!);
         Assert.Equal("Stereo Out", (string?)point["documentedPlacement"]!["channelName"]);
         Assert.Equal("post_fader", (string?)point["documentedPlacement"]!["faderPosition"]);
         Assert.Equal("docs/VERIFICA_0.9.md", (string?)point["documentedPlacement"]!["source"]);
         var window = pass["window"]!;
         Assert.Equal("1. 1. 1.  0", (string?)window["startCursor"]!["time"]);
         Assert.Equal(16_000, (int)window["requestedDurationMs"]!);
         Assert.Equal(stop, (string?)window["observedStopCursor"]!["time"]);
         Assert.Equal("changes_observed_during_pass", (string?)pass["freshness"]);
         Assert.Equal(49, (int)pass["polls"]!);
         Assert.Equal(34, (int)pass["changedPolls"]!);
         Assert.Equal(lastChange, (int)pass["lastChangeMs"]!);
      }
   }

   /// <summary>Rejects a different start or requested duration, including in reference mode.</summary>
   [Theory]
   [InlineData(true, false)]
   [InlineData(true, true)]
   [InlineData(false, false)]
   [InlineData(false, true)]
   public void RejectsDifferentWindows(bool changeStart, bool reference)
   {
      var b = Read("b");
      if (changeStart) b["startCursor"]!["time"] = "2. 1. 1.  0";
      else b["requestedDurationMs"] = 15_000;
      Rejected(AudioSession.Compare(Read("a"), b, reference), "measurement_scope_mismatch");
   }

   /// <summary>A moving channel meter cannot establish freshness of the held Loudness display.</summary>
   [Fact]
   public void FrozenSuperVisionDisplayCannotUseMixConsoleUpdates()
   {
      var closed = Read("closed-editor");
      var meter = DawMeterReport.MixConsole(closed["mixConsolePlayback"]!.AsObject());
      Assert.Equal("MixConsole/meter_callback", (string?)meter["source"]);
      Assert.Equal("new_numeric_callbacks", (string?)meter["freshness"]);
      Assert.Equal(2, (int)meter["samples"]!);
      Assert.Equal(-12, (double)meter["sampledMaxDb"]!);
      Assert.Equal("dB", (string?)meter["units"]!["sampledMaxDb"]);
      Assert.Equal("meters", (string?)meter["chainPoint"]!["section"]);
      Assert.Equal(1286, (int)meter["window"]!["elapsedDurationMs"]!);
      Assert.Equal("unknown", (string?)closed["capture"]!["status"]);
      Assert.Equal("no_live_supervision_updates", (string?)closed["capture"]!["reason"]);
      var held = closed["heldWhilePlaying"]!.AsObject();
      Assert.Equal(-28.6, (double)held["integratedLufs"]!);
      Assert.Equal(-11.56, (double)held["truePeakDbtp"]!);
      Rejected(AudioSession.Compare(Read("a"), held, false), "unverified_measurement");
   }

   /// <summary>A freshness label cannot override the absence of observed changes in either pass.</summary>
   [Theory]
   [InlineData("a")]
   [InlineData("b")]
   public void RequiresObservedChangesOnBothPasses(string frozen)
   {
      var a = Read("a");
      var b = Read("b");
      (frozen == "a" ? a : b)["changedPolls"] = 0;
      Rejected(AudioSession.Compare(a, b, true), "unverified_measurement");
   }

   /// <summary>Prevents relative loudness or a channel meter reading from entering the absolute comparison.</summary>
   [Theory]
   [InlineData("unit", "LU")]
   [InlineData("source", "MixConsole/meter_callback")]
   public void RejectsIncompatibleUnitsOrSources(string field, string value)
   {
      var b = Read("b");
      b[field] = value;
      Rejected(AudioSession.Compare(Read("a"), b, false), "incompatible_measurement_source_or_unit");
   }

   /// <summary>Retains legacy captures and uses a fader position only when documented.</summary>
   [Fact]
   public void DistinguishesDocumentedPlacementFromTheInsertNumber()
   {
      var a = Read("a");
      var b = Read("b");
      b["chainPoint"]!["documentedPlacement"]!["faderPosition"] = "pre_fader";
      Rejected(AudioSession.Compare(a, b, false), "measurement_scope_mismatch");
      a.Remove("chainPoint");
      b.Remove("chainPoint");
      var result = AudioSession.Compare(a, b, false);
      Assert.Equal("verified", (string?)result["status"]);
      var point = result["after"]!["chainPoint"]!;
      Assert.Equal("insert.15", (string?)point["slot"]);
      Assert.Null(point["documentedPlacement"]);
   }
}
