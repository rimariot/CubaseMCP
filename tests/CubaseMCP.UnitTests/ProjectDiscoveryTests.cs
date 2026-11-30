// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-30
// Last-Modified: 2026-11-30
// Tests session-scoped project associations and the mutation barrier through the tool registry.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Protocol;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Exercises project discovery, continuity and blocked mutations at the public tool boundary.</summary>
public sealed class ProjectDiscoveryTests
{
   private sealed class Host : IBridgeTransport
   {
      internal string Context = "activation-A";
      internal bool Connected = true, Timeout;
      internal Action? AfterRead;
      internal List<string> Requests = [];
      public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) =>
         Connected ? new(1, "0.8.0", 1, "Cubase", "16.0.5") : null;

      public JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token)
      {
         Requests.Add((string)JsonNode.Parse(request.AsSpan(11, request.Length - 12))!["tool"]!);
         AfterRead?.Invoke();
         return Timeout ? null : new() { ["status"] = "verified", ["context"] = Context, ["observed"] = new JsonObject() };
      }
   }

   private static ToolRegistry Registry(Host host) => new(new WinMmDeviceCatalog(), new BridgeProbe(host));
   private static JsonObject Call(ToolRegistry registry, string name, JsonObject? args = null) =>
      registry.Call(name, ServerIdentity.Legacy, TestContext.Current.CancellationToken, args)["structuredContent"]!.AsObject();
   private static JsonObject Confirmation(JsonObject observation) => new()
   {
      ["observationId"] = observation["observationId"]!.DeepClone(), ["logicalProjectId"] = "same-name", ["confirmed"] = true
   };

   /// <summary>A silent switch to an identical copy cannot authorize recovery or any other DAW mutation.</summary>
   [Fact]
   public void AssistedSessionBlocksWritesEvenWhenAllVisibleIdentifiersMatch()
   {
      var host = new Host();
      var registry = Registry(host);
      var bind = Call(registry, "project_associate", Confirmation(Call(registry, "project_discover")));
      Assert.Equal("assisted", (string?)bind["association"]?["state"]);
      Assert.Null(bind["persistentProjectId"]);
      Assert.False((bool?)bind["association"]?["automaticResumeAllowed"]);
      host.Requests.Clear();
      var journal = new JsonObject { ["id"] = Guid.NewGuid().ToString("N"), ["confirmed"] = true, ["action"] = "resume" };
      Assert.Equal("project_identity_unverified", (string?)Call(registry, "workflow_recover", journal)["reason"]);
      Assert.Equal("project_identity_unverified", (string?)Call(registry, "editing_selection")["reason"]);
      Assert.Equal("project_identity_unverified", (string?)Call(registry, "snapshot_restore",
         new() { ["context"] = host.Context, ["id"] = journal["id"]!.DeepClone(), ["confirmed"] = true, ["rebind"] = true })["reason"]);
      Assert.Empty(host.Requests);
      Call(registry, "transport_stop", new() { ["context"] = host.Context });
      Assert.Equal(["transport_stop"], host.Requests);
   }

   /// <summary>Returning to the original activation string cannot resurrect a receipt after a witnessed discontinuity.</summary>
   [Theory]
   [InlineData("different_mapping")]
   [InlineData("disconnected")]
   [InlineData("timeout")]
   public void OtherReadersInvalidateOutstandingObservations(string interruption)
   {
      var host = new Host();
      var registry = Registry(host);
      var args = Confirmation(Call(registry, "project_discover"));
      host.Context = interruption == "different_mapping" ? "activation-B" : "activation-A";
      host.Connected = interruption != "disconnected";
      host.Timeout = interruption == "timeout";
      Call(registry, host.Connected ? "transport_state" : "cubase_status");
      host.Context = "activation-A";
      host.Connected = true;
      host.Timeout = false;
      var rejected = Call(registry, "project_associate", args);
      Assert.Equal("stale_observation", (string?)rejected["reason"]);
      Assert.Null(rejected["association"]?["logicalProjectId"]);
      Assert.Equal("project_identity_unverified", (string?)Call(registry, "workflow_run")["reason"]);
      Assert.All(host.Requests, req => Assert.Equal("transport_state", req));
   }

   /// <summary>A receipt requires explicit confirmation, expires on use, and cannot be reused in another process.</summary>
   [Fact]
   public void RequiresLatestReceiptAndExplicitConfirmation()
   {
      var host = new Host();
      var registry = Registry(host);
      var args = Confirmation(Call(registry, "project_discover"));
      args["confirmed"] = false;
      Assert.Equal("invalid_arguments", (string?)Call(registry, "project_associate", args)["reason"]);
      args["confirmed"] = true;
      Assert.Equal("stale_observation", (string?)Call(Registry(host), "project_associate", args)["reason"]);
      var latest = Confirmation(Call(registry, "project_discover"));
      Assert.Equal("stale_observation", (string?)Call(registry, "project_associate", args)["reason"]);
      Assert.Equal("verified", (string?)Call(registry, "project_associate", latest)["status"]);
      Assert.Equal("stale_observation", (string?)Call(registry, "project_associate", latest)["reason"]);
      host.Connected = false;
      var offline = Call(registry, "project_discover");
      Assert.Null(offline["capabilities"]);
      Assert.Null(offline["observationId"]);
      Assert.Null(offline["association"]?["logicalProjectId"]);
      Assert.True((bool?)offline["association"]?["observationOnly"]);
   }

   /// <summary>Cancellation before or after the context read cannot commit an association or send a mutation.</summary>
   [Theory]
   [InlineData(false)]
   [InlineData(true)]
   public void CancelledConfirmationNeverBinds(bool afterRead)
   {
      using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
      var host = new Host();
      var registry = Registry(host);
      var args = Confirmation(Call(registry, "project_discover"));
      if (afterRead) host.AfterRead = cancellation.Cancel;
      else cancellation.Cancel();
      Assert.ThrowsAny<OperationCanceledException>(() => registry.Call("project_associate", ServerIdentity.Legacy, cancellation.Token, args));
      host.AfterRead = null;
      Assert.Null(Call(registry, "project_discover")["association"]?["logicalProjectId"]);
      Assert.All(host.Requests, req => Assert.Equal("transport_state", req));
   }

   /// <summary>An association cannot overtake a mutation which already owns the DAW reservation.</summary>
   [Fact]
   public async Task AssociationAndMutationsUseTheSameReservation()
   {
      var host = new Host();
      var registry = Registry(host);
      var args = Confirmation(Call(registry, "project_discover"));
      using var release = new ManualResetEventSlim();
      var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
      host.AfterRead = () =>
      {
         entered.TrySetResult();
         if (!release.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
      };
      var writing = Task.Run(() => Call(registry, "transport_play", new() { ["context"] = host.Context }));
      try
      {
         await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
         Assert.Equal("daw_operation_busy", (string?)Call(registry, "project_associate", args)["reason"]);
      }
      finally { release.Set(); }
      await writing;
      host.AfterRead = null;
      Assert.Equal("verified", (string?)Call(registry, "project_associate", args)["status"]);
      host.Requests.Clear();
      Assert.Equal("project_identity_unverified", (string?)Call(registry, "transport_play", new() { ["context"] = host.Context })["reason"]);
      Assert.Empty(host.Requests);
   }
}
