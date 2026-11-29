// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Tests project tool validation, MIDI frame correlation and ambiguous write outcomes.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using System.Text;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the safety and correlation rules shared by Cubase project operations.</summary>
public sealed class ProjectTests
{
   private sealed class BusyOnce : IBridgeTransport
   {
      internal List<byte[]> Requests { get; } = [];
      public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) => throw new NotSupportedException();
      public JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token)
      {
         Requests.Add(request);
         return Requests.Count == 1 ? new() { ["status"] = "failed", ["reason"] = "busy", ["context"] = "project" }
            : new() { ["status"] = "verified", ["context"] = "project", ["observed"] = new JsonObject { ["stopped"] = true } };
      }
   }

   /// <summary>Retries the identical stop frame after the bridge explicitly refuses to enqueue it.</summary>
   [Fact]
   public void StopsAfterAnExplicitBusyRejection()
   {
      var transport = new BusyOnce();
      var reply = new BridgeProbe(transport).Execute(ProjectTool.All.Single(t => t.Name == "transport_stop"),
         new JsonObject { ["context"] = "project" }, TestContext.Current.CancellationToken);
      Assert.True((bool?)reply["observed"]?["stopped"]);
      Assert.Equal(2, transport.Requests.Count);
      Assert.Equal(transport.Requests[0], transport.Requests[1]);
   }

   private sealed class LostReply : IBridgeTransport
   {
      internal int Transmissions { get; private set; }

      public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) => throw new NotSupportedException();

      public JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token)
      {
         Transmissions++;
         return null;
      }
   }

   /// <summary>Rejects a malformed operation before opening a MIDI port.</summary>
   /// <param name="tool">Name of the operation.</param>
   /// <param name="json">Arguments supplied by the client.</param>
   [Theory]
   [InlineData("automation_set", """{"context":"p","channelId":"x","automationMode":"write","enabled":true,"confirmed":false}""")]
   [InlineData("automation_write_curve", """{"context":"p","channelId":"x","parameter":"channel.pan","binding":"p","shape":"other","from":0,"to":1,"durationMs":100,"left":"1.1.1.0","right":"3.1.1.0","format":"bars","confirmed":true}""")]
   [InlineData("automation_write_curve", """{"context":"p","channelId":"x","parameter":"channel.pan","binding":"p","shape":"linear","from":0,"to":1,"durationMs":100,"confirmed":true}""")]
   [InlineData("automation_read_curve", """{"context":"p","channelId":"x","parameter":"channel.pan","binding":"p","durationMs":1401}""")]
   [InlineData("arrangement_section_recall", """{"context":"p","marker":10}""")]
   [InlineData("arrangement_event_trigger", """{"context":"p","event":21,"left":"2.1.1.0","right":"4.1.1.0","format":"bars"}""")]
   [InlineData("editing_apply", """{"context":"p","channelId":"x","edit":"duplicate","left":"junk","right":"5.1.1.0","cursor":"4.1.1.0","format":"bars","confirmed":true}""")]
   [InlineData("recording_start", """{"context":"p","targets":["x","x"],"cursor":"1.1.1.0","left":"1.1.1.0","right":"2.1.1.0","format":"bars","cycle":false,"confirmed":true}""")]
   [InlineData("recording_set", """{"context":"p","channelId":"x","recordMode":"punch","enabled":true}""")]
   [InlineData("recording_punch_locate", """{"context":"p","punch":"toggle"}""")]
   [InlineData("transport_record", """{"context":"c"}""")]
   [InlineData("transport_record", """{"context":"c","confirmed":false}""")]
   [InlineData("transport_record", """{"context":"c","confirmed":"true"}""")]
   [InlineData("transport_play", """{}""")]
   [InlineData("transport_state", """{"extra":true}""")]
   [InlineData("transport_set_tempo", """{"context":"c","bpm":361}""")]
   [InlineData("project_locate", """{"context":"c","target":"cursor","time":"invalid","format":"bars"}""")]
   [InlineData("track_select", """{"context":"c","channelId":""}""")]
   [InlineData("track_create", """{"context":"c","kind":"arbitrary"}""")]
   [InlineData("mixconsole_read", """{"context":"c","channelId":"id","section":"plugin"}""")]
   [InlineData("vst_slots", """{"context":"c","channelId":"id","offset":-1}""")]
   [InlineData("vst_parameters", """{"context":"c","channelId":"id","slot":"insert.1","instance":"fx","offset":1.5}""")]
   [InlineData("vst_parameter_read", """{"context":"c","channelId":"id","slot":"insert.1","instance":"fx","index":2147483648}""")]
   [InlineData("vst_parameter_set", """{"context":"c","channelId":"id","slot":"insert.1","instance":"fx","index":0,"value":0.25}""")]
   [InlineData("vst_parameter_set", """{"context":"c","channelId":"id","slot":"insert.1","instance":"fx","index":0,"binding":"b","value":-0.1}""")]
   [InlineData("mixconsole_meters", """{"channelId":"id"}""")]
   [InlineData("mixconsole_set", """{"context":"c","channelId":"id","parameter":"channel.volume","binding":"b","value":1.1}""")]
   [InlineData("mixconsole_set", """{"context":"c","channelId":"id","parameter":"channel.volume","value":0.5}""")]
   [InlineData("mixconsole_set", """{"context":"c","channelId":"id","parameter":"channel.volume","binding":"b","value":"0.5"}""")]
   public void RejectsInvalidArguments(string tool, string json)
   {
      var transport = new LostReply();
      var result = new BridgeProbe(transport).Execute(ProjectTool.All.Single(t => t.Name == tool),
         JsonNode.Parse(json)!.AsObject(), TestContext.Current.CancellationToken);
      Assert.Equal("invalid_arguments", (string?)result["reason"]);
      Assert.Equal(0, transport.Transmissions);
   }

   /// <summary>Does not retry a write whose reply was lost.</summary>
   [Fact]
   public void LostWriteReplyIsUnknown()
   {
      var transport = new LostReply();
      var result = new BridgeProbe(transport).Execute(ProjectTool.All.Single(t => t.Name == "track_create"),
         new JsonObject { ["context"] = "observed", ["kind"] = "midi" }, TestContext.Current.CancellationToken);
      Assert.Equal("unknown", (string?)result["status"]);
      Assert.Equal(1, transport.Transmissions);
   }

   /// <summary>Rejects an oversized ASCII-escaped binding before a MIDI write is attempted.</summary>
   [Fact]
   public void BoundsEncodedMixRequest()
   {
      var transport = new LostReply();
      var args = new JsonObject
      {
         ["context"] = "observed", ["channelId"] = "channel", ["parameter"] = "eq.2.gain",
         ["binding"] = new string('楽', 400), ["value"] = 0.5
      };
      var result = new BridgeProbe(transport).Execute(ProjectTool.All.Single(t => t.Name == "mixconsole_set"),
         args, TestContext.Current.CancellationToken);
      Assert.Equal("request_too_large", (string?)result["reason"]);
      Assert.Equal(0, transport.Transmissions);
   }

   /// <summary>Accepts the matching response with Unicode text and rejects wrong revisions and nonces.</summary>
   [Fact]
   public void CorrelatesProjectFrames()
   {
      var request = ProjectProtocol.Request(123, "tracks_list", new());
      Assert.Equal(3, request[5]);
      var json = new JsonObject { ["status"] = "verified", ["name"] = "Battería 🎹" }.ToJsonString();
      byte[] response = [.. request[..11], .. Encoding.ASCII.GetBytes(json), 0xf7];
      response[5] = 4;
      Assert.Equal("Battería 🎹", (string?)ProjectProtocol.Decode(response, request)?["name"]);
      Assert.Null(ProjectProtocol.Decode(response, ProjectProtocol.Request(124, "tracks_list", new())));
      Assert.Null(ProjectProtocol.Decode(request, request));
      response[10]++;
      Assert.Null(ProjectProtocol.Decode(response, request));
   }
}
