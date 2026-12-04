// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-04
// Verifica la presa multitraccia e la riproduzione indipendente nella sessione Artist predisposta.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Studio;

namespace CubaseMCP.Tests;

/// <summary>Collauda una presa in Artist con un ingresso dedicato per voce e un ritorno MIDI comune.</summary>
internal static class ProductionTake
{
   /// <summary>Richiede trasporto fermo, banco disarmato e zona libera; ripristina armamento e cursore dopo la prova.</summary>
   internal static async Task Run(string exe, int bar, Composition? section = null, string? expectedContext = null,
      double expectedBpm = 120, bool playbackOnly = false)
   {
      await using var peer = new JsonProcess(exe);
      var catalog = new WinMmDeviceCatalog();
      var sequencer = new ComposerSession(catalog, new BridgeProbe(new WinMmBridgeTransport(catalog)));
      double passSeconds = ((section?.Bars ?? 4) + 1) * 4 * 60 / expectedBpm;
      using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90 + (playbackOnly ? 1 : 3) * passSeconds));
      int noteCount = section?.Notes.Length ?? 40;
      int sequence = 0;
      async Task<JsonObject> Call(string tool, JsonObject args, string? expected = "verified")
      {
         var request = new JsonObject { ["jsonrpc"] = "2.0", ["id"] = ++sequence, ["method"] = "tools/call", ["params"] = new JsonObject {
            ["name"] = tool, ["arguments"] = args, ["_meta"] = new JsonObject { ["io.modelcontextprotocol/protocolVersion"] = ModernVersion,
               ["io.modelcontextprotocol/clientCapabilities"] = new JsonObject() } } };
         var result = section is not null && ComposerSession.Names.Contains(tool)
            ? sequencer.Run(tool, args, timeout.Token, section, expectedBpm)
            : (await peer.Exchange(request.ToJsonString()))["result"]!["structuredContent"]!.AsObject();
         Console.WriteLine(tool + " " + result.ToJsonString());
         if (expected != null && (string?)result["status"] != expected) throw new InvalidDataException(tool + ": " + result["reason"]);
         return result;
      }
      Program.CheckLiveBridge(await Call("cubase_status", new(), null));
      var transport = await Call("transport_state", new());
      string context = (string)transport["context"]!;
      if (expectedContext != null) Program.Check(context == expectedContext, "Active mapping matches the identified working copy");
      var initial = transport["observed"]!;
      Program.Check((bool?)initial["stopped"] == true && (bool?)initial["recording"] == false &&
         (bool?)initial["cycle"] == false && (double?)initial["bpm"] == expectedBpm, $"Fixture stopped at {expectedBpm} BPM, cycle off");
      var bank = (await Call("midi_record_targets", new()))["observed"]!;
      var tracks = bank["tracks"]!.AsArray();
      Program.Check((bool?)bank["complete"] == true && tracks.All(t => (bool?)t?["armed"] == false && (bool?)t?["monitor"] == false),
         "Entire record bank disarmed, monitoring off");
      string Target(int channel) => (string)tracks.Single(t => (string?)t?["routing"]?["input"] == "CubaseMCP Notes " + channel &&
         (string?)t?["routing"]?["output"] == "CubaseMCP Playback" && (string?)t?["routing"]?["channel"] == channel.ToString())!["channelId"]!;
      string[] ids = [.. (section?.Channels ?? [1, 2]).Select(Target)];
      JsonObject ScoreArgs() => section is not null ? new() : new() { ["score"] = JsonNode.Parse("""
         {"root":62,"scale":"dorian","progression":[1,4,5,1],"tracks":[
         {"channel":1,"role":"chords","pattern":"X.......x.......","gateSteps":6,"velocity":78},
         {"channel":2,"role":"bass","pattern":"X...x.....x.x...","gateSteps":2,"velocity":92}]}
         """) };
      JsonObject Args()
      {
         var args = ScoreArgs();
         args["context"] = context;
         args["startBar"] = bar;
         args["targets"] = new JsonArray(ids.Select(s => (JsonNode?)s).ToArray());
         return args;
      }
      JsonObject Arm(string id, bool on) => new() { ["context"] = context, ["channelId"] = id, ["recordMode"] = "arm", ["enabled"] = on };
      var preview = await Call("midi_compose", ScoreArgs());
      Program.Check((int?)preview["noteCount"] == noteCount, $"Score checked at {noteCount} notes");
      var changed = new List<string>();
      try
      {
         if (!playbackOnly) await RecordInEmptyRange();
         var heard = await Call("midi_readback", Args());
         Program.Check((int?)heard["observedCount"] == noteCount && (int?)heard["comparison"]?["matchedCount"] == noteCount &&
            (int?)heard["comparison"]?["differenceCount"] == 0 && (int?)heard["unmatchedOn"] == 0 && (int?)heard["unmatchedOff"] == 0 &&
            (bool?)heard["transportStopped"] == true, $"{noteCount} independent playback notes verified on {ids.Length} channels");
      }
      finally
      {
         var failures = new List<string>();
         foreach (string id in changed)
         {
            var disarm = await Call("recording_set", Arm(id, false), null);
            if ((string?)disarm["status"] != "verified") failures.Add(id);
         }
         await Call("project_locate", new() { ["context"] = context, ["target"] = "cursor", ["time"] = (string?)initial["cursor"]?["time"],
            ["format"] = (string?)initial["cursor"]?["format"] });
         if (failures.Count > 0) throw new InvalidDataException("Disarm unverified: " + string.Join(", ", failures));
      }
      await peer.Finish();

      async Task RecordInEmptyRange()
      {
         var empty = await Call("midi_readback", Args(), "failed");
         Program.Check((string?)empty["reason"] == "playback_mismatch" && (int?)empty["observedCount"] == 0 &&
            (int?)empty["unmatchedOn"] == 0 && (int?)empty["unmatchedOff"] == 0 && (bool?)empty["transportStopped"] == true,
            "No MIDI notes returned in chosen range");
         foreach (string id in ids)
         {
            changed.Add(id);
            await Call("recording_set", Arm(id, true));
         }
         var input = Args();
         input["confirmed"] = true;
         var take = await Call("midi_record_composition", input, "sent");
         Program.Check((bool?)take["transportStopped"] == true && (int?)take["sentNotes"] == noteCount, $"{noteCount} note attacks sent; stop verified");
         foreach (string id in ids) await Call("recording_set", Arm(id, false));
         changed.Clear();
      }
   }

   /// <summary>Rilegge partitura e Blueprint della r4 prima di una presa esplicita o della sola verifica successiva.</summary>
   internal static async Task NeonDreams(string exe, string documentPath, string planPath, string context, int bar, bool playbackOnly)
   {
      using var file = File.OpenRead(documentPath);
      using var planFile = File.OpenRead(planPath);
      var document = MusicalDocument.Read(file);
      var plan = JsonSerializer.Deserialize(planFile, BlueprintJsonContext.Default.ProductionBlueprint) ?? throw new JsonException();
      var score = ProductionRouting.CompileFullTake(document, plan);
      Program.Check(plan.MusicalDocument.Sha256 == "DB6524F7EC04D39F38513620CAFF84128F6AFDD7A9E0FE3E09F67D5F3E3BDA4C" &&
         score.Bars == 112 && score.Channels is [1, 2, 3, 4] && score.Notes.Length == 1462, "Archived Neon Dreams r4, four voices, 112 bars");
      await Run(exe, bar, score, context, (double)document.TempoMap[0].Bpm, playbackOnly);
   }

   /// <summary>Collauda sul ritorno MIDI solo pad e lead delle otto battute autorizzate della r6.</summary>
   internal static async Task NeonDreamsPhrase(string exe, string documentPath, string planPath, string context, bool playbackOnly)
   {
      using var file = File.OpenRead(documentPath);
      using var planFile = File.OpenRead(planPath);
      var document = MusicalDocument.Read(file);
      var plan = JsonSerializer.Deserialize(planFile, BlueprintJsonContext.Default.ProductionBlueprint) ?? throw new JsonException();
      var full = ProductionRouting.CompileFullTake(document, plan);
      const int start = 24 * Composition.Bar, end = 32 * Composition.Bar;
      Program.Check(plan.MusicalDocument.Sha256 == "61EFD41DD62043B3E477A30E2BFB0F9B6D1CA88654226C34609B43033CAD8ECE",
         "Archived Neon Dreams r6 and matching blueprint");
      var notes = full.Notes.Where(n => n.Channel is 1 or 3 && n.Tick >= start && n.Tick < end)
         .Select(n => n with { Tick = n.Tick - start }).ToArray();
      Program.Check(notes.Length == 48 && notes.Count(n => n.Channel == 1) == 24 &&
         notes.All(n => n.Tick + n.Duration <= end - start), "24 pad and 24 lead notes within the eight-bar take");
      await Run(exe, 26, new Composition(8, [1, 3], notes), context, (double)document.TempoMap[0].Bpm, playbackOnly);
   }

   /// <summary>Estrae dalla r4 le sole note della ripresa, con gli attacchi relativi alla misura 25.</summary>
   internal static Composition ReturnScore(string path)
   {
      using var file = File.OpenRead(path);
      var arrangement = JsonSerializer.Deserialize(file, MusicJsonContext.Default.ThemeArrangement) ?? throw new JsonException();
      var doc = arrangement.Document;
      var section = arrangement.Sections.Single(s => s.Id == "return");
      Program.Check(doc.DocumentId == "four-section-theme" && doc.Revision == 4 && section.FirstBar == 25 && section.LastBar == 32
         && doc.MeterMap is [{ Numerator: 4, Denominator: 4 }] && doc.TempoMap is [{ Bpm: 120 }], "Expected r4 return and fixed musical clock");
      int start = (section.FirstBar - 1) * Composition.Bar;
      var notes = doc.ToScoreNotes().Values.Where(n => n.Tick >= start && n.Tick < section.LastBar * Composition.Bar)
         .Select(n => n with { Tick = n.Tick - start }).OrderBy(n => n.Tick).ThenBy(n => n.Channel).ToArray();
      Program.Check(notes.Length == 42 && notes.Count(n => n.Channel == 1) == 32 && notes.Count(n => n.Channel == 2) == 10
         && notes.All(n => n.Tick + n.Duration <= 8 * Composition.Bar), "32 melody notes and 10 bass notes within bars 25–32");
      return new Composition(8, [1, 2], notes);
   }

   private const string ModernVersion = "2026-07-28";
}
