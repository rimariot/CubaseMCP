// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-04
// Tests MCP request cancellation and partial MIDI scans with controlled catalogs.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Protocol;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies request cancellation and partial MIDI results using controlled device catalogs.</summary>
public sealed class SessionTests
{
   /// <summary>Fails immediately if offline analysis attempts to use the MIDI subsystem.</summary>
   private sealed class OfflineCatalog : IMidiDeviceCatalog
   {
      /// <summary>Rejects any attempt to discover ports before opening them.</summary>
      public MidiInventory Scan(CancellationToken cancellation) => throw new InvalidOperationException("Unexpected MIDI access.");
   }

   private static JsonNode Read(string name)
   {
      using var stream = typeof(SessionTests).Assembly.GetManifestResourceStream("Music." + name + ".json")!;
      return JsonNode.Parse(stream)!;
   }

   private static JsonObject AudioArguments()
   {
      var window = JsonNode.Parse("""{"source":"test","sampleRateHz":48000,"startFrame":17,"left":[-1,1],"right":[1,-1]}""")!;
      return new() { ["before"] = window, ["after"] = window.DeepClone() };
   }

   private static JsonObject BlueprintArguments() => new()
   {
      ["blueprint"] = Read("four-section-return-blueprint"),
      ["document"] = JsonSerializer.SerializeToNode(ProductionBlueprintTests.Score, MusicJsonContext.Default.MusicalDocument)
   };

   private static JsonObject CreativeBriefs() => new() { ["melody"] = Read("curva-in-re-brief"), ["harmony"] = Read("curva-in-re-harmony") };

