// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Exercises the bridge wire format, session state and installation behavior.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Native;
using System.Runtime.InteropServices;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies the MIDI Remote handshake and the lifetime of its observations.</summary>
public sealed class BridgeTests
{
   private static readonly byte[] Request = [0xf0, 0x7d, 67, 77, 80, 1, 1, 2, 3, 4, 1, 0xf7];

   private static byte[] Response() =>
      [0xf0, 0x7d, 67, 77, 80, 2, 1, 2, 3, 4, 1, 0, 2, 0, 31, 6, .. "Cubase"u8, 6, .. "16.0.5"u8, 0xf7];

   /// <summary>Consumes a predefined sequence of observed replies, including timeouts.</summary>
   private sealed class ScriptedTransport(params BridgeReply?[] replies) : IBridgeTransport
   {
      private readonly Queue<BridgeReply?> pending = new(replies);

      public BridgeReply? Exchange(byte[] hello, TimeSpan timeout, CancellationToken token) => pending.Dequeue();
      public System.Text.Json.Nodes.JsonObject? ExchangeProject(byte[] request, TimeSpan timeout, CancellationToken token) =>
         throw new NotSupportedException();
   }

   /// <summary>A known challenge uses four ordered seven-bit bytes and round trips with host metadata.</summary>
   [Fact]
   public void DecodesCorrelatedResponse()
   {
      Assert.Equal(Request, BridgeProtocol.Hello((1 << 21) + (2 << 14) + (3 << 7) + 4));
      var reply = Assert.IsType<BridgeReply>(BridgeProtocol.Decode(Response(), Request));
      Assert.Equal(new BridgeReply(1, "0.2.0", 31, "Cubase", "16.0.5"), reply);
      Assert.True((bool?)reply.Capabilities()["directAccessExposed"]);
      Assert.False((bool?)reply.Capabilities()["selectedChannelRootReadable"]);
   }

   /// <summary>Ignores MIDI echoes, delayed replies, truncation, and oversized packets.</summary>
   [Fact]
   public void RejectsUnrelatedAndIncompleteFrames()
   {
      Assert.Null(BridgeProtocol.Decode(Request, Request));
      Assert.Null(BridgeProtocol.Decode(Response(), BridgeProtocol.Hello(0)));
      var bytes = Response();
      for (int length = 0; length < bytes.Length; length++)
         Assert.Null(BridgeProtocol.Decode(bytes.AsSpan(0, length), Request));
      Assert.Null(BridgeProtocol.Decode([.. bytes[..^1], 0, 0xf7], Request));
      Assert.Null(BridgeProtocol.Decode(new byte[115], Request));
   }

   /// <summary>Rejects invalid tags, lengths, text, data bytes and terminators.</summary>
   /// <param name="offset">Index of the byte to replace.</param>
   /// <param name="value">Replacement byte.</param>
   [Theory]
   [InlineData(0, 0)]
   [InlineData(2, 0)]
   [InlineData(5, 1)]
   [InlineData(14, 128)]
   [InlineData(15, 49)]
   [InlineData(16, 10)]
   [InlineData(22, 8)]
   [InlineData(29, 0)]
   public void RejectsMalformedResponse(int offset, int value)
   {
      var bytes = Response();
      bytes[offset] = (byte)value;
      Assert.Null(BridgeProtocol.Decode(bytes, Request));
   }

   /// <summary>A timeout clears previous capabilities and the next successful probe observes the new context.</summary>
   [Fact]
   public void RediscoversCapabilitiesAfterConnectionLoss()
   {
      var reply = new BridgeReply(1, "0.2.0", 31, "Cubase", "16.0.5");
      var probe = new BridgeProbe(new ScriptedTransport(reply, null, reply with { Flags = 127 }));
      var token = TestContext.Current.CancellationToken;
      Assert.False((bool?)probe.Read(token)["capabilities"]?["rootParameterCountReadable"]);
      var disconnected = probe.Read(token);
      Assert.False((bool?)disconnected["connectionVerified"]);
      Assert.Equal("timeout", (string?)disconnected["reason"]);
      Assert.Null(disconnected["capabilities"]);
      Assert.Null(disconnected["hostVersion"]);
      var restored = probe.Read(token);
      Assert.True((bool?)restored["connectionVerified"]);
      Assert.True((bool?)restored["capabilities"]?["rootParameterCountReadable"]);
   }

   /// <summary>Discards capability claims from an incompatible revision or another host.</summary>
   /// <param name="revision">Wire protocol revision advertised by the peer.</param>
   /// <param name="host">Name returned by the MIDI Remote host.</param>
   /// <param name="reason">Expected diagnostic code.</param>
   [Theory]
   [InlineData(2, "Cubase", "incompatible_protocol")]
   [InlineData(1, "NotCubase", "unverified_host")]
   public void RequiresCompatiblePeer(int revision, string host, string reason)
   {
      var probe = new BridgeProbe(new ScriptedTransport(new BridgeReply(revision, "0.2.0", 127, host, "16.0.5")));
      var status = probe.Read(TestContext.Current.CancellationToken);
      Assert.False((bool?)status["connectionVerified"]);
      Assert.Null(status["capabilities"]);
      Assert.Equal(reason, (string?)status["reason"]);
   }

   /// <summary>Preserves an edited installation and cleans up any staged file.</summary>
   [Fact]
   public void InstallsEmbeddedScriptIdempotently()
   {
      var root = Directory.CreateTempSubdirectory("CubaseMCP-BridgeTests-");
      try
      {
         var target = BridgeInstaller.Install(root.FullName);
         Assert.Equal(target, BridgeInstaller.Install(root.FullName));
         Assert.Contains("midiremote_api_v1", File.ReadAllText(target));
         File.WriteAllText(target, "// local edit");
         Assert.Throws<IOException>(() => BridgeInstaller.Install(root.FullName));
         Assert.Equal("// local edit", File.ReadAllText(target));
         Assert.Single(root.GetFiles("*", SearchOption.AllDirectories));
      }
      finally { root.Delete(recursive: true); }
   }

   /// <summary>Matches the packed Win64 MIDIHDR layout used by the native driver.</summary>
   [Fact]
   public void MatchesWindowsX64MidiHeader()
   {
      Assert.Equal(112, Marshal.SizeOf<WinMm.MidiHeader>());
      Assert.Equal((nint)24, Marshal.OffsetOf<WinMm.MidiHeader>(nameof(WinMm.MidiHeader.Flags)));
      Assert.Equal((nint)48, Marshal.OffsetOf<WinMm.MidiHeader>(nameof(WinMm.MidiHeader.Tail)));
   }
}
