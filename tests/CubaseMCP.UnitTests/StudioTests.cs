// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Tests selective snapshot restore, drift detection and durable workflow recovery.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Studio;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks snapshot selection, compare-and-set writes and recovery after ambiguous feedback.</summary>
public sealed class StudioTests : IDisposable
{
   private readonly string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
   private readonly Host host = new();
   private JsonObject Run(string name, JsonObject args) =>
      new StudioSession(new BridgeProbe(host), new StudioStore(directory)).Run(name, args, TestContext.Current.CancellationToken);

   private static JsonObject Target(string key) => new() { ["channelId"] = "track", ["section"] = "channel", ["parameter"] = key };
   private JsonObject Capture(string label) => Run("snapshot_capture", new() { ["context"] = "project", ["label"] = label,
      ["targets"] = new JsonArray(Target("channel.pan"), Target("channel.volume")) })["snapshot"]!.AsObject();

   private string Plan() => (string)Run("workflow_plan", new() { ["context"] = "project", ["label"] = "Test",
      ["steps"] = new JsonArray(new JsonObject { ["target"] = Target("channel.pan"), ["value"] = 0.75 },
         new JsonObject { ["target"] = Target("channel.volume"), ["value"] = 0.25 }) })["workflow"]!["id"]!;

   /// <summary>Restores one parameter and leaves another changed value intact across server restarts.</summary>
   [Fact]
   public void RestoresOnlyNamedKeys()
   {
      var a = Capture("A");
      host.Values["channel.pan"] = 0.75;
      host.Values["channel.volume"] = 0.25;
      var b = Capture("B");
      var diff = Run("snapshot_compare", new() { ["left"] = (string?)a["id"], ["right"] = (string?)b["id"] });
      Assert.All(diff["differences"]!.AsArray(), row => Assert.Equal("changed", (string?)row!["change"]));
      var args = new JsonObject { ["id"] = (string?)a["id"], ["context"] = "project", ["confirmed"] = true,
         ["keys"] = new JsonArray((JsonNode?)"track/channel/channel.pan") };
      var result = Run("snapshot_restore", args);
      Assert.Equal("verified", (string?)result["workflow"]?["phase"]);
      Assert.Equal(0.5, host.Values["channel.pan"]);
      Assert.Equal(0.25, host.Values["channel.volume"]);
      Assert.Single(result["verification"]!["checks"]!.AsArray());
      args["context"] = "another-project";
      Assert.Equal("stale_context", (string?)Run("snapshot_restore", args)["reason"]);
      Assert.Equal(1, host.Writes);
   }

   /// <summary>Rolls back only verified writes and preserves the external change that stopped execution.</summary>
   [Fact]
   public void RecoversFromPartialFailure()
   {
      var id = Plan();
      var run = new JsonObject { ["id"] = id, ["confirmed"] = true, ["maxSteps"] = 1 };
      Assert.Equal("paused", (string?)Run("workflow_run", run)["workflow"]?["phase"]);
      host.Values["channel.volume"] = 0.1;
      Assert.Equal("precondition_changed", (string?)Run("workflow_run", run)["reason"]);
      var recover = new JsonObject { ["id"] = id, ["action"] = "rollback", ["confirmed"] = true };
      host.Values["channel.pan"] = 0.9;
      Assert.Equal("rollback_conflict", (string?)Run("workflow_recover", recover)["reason"]);
      Assert.Equal(0.9, host.Values["channel.pan"]);
      host.Values["channel.pan"] = 0.75;
      Assert.Equal("rolled_back", (string?)Run("workflow_recover", recover)["workflow"]?["phase"]);
      Assert.Equal(0.5, host.Values["channel.pan"]);
      Assert.Equal(0.1, host.Values["channel.volume"]);
      Assert.Equal(2, host.Writes);
   }

