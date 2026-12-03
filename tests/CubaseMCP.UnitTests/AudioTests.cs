// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-03
// Tests native SuperVision result selection, gain constraints, meter freshness and comparison scope.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Studio;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies how native meter evidence is selected, qualified and compared.</summary>
public sealed class AudioTests
{
   /// <summary>Prevents reset floors, relative LU and malformed displays from becoming absolute loudness.</summary>
   [Theory]
   [InlineData(0.0, "-59.0 LUFS", null)]
   [InlineData(0.5, "-3.0 LU", null)]
   [InlineData(0.5, "-∞ LUFS", null)]
   [InlineData(0.5, "-25,4 LUFS", -25.4)]
   public void InterpretsNativeDisplay(double process, string display, double? expected)
   {
      var parameter = new JsonObject { ["available"] = true, ["value"] = process, ["display"] = display };
      Assert.Equal(expected, SuperVision.Metric(parameter, "LUFS"));
   }

   /// <summary>Limits static gain against the peak ceiling, including a master that already exceeds it.</summary>
   [Theory]
   [InlineData(-25.5, -8.23, -18, -1, 7.23, true)]
   [InlineData(-18, -0.2, -16, -1, -0.8, true)]
   [InlineData(-13, -1, -16, -1, -3, false)]
   public void RespectsBothMasteringTargets(double integrated, double peak, double target, double ceiling, double gain, bool limited)
   {
      var result = AudioSession.Assess(integrated, peak, target, ceiling);
      Assert.Equal(gain, (double)result["suggestedStaticGainDb"]!);
      Assert.Equal(limited, (bool)result["peakLimited"]!);
      Assert.True((bool)result["remeasureRequired"]!);
   }

   /// <summary>Requires a new numeric callback and suppresses positive gain on an observed clip.</summary>
   [Fact]
   public void RejectsHeldLevelsAndPreservesClip()
   {
      var window = new AudioSession.MeterWindow();
      static JsonArray Row(long time, string display, double clip) => new(
         new JsonObject { ["parameter"] = "meters.vu", ["available"] = true, ["sampleTimeMs"] = time, ["display"] = display },
         new JsonObject { ["parameter"] = "meters.clip", ["available"] = true, ["value"] = clip });
      window.Observe(Row(10, "-2", 1), true);
      window.Observe(Row(10, "-2", 0), false);
      window.Observe(Row(11, "-oo", 0), false);
      Assert.Equal("unknown", (string?)window.Result(-12)["status"]);
      window.Observe(Row(12, "-18,5", 0), false);
      var result = window.Result(-12);
      Assert.Equal(1, (int)result["samples"]!);
      Assert.Equal(-18.5, (double)result["sampledMaxDb"]!);
      Assert.Equal(0, (double)result["suggestedGainDb"]!);
   }

   /// <summary>Requires an explicit reference comparison for different programmes or measurement points.</summary>
   [Fact]
   public void ChecksComparisonScope()
   {
      var a = new JsonObject { ["context"] = "project", ["declaredScope"] = "bars 1-9", ["channelId"] = "out",
         ["source"] = "SuperVision/DirectAccess", ["unit"] = "LUFS", ["polls"] = 3, ["changedPolls"] = 2,
         ["startCursor"] = new JsonObject { ["time"] = "1.1.1.0", ["format"] = "bars" }, ["requestedDurationMs"] = 16000,
         ["slot"] = "insert.15", ["module"] = 2, ["instance"] = "meter",
         ["integratedLufs"] = -18.7, ["truePeakDbtp"] = -2.0, ["freshness"] = "changes_observed_during_pass" };
      var b = (JsonObject)a.DeepClone();
      b["channelId"] = "reference";
      b["integratedLufs"] = -16.2;
      Assert.Equal("measurement_scope_mismatch", (string?)AudioSession.Compare(a,b,false)["reason"]);
      Assert.Equal(2.5, (double)AudioSession.Compare(a,b,true)["integratedDeltaLu"]!);
      b["context"] = "another project";
      Assert.Equal("context_mismatch", (string?)AudioSession.Compare(a,b,true)["reason"]);
   }

