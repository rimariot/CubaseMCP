// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Tests passive channel inventory through the MCP registry with a simulated MIDI Remote host.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Protocol;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks visibility scope, continuity, partial coverage and the absence of DAW writes.</summary>
public sealed class TrackInventoryTests
{
   private sealed class Host(int count = 11, string version = "0.9.0") : IBridgeTransport
   {
      internal Action<int, JsonObject>? OnPage;
      internal bool Offline, BankChanged;
      internal List<string> Requests = [];

      public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) =>
         Offline ? null : new(1, version, 1, "Cubase", "16.0.5");

      public JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token)
      {
         var message = JsonNode.Parse(request.AsSpan(11, request.Length - 12))!;
         string tool = (string)message["tool"]!;
         Requests.Add(tool);
         var data = new JsonObject { ["selectedId"] = "A" };
         var reply = new JsonObject { ["context"] = "mapping", ["status"] = "verified", ["observed"] = data };
         var rows = new JsonArray();
         if (tool == "inventory_page")
         {
            int offset = (int)message["args"]!["offset"]!;
            Assert.Equal(offset == 0 ? "start" : "1", (string?)message["args"]!["revision"]);
            data["offset"] = offset;
            data["revision"] = "1";
            data["hasNext"] = Math.Min(count, 64) > offset + 8;
            data["overflow"] = count > 64;
            for (int i = offset; i < Math.Min(offset + 8, count); i++)
               rows.Add((JsonNode)new JsonObject { ["slot"] = i, ["channelId"] = "id" + i, ["name"] = i == 0 ? null : "duplicate" });
            data["tracks"] = rows;
            OnPage?.Invoke(offset, reply);
         }
         else
         {
            Assert.Contains(tool, new[] { "tracks_list", "mixconsole_channels", "transport_state" });
            data["bankSize"] = 8;
            data["tracks"] = rows;
            if (BankChanged && Requests.Count(s => s == tool) > 1) data["selectedId"] = "B";
         }
         return reply;
      }
   }

   private static JsonObject Read(Host host, string view = "tracks", string context = "mapping") =>
      new ToolRegistry(new WinMmDeviceCatalog(), new BridgeProbe(host)).Call(TrackInventory.Name, ServerIdentity.Legacy,
         TestContext.Current.CancellationToken, new() { ["view"] = view, ["context"] = context })["structuredContent"]!.AsObject();

   /// <summary>Empty, final, full and overflowing banks retain distinct runtime IDs and nullable titles.</summary>
   [Theory]
   [InlineData(0, 1)]
   [InlineData(8, 1)]
   [InlineData(11, 2)]
   [InlineData(64, 8)]
   [InlineData(65, 8)]
   public void FixedZoneReportsOnlyObservedChannels(int count, int pageCount)
   {
      var host = new Host(count);
      var result = Read(host, "mixconsole");
      Assert.Equal(count <= 64, (bool?)result["complete"]);
      Assert.Equal(count > 64 ? "channel_limit" : null, (string?)result["reason"]);
      Assert.Equal(Math.Min(count, 64), (int?)result["observedCount"]);
      Assert.Equal(pageCount, result["pages"]!.AsArray().Count);
      if (count > 0) Assert.Null(result["pages"]![0]!["tracks"]![0]!["name"]);
      Assert.Equal("mixconsole_channels", host.Requests[0]);
      Assert.Equal("mixconsole_channels", host.Requests[^1]);
   }

   /// <summary>A changed or malformed second page cannot complete or contaminate the first page.</summary>
   [Theory]
   [InlineData("rename", "inventory_changed")]
   [InlineData("selection", "inventory_changed")]
   [InlineData("context", "context_changed")]
   [InlineData("duplicate_id", "invalid_page")]
   [InlineData("bad_slot", "invalid_page")]
   [InlineData("timeout", "timeout")]
   public void InterruptionsPreserveOnlyValidatedPages(string change, string reason)
   {
      var host = new Host();
      host.OnPage = (offset, reply) =>
      {
         if (offset == 0) return;
         var data = reply["observed"]!;
         switch (change)
         {
            case "rename": data["revision"] = "2"; break;
            case "selection": data["selectedId"] = "B"; break;
            case "context": reply["context"] = "other"; break;
            case "duplicate_id": data["tracks"]![0]!["channelId"] = "id0"; break;
            case "bad_slot": data["tracks"]![0]!["slot"] = "8"; break;
            case "timeout": reply["status"] = "failed"; reply["reason"] = "timeout"; break;
         }
      };
      var result = Read(host);
      Assert.Equal("partial", (string?)result["status"]);
      Assert.Equal(reason, (string?)result["reason"]);
      Assert.Equal(8, (int?)result["observedCount"]);
      Assert.Single(result["pages"]!.AsArray());
      Assert.Equal(["tracks_list", "inventory_page", "inventory_page"], host.Requests);
   }

   /// <summary>Distinguishes a legacy current bank from unavailable data and rejects stale contexts before paging.</summary>
   [Fact]
   public void LegacyAndOfflineHaveExplicitCoverage()
   {
      var legacy = new Host(version: "0.8.0");
      Assert.Equal("current_bank_only", (string?)Read(legacy)["reason"]);
      Assert.Equal(["tracks_list"], legacy.Requests);
      var host = new Host { Offline = true };
      var unavailable = Read(host);
      Assert.Null(unavailable["observedCount"]);
      Assert.Null(unavailable["pages"]);
      Assert.Empty(host.Requests);
      host.Offline = false;
      Assert.Equal("stale_context", (string?)Read(host, context: "old")["reason"]);
      Assert.Equal(["tracks_list"], host.Requests);
   }

   /// <summary>A changed final bank produces a partial result without any attempt to restore it.</summary>
   [Fact]
   public void LeavesOperatorChangesAlone()
   {
      var host = new Host { BankChanged = true };
      Assert.Equal("final_bank_unverified", (string?)Read(host)["reason"]);
      Assert.Equal(["tracks_list", "inventory_page", "inventory_page", "tracks_list"], host.Requests);
   }

   /// <summary>Cancellation after a page has arrived cannot issue another read or a bank movement.</summary>
   [Fact]
   public void CancellationStopsBetweenPages()
   {
      using var cancelled = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
      var host = new Host { OnPage = (_, _) => cancelled.Cancel() };
      var registry = new ToolRegistry(new WinMmDeviceCatalog(), new BridgeProbe(host));
      Assert.ThrowsAny<OperationCanceledException>(() => registry.Call(TrackInventory.Name, ServerIdentity.Legacy,
         cancelled.Token, new() { ["view"] = "tracks" }));
      Assert.Equal(["tracks_list", "inventory_page"], host.Requests);
   }
}
