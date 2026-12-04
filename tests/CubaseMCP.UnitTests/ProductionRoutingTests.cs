// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-04
// Last-Modified: 2026-12-04
// Tests read-only take preparation for the four voices of the Neon Dreams r4 score.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks unique destinations, incomplete observations and isolation from recording operations.</summary>
public sealed class ProductionRoutingTests
{
   private static JsonObject Track(int channel) => new()
   {
      ["channelId"] = $"id-{channel}", ["name"] = "Synth", ["midi"] = true, ["armed"] = false, ["monitor"] = false,
      ["routing"] = new JsonObject { ["input"] = $"CubaseMCP Notes {channel}", ["output"] = "CubaseMCP Playback", ["channel"] = channel.ToString() }
   };

   private static (MusicalDocument Document, ProductionBlueprint Blueprint) NeonDreamsR4()
   {
      var token = TestContext.Current.CancellationToken;
      var (source, plan) = ProductionPreviewTests.ReadProduction("neon-dreams-32-r2");
      var r3 = ProductionPreview.CompleteNeonDreams(source, plan, token);
      var r4 = ProductionPreview.ReviseNeonDreams(r3["document"]!.Deserialize(MusicJsonContext.Default.MusicalDocument)!,
         r3["blueprint"]!.Deserialize(BlueprintJsonContext.Default.ProductionBlueprint)!, token);
      return (r4["document"]!.Deserialize(MusicJsonContext.Default.MusicalDocument)!,
         r4["blueprint"]!.Deserialize(BlueprintJsonContext.Default.ProductionBlueprint)!);
   }

   /// <summary>Checks every note scheduled for recording against the four voices of the archived revision.</summary>
   [Fact]
   public void FullTakePreservesAllFourVoicesAndTheirAbsoluteTicks()
   {
      var (document, plan) = NeonDreamsR4();
      var take = ProductionRouting.CompileFullTake(document, plan);
      Assert.Equal(112, take.Bars);
      Assert.Equal([1, 2, 3, 4], take.Channels);
      Assert.Equal([336, 366, 312, 448], take.Channels.Select(c => take.Notes.Count(n => n.Channel == c)));
      var preview = DocumentReview.Preview(document, TestContext.Current.CancellationToken);
      var expected = preview.Events.Select(n => new ScoreNote(n.Tick, n.DurationTicks, n.Channel, n.Pitch, n.Velocity));
      Assert.Equal(expected.OrderBy(n => n.Tick).ThenBy(n => n.Channel).ThenBy(n => n.Pitch), take.Notes);
   }

   /// <summary>Rejects a scoped recording or verification stage before the whole song can reach the sequencer.</summary>
   [Theory]
   [InlineData("record")]
   [InlineData("verify")]
   public void PartialBlueprintCannotAuthorizeFullTake(string stageId)
   {
      var (document, plan) = NeonDreamsR4();
      var stages = plan.Stages.Select(stage => stage.Id == stageId
         ? stage with { PartIds = ["intro.pad"], ExpectedNotes = document.Notes.Count(n => n.PartId == "intro.pad") }
         : stage).ToArray();
      Assert.Equal("full_take_scope_required", Assert.Throws<ArgumentException>(() =>
         ProductionRouting.CompileFullTake(document, plan with { Stages = stages })).Message);
   }