   /// <summary>Checks that the symbolic revision requires exactly the score and its blueprint.</summary>
   [Fact]
   public void ThemeBRevisionPublishesItsTwoInputs()
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var tool = registry.List()["tools"]!.AsArray().Single(t => (string?)t!["name"] == BlueprintTools.ReviseThemeB)!;
      var schema = tool["inputSchema"]!;
      Assert.Equal(["blueprint", "document"], schema["required"]!.AsArray().Select(n => (string?)n));
      Assert.Equal(["blueprint", "document"], schema["properties"]!.AsObject().Select(p => p.Key).Order(StringComparer.Ordinal));
   }

   /// <summary>Rejects missing, null and unknown arguments before processing the score.</summary>
   [Theory]
   [InlineData("missing", "document")]
   [InlineData("missing", "blueprint")]
   [InlineData("null", "document")]
   [InlineData("extra", "approval")]
   [InlineData("extra", "mode")]
   public void ThemeBRevisionRejectsInvalidInputs(string kind, string field)
   {
      var args = new JsonObject { ["document"] = Read("neon-dreams-32-r2"), ["blueprint"] = Read("neon-dreams-32-r2-blueprint") };
      if (kind == "missing") args.Remove(field);
      else args[field] = null;
      var rejected = new ToolRegistry(new OfflineCatalog()).Call(BlueprintTools.ReviseThemeB, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.True((bool?)rejected["isError"]);
      Assert.Equal("invalid_arguments", (string?)rejected["structuredContent"]!["reason"]);
      Assert.Contains(field, (string)rejected["structuredContent"]!["message"]!, StringComparison.OrdinalIgnoreCase);
   }

   /// <summary>Checks that the preview schema requires the original score exclusively for Co-Composer.</summary>
   [Fact]
   public void ProductionPreviewPublishesThreeModes()
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var tool = registry.List()["tools"]!.AsArray().Single(t => (string?)t!["name"] == BlueprintTools.Preview)!;
      var schema = tool["inputSchema"]!;
      Assert.Equal(["blueprint", "document", "mode"], schema["required"]!.AsArray().Select(n => (string?)n));
      Assert.Equal(["assistant", "co_composer", "autonomous_composer"], schema["properties"]!["mode"]!["enum"]!.AsArray().Select(n => (string?)n));
      Assert.Equal("co_composer", (string?)schema["if"]!["properties"]!["mode"]!["const"]);
      Assert.Equal("original", (string?)schema["then"]!["required"]![0]);
      Assert.Equal("original", (string?)schema["else"]!["not"]!["required"]![0]);
   }

   /// <summary>Checks that unknown modes, misplaced scores and simulation approvals produce tool errors offline.</summary>
   [Theory]
   [InlineData("unknown", null)]
   [InlineData("co_composer", null)]
   [InlineData("co_composer", "nullOriginal")]
   [InlineData("assistant", "nullOriginal")]
   [InlineData("assistant", "original")]
   [InlineData("autonomous_composer", "original")]
   [InlineData("assistant", "approval")]
   public void ProductionPreviewRejectsInvalidModeInputs(string mode, string? extra)
   {
      var args = new JsonObject { ["mode"] = mode, ["blueprint"] = Read("neon-dreams-32-r2-blueprint"), ["document"] = Read("neon-dreams-32-r2") };
      if (extra == "original") args["original"] = Read("neon-dreams-intro");
      if (extra == "nullOriginal") args["original"] = null;
      if (extra == "approval") args["approval"] = null;
      var rejected = new ToolRegistry(new OfflineCatalog()).Call(BlueprintTools.Preview, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.True((bool?)rejected["isError"]);
      Assert.Equal("invalid_arguments", (string?)rejected["structuredContent"]!["reason"]);
   }

   /// <summary>Checks discovery, required inline inputs, read-only effects and cancellation without a MIDI device.</summary>
   [Theory]
   [InlineData("music_harmonize_brief", "melody", "harmony")]
   [InlineData("music_revise_harmony", "proposals", "edit")]
   [InlineData("music_compare_harmonizations", "proposals")]
   public void CreativeToolsPublishClosedReadOnlyContracts(string name, params string[] required)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      Assert.True(registry.Contains(name));
      var tool = registry.List()["tools"]!.AsArray().Single(t => (string?)t!["name"] == name)!;
      var schema = tool["inputSchema"]!;
      Assert.Equal("object", (string?)schema["type"]);
      Assert.False((bool?)schema["additionalProperties"]);
      Assert.Equal(required, schema["required"]!.AsArray().Select(n => (string?)n));
      Assert.True((bool?)tool["annotations"]!["readOnlyHint"]);
      Assert.False((bool?)tool["annotations"]!["destructiveHint"]);
      Assert.False((bool?)tool["annotations"]!["openWorldHint"]);
      var rejected = registry.Call(name, ServerIdentity.Modern, TestContext.Current.CancellationToken, new());
      Assert.True((bool?)rejected["isError"]);
      Assert.Equal("invalid_arguments", (string?)rejected["structuredContent"]!["reason"]);
      Assert.Throws<OperationCanceledException>(() => registry.Call(name, ServerIdentity.Legacy, new CancellationToken(true)));
   }

   /// <summary>Checks the round trip of the three tool payloads against the offline implementation.</summary>
   [Fact]
   public void CreativeToolsRoundTripBothRevisionsWithoutMidi()
   {
      var token = TestContext.Current.CancellationToken;
      var registry = new ToolRegistry(new OfflineCatalog());
      JsonNode Call(string name, JsonObject args)
      {
         var response = registry.Call(name, ServerIdentity.Modern, token, args);
         Assert.False((bool?)response["isError"]);
         var data = response["structuredContent"]!;
         Assert.True(JsonNode.DeepEquals(data, JsonNode.Parse((string)response["content"]![0]!["text"]!)));
         return data.DeepClone();
      }

      var proposals = Call(HarmonizationTools.Compose, CreativeBriefs());
      var revised = Call(HarmonizationTools.Revise, new() { ["proposals"] = proposals, ["edit"] = Read("curva-in-re-harmony-edit") });
      var rubric = Call(HarmonizationTools.Compare, new() { ["proposals"] = revised });
      var reference = BriefHarmonizerTests.RevisedCurvaInRe(token);
      var json = MusicJsonContext.Default;
      Assert.True(JsonNode.DeepEquals(revised, JsonSerializer.SerializeToNode(reference, json.HarmonizationResult)));
      Assert.True(JsonNode.DeepEquals(rubric, JsonSerializer.SerializeToNode(HarmonyRubric.Compare(reference, token), json.HarmonyRubricReport)));
   }

   /// <summary>Rejects both an unknown nested field and a palette outside the supported degree range.</summary>
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void CreativeBriefErrorsAreStructured(bool unknownField)
   {
      var args = CreativeBriefs();
      if (unknownField) args["melody"]!["accents"]!["other"] = 1;
      else args["harmony"]!["alternatives"]![0]!["degrees"]![0] = 8;
      var result = new ToolRegistry(new OfflineCatalog()).Call(HarmonizationTools.Compose, ServerIdentity.Legacy,
         TestContext.Current.CancellationToken, args);
      Assert.True((bool?)result["isError"]);
      Assert.Equal("invalid_arguments", (string?)result["structuredContent"]!["reason"]);
   }

   /// <summary>Checks that simulation approvals and workflow controls have distinct MCP contracts.</summary>
   [Theory]
   [InlineData("production_validate", true)]
   [InlineData("production_preview", true)]
   [InlineData("production_revise_theme_b", true)]
   [InlineData("production_run_offline", false)]
   public void BlueprintCatalogDescribesItsOfflineEffects(string name, bool readOnly)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      Assert.True(registry.Contains(name));
      var tool = registry.List()["tools"]!.AsArray().Single(t => (string?)t!["name"] == name)!;
      var schema = tool["inputSchema"]!;
      Assert.Equal(readOnly, (bool?)tool["annotations"]!["readOnlyHint"]);
      Assert.False((bool?)tool["annotations"]!["destructiveHint"]);
      Assert.False((bool?)tool["annotations"]!["openWorldHint"]);
      Assert.False((bool?)schema["additionalProperties"]);
      Assert.Equal(!readOnly, schema["required"]!.AsArray().Any(k => (string?)k == "runId"));
      Assert.Throws<OperationCanceledException>(() => registry.Call(name, ServerIdentity.Modern, new CancellationToken(true)));
   }

   /// <summary>Rejects unexpected fields in a nested plan and run controls supplied to the read-only tool.</summary>
   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public void BlueprintPreflightRejectsUnknownFields(bool nested)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var args = BlueprintArguments();
      var report = registry.Call(BlueprintTools.Validate, ServerIdentity.Legacy, TestContext.Current.CancellationToken, args);
      Assert.False((bool?)report["isError"]);
      Assert.Equal("awaiting_authorization", (string?)report["structuredContent"]!["status"]);
      if (nested) args["blueprint"]!["stages"]![0]!["live"] = true;
      else args["action"] = "resume";
      var rejected = registry.Call(BlueprintTools.Validate, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.True((bool?)rejected["isError"]);
      Assert.Equal("invalid_arguments", (string?)rejected["structuredContent"]!["reason"]);
   }

   /// <summary>Rejects unsupported actions, directory names and nonpositive stage limits before accessing the journal.</summary>
   [Theory]
   [InlineData("live", "1234567890abcdef1234567890abcdef", 1)]
   [InlineData("resume", "../other", 1)]
   [InlineData("start", "1234567890abcdef1234567890abcdef", 0)]
   public void BlueprintRunRejectsInvalidControls(string action, string id, int limit)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var args = BlueprintArguments();
      args["action"] = action;
      args["runId"] = id;
      args["maxStages"] = limit;
      var rejected = registry.Call(BlueprintTools.Run, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.True((bool?)rejected["isError"]);
      Assert.Equal("invalid_arguments", (string?)rejected["structuredContent"]!["reason"]);
   }

   /// <summary>Checks equivalent periodic and explicit PCM with opposite stereo polarity and no MIDI access.</summary>
   [Fact]
   public void AudioReportMeasuresSubmittedPcmOffline()
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var args = AudioArguments();
      args["before"]!["repeat"] = 2;
      args["after"]!["left"] = new JsonArray(-1, 1, -1, 1);
      args["after"]!["right"] = new JsonArray(1, -1, 1, -1);
      Assert.True(registry.Contains(AudioReportTool.Name));
      var result = registry.Call(AudioReportTool.Name, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.False((bool?)result["isError"]);
      var report = result["structuredContent"]!;
      Assert.True(JsonNode.DeepEquals(report, JsonNode.Parse((string)result["content"]![0]!["text"]!)));
      Assert.True(JsonNode.DeepEquals(report["before"], report["after"]));
      var pass = report["before"]!;
      Assert.Equal(-1, (double)pass["stereoCorrelation"]!["value"]!, 12);
      Assert.Equal(21L, (long)pass["endFrameExclusive"]!);
      Assert.Equal(4d, (double)pass["channels"]!["left"]!["fullScaleSamples"]!["value"]!);
      Assert.Throws<OperationCanceledException>(() => registry.Call(AudioReportTool.Name, ServerIdentity.Modern, new CancellationToken(true), args));
   }

   /// <summary>Rejects malformed or oversized windows before returning a comparison.</summary>
   [Theory]
   [InlineData("repeat", "0")]
   [InlineData("repeat", "96001")]
   [InlineData("repeat", "2147483647")]
   [InlineData("left", "[]")]
   [InlineData("right", "[1]")]
   [InlineData("right", "null")]
   [InlineData("sampleRateHz", "0")]
   [InlineData("startFrame", "9223372036854775807")]
   [InlineData("source", "\" \"")]
   [InlineData("unknown", "1")]
   public void InvalidAudioWindowIsAToolError(string key, string json)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var args = AudioArguments();
      args["after"]![key] = JsonNode.Parse(json);
      var result = registry.Call(AudioReportTool.Name, ServerIdentity.Legacy, TestContext.Current.CancellationToken, args);
      Assert.True((bool?)result["isError"]);
      Assert.Equal("invalid_arguments", (string?)result["structuredContent"]!["reason"]);
      Assert.False(result["structuredContent"]!.AsObject().ContainsKey("deltas"));
   }

   /// <summary>Runs both analyses through the registry while MIDI is inaccessible.</summary>
   [Theory]
   [InlineData("music_analyze_harmony", "phrase-r2")]
   [InlineData("music_compare_voicings", "voice-leading-am-f")]
   public void MusicToolsWorkWithoutMidi(string name, string fixture)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var args = new JsonObject { ["document"] = Read(fixture) };
      if (name == "music_analyze_harmony")
      {
         args["startTick"] = 32640;
         args["endTick"] = 40320;
      }
      else args["query"] = Read("voice-leading-am-f-query");
      var result = registry.Call(name, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.False((bool?)result["isError"]);
      Assert.Equal((string?)args["document"]!["documentId"], (string?)result["structuredContent"]!["documentId"]);
      args["unexpected"] = true;
      Assert.True((bool?)registry.Call(name, ServerIdentity.Modern, TestContext.Current.CancellationToken, args)["isError"]);
      Assert.Throws<OperationCanceledException>(() => registry.Call(name, ServerIdentity.Modern, new CancellationToken(true), args));
   }

   /// <summary>Exercises each composition contract with MIDI inaccessible, including mixed or unknown properties.</summary>
   [Theory]
   [InlineData("music_compose_phrase", "brief")]
   [InlineData("music_compose_phrase", "motif")]
   [InlineData("music_compare_revisions", "before")]
   [InlineData("music_preview_midi", "document")]
   [InlineData("music_arrange_theme", "motif")]
   public void CompositionContractsAreStrictAndOffline(string name, string input)
   {
      var registry = new ToolRegistry(new OfflineCatalog());
      var args = new JsonObject { [input] = Read(input == "brief" ? "curva-in-re-brief" : "two-bar-motif-r1") };
      if (input == "motif") args["variation"] = Read("two-bar-motif-variation");
      if (input == "before") args["after"] = Read("two-bar-motif-r2");
      JsonObject Call() => registry.Call(name, ServerIdentity.Modern, TestContext.Current.CancellationToken, args);
      Assert.True(registry.Contains(name));
      Assert.False((bool?)Call()["isError"]);
      Assert.Throws<OperationCanceledException>(() => registry.Call(name, ServerIdentity.Modern, new CancellationToken(true), args));
      args[input == "motif" ? "brief" : "unexpected"] = Read("curva-in-re-brief");
      var error = Call();
      Assert.True((bool?)error["isError"]);
      Assert.Equal("invalid_arguments", (string?)error["structuredContent"]!["reason"]);
   }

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