   /// <summary>Skips level-module and reference controls and reads both results from the selected Loudness module.</summary>
   [Fact]
   public void ResolvesResultsByModuleAndUnit()
   {
      var titles = new[] { ("Module Type 1","Level"), ("True Peak","-2.1 dB"), ("Module Type 2","Loudness"),
         ("Unit","LUFS"), ("Ref. Integrated","-23 LUFS"), ("Ref. True Peak","-1.00 dB"), ("True Peak","-8.23 dB"), ("Integrated","-25.4 LUFS"),
         ("Short-Term","-28.5 LUFS"), ("Range","6.7 LU"), ("Module Type 3","Level") };
      JsonObject Call(string name, JsonObject args)
      {
         if (name == "vst_slots") return new() { ["slots"] = new JsonArray(new JsonObject { ["slot"] = "insert.15",
            ["instance"] = "abc", ["name"] = "SuperVision", ["vendor"] = "Steinberg Media Technologies", ["parameterCount"] = titles.Length }) };
         var page = new JsonArray();
         for (int i = (int)args["offset"]!; i < Math.Min(titles.Length,(int)args["offset"]! + 8); ++i)
            page.Add((JsonNode)new JsonObject { ["available"] = true, ["index"] = i, ["binding"] = "tag" + i, ["title"] = titles[i].Item1,
               ["display"] = titles[i].Item2, ["value"] = 0.5 });
         return new() { ["parameters"] = page };
      }
      var args = new JsonObject { ["channelId"] = "out", ["insert"] = 15 };
      var reading = SuperVision.Read(args, Call);
      Assert.Equal(2, (int)reading["module"]!);
      Assert.Equal(-25.4, (double)reading["integratedLufs"]!);
      Assert.Equal(-8.23, (double)reading["truePeakDbtp"]!);
      args["module"] = 1;
      Assert.Equal("loudness_module_unavailable", Assert.Throws<StudioFault>(() => SuperVision.Read(args, Call)).Message);
   }

   /// <summary>Stops playback on cancellation and rejects frozen nonzero values reported by a closed editor.</summary>
   [Theory]
   [InlineData(false)]
   [InlineData(true)]
   public void StopsOnUnverifiedCapture(bool cancelDuringRead)
   {
      using var cancellation = new CancellationTokenSource();
      bool playing = false;
      int stops = 0;
      var titles = new[] { ("Module Type 1", "Loudness"), ("Auto-Reset 1", "On"), ("Auto-Pause 1", "On"),
         ("Unit", "LUFS"), ("True Peak", "-2.00 dB"), ("Integrated", "-18.0 LUFS") };
      JsonObject Call(string name, JsonObject args)
      {
         if (name == "vst_slots") return new() { ["slots"] = new JsonArray(new JsonObject { ["slot"] = "insert.1",
            ["name"] = "SuperVision", ["vendor"] = "Steinberg Media Technologies", ["parameterCount"] = titles.Length, ["instance"] = "a" }) };
         if (name == "vst_parameters")
         {
            if (playing && cancelDuringRead) cancellation.Cancel();
            var page = new JsonArray();
            for (int i = (int)args["offset"]!; i < titles.Length; i++)
               page.Add((JsonNode)new JsonObject { ["index"] = i, ["title"] = titles[i].Item1, ["display"] = titles[i].Item2,
                  ["binding"] = "tag" + i, ["available"] = true, ["value"] = 0.5 });
            return new() { ["parameters"] = page };
         }
         if (name == "transport_play") playing = true;
         if (name == "transport_stop") { playing = false; stops++; }
         return new() { ["playing"] = playing, ["stopped"] = !playing, ["recording"] = false, ["cycle"] = false, ["cursor"] = "1.1" };
      }
      var args = new JsonObject { ["insert"] = 1, ["channelId"] = "out", ["durationMs"] = 120 };
      if (cancelDuringRead)
         Assert.Throws<OperationCanceledException>(() => AudioSession.Capture(args, Call, Call, cancellation.Token));
      else
         Assert.Equal("no_live_supervision_updates", Assert.Throws<StudioFault>(() => AudioSession.Capture(args, Call, Call, cancellation.Token)).Message);
      Assert.False(playing);
      Assert.Equal(1, stops);
   }
}