   private static async Task<JsonObject> Inspect(string scenario)
   {
      var (document, plan) = NeonDreamsR4();
      var tracks = new JsonArray(Track(2), Track(1), Track(4), Track(3));
      var target = tracks[3]!;
      switch (scenario)
      {
         case "missing": tracks.RemoveAt(3); break;
         case "ambiguous":
            var duplicate = Track(3);
            duplicate["channelId"] = "second-lead";
            tracks.Add((JsonNode)duplicate);
            break;
         case "wrong_output": target["routing"]!["output"] = "Unassigned"; break;
         case "wrong_channel": target["routing"]!["channel"] = "4"; break;
         case "unknown_input": target["routing"]!["input"] = null; break;
         case "extra_return": tracks.Add((JsonNode)Track(5)); break;
      }

      var calls = new List<string>();
      Task<JsonObject> Read(string name, JsonObject args)
      {
         calls.Add(name);
         var reply = new JsonObject { ["status"] = "verified", ["context"] = "mapping" };
         switch (name)
         {
            case "project_discover": break;
            case "project_track_inventory":
               Assert.Equal("mapping", (string?)args["context"]);
               Assert.Equal("tracks", (string?)args["view"]);
               reply["status"] = "partial";
               reply["reason"] = "current_bank_only";
               break;
            case "midi_list_devices":
               var outputs = new JsonArray(Enumerable.Range(1, 4)
                  .Select(c => (JsonNode)new JsonObject { ["name"] = $"CubaseMCP Notes {c}" }).ToArray());
               if (scenario == "missing_port") outputs.RemoveAt(2);
               if (scenario == "ambiguous_port") outputs.Add(outputs[2]!.DeepClone());
               reply = new JsonObject { ["outputs"] = outputs, ["inputs"] = new JsonArray(new JsonObject { ["name"] = "CubaseMCP Playback" }), ["errors"] = new JsonArray() };
               break;
            case "transport_state":
               reply["observed"] = new JsonObject { ["stopped"] = true, ["recording"] = false, ["cycle"] = false, ["bpm"] = scenario == "tempo" ? 120 : 110 };
               break;
            case "midi_record_targets":
               if (calls.Count == 6 && scenario == "context") reply["context"] = "different";
               if (calls.Count == 6 && scenario == "changed") target["routing"]!["channel"] = "1";
               reply["observed"] = new JsonObject { ["tracks"] = tracks.DeepClone(), ["complete"] = scenario != "partial" };
               break;
            default: throw new InvalidOperationException("Unexpected operation: " + name);
         }
         return Task.FromResult(reply);
      }
      var result = await ProductionRouting.Inspect(document, plan, "mapping", Read);
      Assert.Equal(["project_discover", "midi_record_targets", "project_track_inventory", "midi_list_devices", "transport_state", "midi_record_targets"], calls);
      return result;
   }

   /// <summary>Prepares only the four ordered IDs even when tracks have the same display name and are disarmed.</summary>
   [Fact]
   public async Task FourUniqueRoutesPrepareTheRoutingList()
   {
      var result = await Inspect("complete");
      Assert.Equal("prepared", (string?)result["status"]);
      Assert.Equal(["id-1", "id-2", "id-3", "id-4"], result["targets"]!.AsArray().Select(n => (string?)n));
      Assert.Equal(["pad", "bass", "lead", "arp"], result["voices"]!.AsArray().Select(n => (string?)n!["voiceId"]));
   }

   /// <summary>Withholds the entire target list when any voice has a missing, ambiguous or unverified destination.</summary>
   [Theory]
   [InlineData("missing", "target_missing", 0)]
   [InlineData("ambiguous", "target_ambiguous", 2)]
   [InlineData("wrong_output", "output_or_channel_mismatch", 1)]
   [InlineData("wrong_channel", "output_or_channel_mismatch", 1)]
   [InlineData("partial", "target_bank_incomplete", 1)]
   [InlineData("context", "context_unverified", 0)]
   [InlineData("changed", "targets_changed", 0)]
   [InlineData("unknown_input", "target_identity_or_input_unverified", 0)]
   [InlineData("missing_port", "send_port_missing", 1)]
   [InlineData("ambiguous_port", "send_port_ambiguous", 1)]
   public async Task UnresolvedLeadBlocksPreparation(string scenario, string reason, int candidates)
   {
      var result = await Inspect(scenario);
      Assert.Equal("blocked", (string?)result["status"]);
      Assert.Null(result["targets"]);
      var lead = result["voices"]!.AsArray().Single(n => (string?)n!["voiceId"] == "lead")!;
      Assert.Equal(reason, (string?)lead["reason"]);
      Assert.Equal(candidates, lead["candidates"]!.AsArray().Count);
   }

   /// <summary>Keeps observed voice routes separate from blockers that apply to the whole take.</summary>
   [Theory]
   [InlineData("tempo", "tempo_mismatch_or_unavailable")]
   [InlineData("extra_return", "other_tracks_not_isolated")]
   public async Task GlobalBlockerWithholdsTargets(string scenario, string reason)
   {
      var result = await Inspect(scenario);
      Assert.Null(result["targets"]);
      Assert.Contains(result["blockers"]!.AsArray(), b => (string?)b == reason);
      Assert.All(result["voices"]!.AsArray(), v => Assert.Equal("verified", (string?)v!["status"]));
   }
}