   /// <summary>Reconciles an applied write with a lost reply and resumes without sending it twice.</summary>
   [Fact]
   public void ResumesUnknownWriteInNewSession()
   {
      string id = Plan();
      host.LoseReply = true;
      var result = Run("workflow_run", new() { ["id"] = id, ["confirmed"] = true });
      Assert.Equal("unknown", (string?)result["status"]);
      Assert.Equal("in_flight", (string?)result["workflow"]?["steps"]?[0]?["state"]);
      var finish = Run("workflow_recover", new() { ["id"] = id, ["confirmed"] = true, ["action"] = "resume" });
      Assert.Equal("verified", (string?)finish["workflow"]?["phase"]);
      Assert.Equal(2, host.Writes);
   }

   /// <summary>Detects a value that changes after its own readback while a later step is running.</summary>
   [Fact]
   public void VerifiesEarlierStepsAgainAtCompletion()
   {
      string id = Plan();
      host.ChangePanAfterVolume = true;
      var result = Run("workflow_run", new() { ["id"] = id, ["confirmed"] = true });
      Assert.Equal("final_readback_changed", (string?)result["reason"]);
      Assert.False((bool)result["verification"]!["checks"]![0]!["matches"]!);
      Assert.True((bool)result["verification"]!["checks"]![1]!["matches"]!);
      Assert.Equal("partial", (string?)Run("workflow_status", new() { ["id"] = id })["workflow"]?["phase"]);
   }

   /// <summary>Rejects paths, duplicate keys and missing authorization before mutating the DAW.</summary>
   [Fact]
   public void RejectsInvalidRequests()
   {
      Assert.Equal("invalid_id", (string?)Run("snapshot_get", new() { ["id"] = "../x" })["reason"]);
      var a = Capture("A");
      var args = new JsonObject { ["id"] = (string?)a["id"], ["context"] = "project" };
      Assert.Equal("invalid_arguments", (string?)Run("snapshot_restore", args)["reason"]);
      args["confirmed"] = true;
      args["keys"] = new JsonArray((JsonNode?)"x", (JsonNode?)"x");
      Assert.Equal("duplicate_key", (string?)Run("snapshot_restore", args)["reason"]);
      Assert.Equal(0, host.Writes);
   }

   /// <summary>Removes the test-specific local studio archive.</summary>
   public void Dispose()
   {
      if (Directory.Exists(directory)) Directory.Delete(directory, true);
   }

   /// <summary>Simula un canale della DAW e permette di perdere la risposta dopo una scrittura effettiva.</summary>
   private sealed class Host : IBridgeTransport
   {
      internal Dictionary<string, double> Values { get; } = new() { ["channel.pan"] = 0.5, ["channel.volume"] = 0.8 };
      internal int Writes { get; private set; }
      internal bool LoseReply { get; set; }
      internal bool ChangePanAfterVolume { get; set; }
      public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) => throw new NotSupportedException();

      public JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token)
      {
         var command = JsonNode.Parse(request.AsSpan(11, request.Length - 12))!;
         var args = command["args"]!;
         JsonObject data;
         switch ((string?)command["tool"])
         {
            case "transport_state":
               data = new() { ["stopped"] = true, ["recording"] = false };
               break;
            case "mixconsole_channels":
               data = new() { ["selectedId"] = "track" };
               break;
            case "mixconsole_read":
               data = new() { ["controls"] = new JsonArray(Values.Select(v => (JsonNode)new JsonObject { ["parameter"] = v.Key,
                  ["binding"] = v.Key, ["available"] = true, ["kind"] = "continuous", ["value"] = v.Value }).ToArray()) };
               break;
            case "snapshot_mix_set":
               var key = (string)args["parameter"]!;
               Assert.Equal(Values[key], (double)args["expected"]!, 5);
               Values[key] = (double)args["value"]!;
               if (ChangePanAfterVolume && key == "channel.volume") Values["channel.pan"] = 0.1;
               Writes++;
               if (LoseReply) { LoseReply = false; return null; }
               data = new();
               break;
            default: throw new InvalidOperationException();
         }
         return new() { ["status"] = "verified", ["context"] = "project", ["observed"] = data };
      }
   }
}
