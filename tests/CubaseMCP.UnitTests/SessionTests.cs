// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Tests MCP request cancellation and partial MIDI scans with controlled catalogs.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Midi;
using CubaseMCP.Protocol;
using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies request cancellation and partial MIDI results using controlled device catalogs.</summary>
public sealed class SessionTests
{
   /// <summary>Signals entry to the driver call and waits for the session to cancel it.</summary>
   private sealed class BlockingCatalog : IMidiDeviceCatalog
   {
      internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
      internal bool Cancelled { get; private set; }

      /// <summary>Waits until the supplied token is cancelled or the test deadline expires.</summary>
      public MidiInventory Scan(CancellationToken cancellation)
      {
         Started.SetResult();
         if (!cancellation.WaitHandle.WaitOne(TimeSpan.FromSeconds(10)))
            throw new TimeoutException("Test did not cancel the scan.");
         Cancelled = true;
         cancellation.ThrowIfCancellationRequested();
         throw new InvalidOperationException("Expected cancellation.");
      }
   }

   /// <summary>Returns one working input and one output whose capability query failed.</summary>
   private sealed class PartialCatalog : IMidiDeviceCatalog
   {
      /// <summary>Returns the same partial scan on every invocation.</summary>
      public MidiInventory Scan(CancellationToken cancellation) => new(
         new JsonArray(new JsonObject { ["id"] = 0, ["name"] = "Test input" }), [],
         new JsonArray(new JsonObject { ["direction"] = "output", ["id"] = 1, ["mmResult"] = 2 }));
   }

   /// <summary>A pending scan can be cancelled while the session continues to answer ping.</summary>
   [Fact]
   public async Task CancellationInterruptsScanAndSuppressesItsReply()
   {
      var catalog = new BlockingCatalog();
      using var output = new StringWriter();
      var session = new McpSession(new ToolRegistry(catalog), output);
      void Send(string message) => session.Receive(Encoding.UTF8.GetBytes(message));
      Send("""{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-11-25","clientInfo":{"name":"tests","version":"1"},"capabilities":{}}}""");
      Send("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
      Send("""{"jsonrpc":"2.0","id":"scan","method":"tools/call","params":{"name":"midi_list_devices"}}""");
      try
      {
         await catalog.Started.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
         Send("""{"jsonrpc":"2.0","id":2,"method":"ping"}""");
      }
      finally
      {
         Send("""{"jsonrpc":"2.0","method":"notifications/cancelled","params":{"requestId":"scan"}}""");
         session.Drain();
      }
      var replies = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)
         .Select(line => JsonNode.Parse(line)!).ToArray();
      Assert.True(catalog.Cancelled);
      Assert.Collection(replies,
         initialize => Assert.Equal(1, (int?)initialize["id"]),
         ping => Assert.Equal(2, (int?)ping["id"]));
   }

   /// <summary>A partial scan returns both the readable input and the error from the failed output.</summary>
   [Fact]
   public void PartialScanPreservesDevicesAndDriverError()
   {
      var registry = new ToolRegistry(new PartialCatalog());
      var partial = registry.Call("midi_list_devices", ServerIdentity.Legacy, TestContext.Current.CancellationToken);
      Assert.True((bool?)partial["isError"]);
      var data = partial["structuredContent"]!;
      Assert.Equal("Test input", (string?)Assert.Single(data["inputs"]!.AsArray())!["name"]);
      Assert.Equal(2, (int?)Assert.Single(data["errors"]!.AsArray())!["mmResult"]);
   }

   /// <summary>Diagnostics identifies the MIDI subsystem as partially available if an entry fails.</summary>
   [Fact]
   public void DiagnosticsReportsPartialScan()
   {
      var registry = new ToolRegistry(new PartialCatalog());
      var diagnostics = registry.Call("diagnostics", ServerIdentity.Legacy, TestContext.Current.CancellationToken);
      Assert.Equal("partial", (string?)diagnostics["structuredContent"]?["winmm"]);
   }
}
