// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies the Assistant and Co-Composer previews against the eight-bar intro and its 32-bar continuation.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks the Neon Dreams previews, revision binding, protected intro and stage boundaries.</summary>
public sealed class ProductionPreviewTests
{
   /// <summary>Reads the archived score and its independently pinned production blueprint.</summary>
   internal static (MusicalDocument Score, ProductionBlueprint Plan) ReadProduction(string name)
   {
      var assembly = typeof(ProductionPreviewTests).Assembly;
      using var score = assembly.GetManifestResourceStream($"Music.{name}.json")!;
      using var plan = assembly.GetManifestResourceStream($"Music.{name}-blueprint.json")!;
      return (MusicalDocument.Read(score), JsonSerializer.Deserialize(plan, BlueprintJsonContext.Default.ProductionBlueprint)!);
   }

   private static (MusicalDocument Score, ProductionBlueprint Plan) Intro() => ReadProduction("neon-dreams-intro");

   private static MidiPreviewNote[] Events(JsonNode preview) =>
      preview["events"]!.Deserialize(MusicJsonContext.Default.MidiPreviewNoteArray)!;

   /// <summary>Checks the two chord cycles, independent voices, lead entrance and planned duration.</summary>
   [Fact]
   public void ProjectsEightBarsOfNeonDreams()
   {
      var (score, plan) = Intro();
      var report = ProductionPreview.Create(score, plan, token: TestContext.Current.CancellationToken);
      Assert.Equal(110m, (decimal)report["tempoMap"]![0]!["bpm"]!);
      Assert.Equal((4, 4), ((int)report["meterMap"]![0]!["numerator"]!, (int)report["meterMap"]![0]!["denominator"]!));
      Assert.Equal(("A", "natural_minor"), ((string?)report["keyMap"]![0]!["tonic"], (string?)report["keyMap"]![0]!["mode"]));
      var preview = Assert.Single(report["previews"]!.AsArray())!;
      Assert.Equal(("preview", 0, 15360), ((string?)preview["stageId"], (int)preview["startTick"]!, (int)preview["endTickExclusive"]!));
      Assert.Equal(32 * 60_000.0 / 110, (double)preview["plannedDurationMs"]!, 8);
      var events = Events(preview);
      Assert.Equal(62, events.Length);
      Assert.Equal(62, events.DistinctBy(note => note.EventId).Count());
      Assert.All(events, note => Assert.InRange(note.Tick + note.DurationTicks, 1, 15360));
      var voices = events.ToLookup(note => (note.VoiceId, note.Channel));
      Assert.Equal((24, 24, 14), (voices[("pad", 1)].Count(), voices[("bass", 2)].Count(), voices[("lead", 3)].Count()));
      Assert.Equal(7920, voices[("lead", 3)].First().Tick);
      int[][] chords = [[57, 60, 64], [57, 60, 65], [55, 60, 64], [55, 59, 62]];
      for (int bar = 0; bar < 8; bar++)
         Assert.Equal(chords[bar % 4], voices[("pad", 1)].Where(note => note.Tick == bar * 1920).Select(note => note.Pitch));
      Assert.Equal(report.ToJsonString(), ProductionPreview.Create(score, plan, token: TestContext.Current.CancellationToken).ToJsonString());
   }

   /// <summary>Separates the symbolic result from both recording consent and observations in Artist.</summary>
   [Fact]
   public void ReportsRecordingAndReadbackAsPending()
   {
      var (score, plan) = Intro();
      var report = ProductionPreview.Create(score, plan, token: TestContext.Current.CancellationToken);
      Assert.Equal("assistant_offline", (string?)report["mode"]);
      Assert.Equal("awaiting_authorization", (string?)report["preflight"]!["status"]);
      var stages = report["preflight"]!["stages"]!.AsArray();
      Assert.Equal(new[] { "validated", "awaiting_authorization", "blocked_by_dependency" }, stages.Select(stage => (string?)stage!["preflightStatus"]));
      Assert.Equal("record", (string?)Assert.Single(stages[2]!["blockedBy"]!.AsArray()));
      Assert.Equal("not_observed", (string?)report["hostEvidence"]!["trackRouting"]);
      Assert.Equal("not_observed", (string?)report["hostEvidence"]!["midiPlayback"]);
      Assert.Equal("not_measured", (string?)report["hostEvidence"]!["audio"]);
   }

   /// <summary>Resolves each preview independently, including silent time before the lead enters.</summary>
   [Fact]
   public void LimitsEachPreviewToItsOwnParts()
   {
      var (score, plan) = Intro();
      var lead = plan.Stages[0] with { Id = "lead-only", PartIds = ["intro.lead"], ExpectedNotes = 14 };
      var report = ProductionPreview.Create(score, plan with { Stages = [.. plan.Stages, lead] }, token: TestContext.Current.CancellationToken);
      var previews = report["previews"]!.AsArray();
      Assert.Equal(2, previews.Count);
      var scoped = Assert.Single(previews, preview => (string?)preview!["stageId"] == lead.Id)!;
      Assert.Equal((7680, 15360), ((int)scoped["startTick"]!, (int)scoped["endTickExclusive"]!));
      Assert.Equal(16 * 60_000.0 / 110, (double)scoped["plannedDurationMs"]!, 8);
      var events = Events(scoped);
      Assert.Equal(14, events.Length);
      Assert.All(events, note => Assert.Equal(("intro.lead", 3), (note.PartId, note.Channel)));
   }

   /// <summary>A preview depending on the unapproved recording produces no events.</summary>
   [Fact]
   public void OmitsPreviewBlockedByRecording()
   {
      var (score, plan) = Intro();
      var later = plan.Stages[0] with { Id = "after-record", DependsOn = ["record"] };
      var report = ProductionPreview.Create(score, plan with { Stages = [.. plan.Stages, later] }, token: TestContext.Current.CancellationToken);
      Assert.Equal("preview", (string?)Assert.Single(report["previews"]!.AsArray())!["stageId"]);
      var blocked = Assert.Single(report["preflight"]!["stages"]!.AsArray(), stage => (string?)stage!["id"] == later.Id);
      Assert.Equal("blocked_by_dependency", (string?)blocked!["preflightStatus"]);
   }

   /// <summary>Rejects changed score data before reporting a preview for an approved document identity.</summary>
   [Fact]
   public void RejectsChangedScoreWithSameIdAndRevision()
   {
      var (score, plan) = Intro();
      var changed = score with { Notes = score.Notes.SetItem(0, score.Notes[0] with { Pitch = 58 }) };
      Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() => ProductionPreview.Create(changed, plan, token: TestContext.Current.CancellationToken)).Message);
   }

   /// <summary>Compares every note and part before bar nine with the independently pinned Assistant score.</summary>
   [Fact]
   public void CoComposerPreservesAllEightIntroBars()
   {
      var (original, introPlan) = Intro();
      var (proposal, plan) = ReadProduction("neon-dreams-32-r2");
      var assistant = ProductionPreview.Create(original, introPlan, token: TestContext.Current.CancellationToken);
      var report = ProductionPreview.Create(proposal, plan, original, token: TestContext.Current.CancellationToken);
      var before = Events(Assert.Single(assistant["previews"]!.AsArray())!);
      var after = Events(Assert.Single(report["previews"]!.AsArray())!);
      Assert.Equal(62, before.Length);
      Assert.Equal(before, after.Where(note => note.Tick < 15360));
      var introParts = proposal.Parts.Where(part => part.StartTick < 15360).ToArray();
      Assert.Equal(original.Parts.ToArray(), introParts);
      var ids = introParts.Select(part => part.Id).ToHashSet();
      Assert.Equal(original.Notes.ToArray(), proposal.Notes.Where(note => ids.Contains(note.PartId)));
      Assert.Equal(original.Voices.ToArray(), proposal.Voices.Where(voice => introParts.Any(part => part.VoiceId == voice.Id)));
      Assert.Equal(original.TempoMap.ToArray(), proposal.TempoMap.Where(change => change.Tick < 15360));
      Assert.Equal(original.MeterMap.ToArray(), proposal.MeterMap.Where(change => change.Tick < 15360));
      Assert.Equal(original.KeyMap.ToArray(), proposal.KeyMap.Where(change => change.Tick < 15360));
      var locked = report["protectedIntro"]!;
      Assert.Equal((original.DocumentId, 1, 0, 15360, 62), ((string)locked["documentId"]!, (int)locked["revision"]!,
         (int)locked["startTick"]!, (int)locked["endTickExclusive"]!, (int)locked["matchingEvents"]!));
   }

   /// <summary>Checks the two themes, their register and rhythmic contrast, and the complete 32-bar preview.</summary>
   [Fact]
   public void DevelopsThemeAAndOpensThemeBOnBarTwentyFive()
   {
      var (proposal, plan) = ReadProduction("neon-dreams-32-r2");
      var report = ProductionPreview.Create(proposal, plan, Intro().Score, token: TestContext.Current.CancellationToken);
      Assert.Equal("co_composer_offline", (string?)report["mode"]);
      Assert.Equal(2, (int)report["preflight"]!["musicalDocument"]!["revision"]!);
      Assert.Equal("awaiting_authorization", (string?)report["preflight"]!["status"]);
      var preview = Assert.Single(report["previews"]!.AsArray())!;
      Assert.Equal((0, 61440), ((int)preview["startTick"]!, (int)preview["endTickExclusive"]!));
      Assert.Equal(128 * 60_000.0 / 110, (double)preview["plannedDurationMs"]!, 8);
      var events = Events(preview);
      Assert.Equal(366, events.Length);
      Assert.Equal(Enumerable.Range(0, 32), events.Select(note => note.Tick / 1920).Distinct());
      var themeA = events.Where(note => note.Tick >= 15360 && note.Tick < 46080).ToArray();
      var themeB = events.Where(note => note.Tick >= 46080).ToArray();
      Assert.Equal(232, themeA.Length);
      Assert.Equal(72, themeB.Length);
      Assert.All(themeA, note => Assert.StartsWith("theme-a.", note.PartId));
      Assert.All(themeB, note => Assert.StartsWith("theme-b.", note.PartId));
      var arpeggio = events.Where(note => note.Channel == 4).ToArray();
      Assert.Equal(64, arpeggio.Length);
      Assert.Equal((30720, 45840), (arpeggio[0].Tick, arpeggio[^1].Tick));
      var opening = themeA.Where(note => note.VoiceId == "lead" && note.Tick < 17280);
      Assert.Equal(new[] { (15600, 69), (16080, 72), (16560, 76) }, opening.Select(note => (note.Tick, note.Pitch)));
      var firstLeadB = themeB.First(note => note.VoiceId == "lead");
      Assert.Equal((46080, 960, 81), (firstLeadB.Tick, firstLeadB.DurationTicks, firstLeadB.Pitch));
   }

   /// <summary>Rejects changes to the protected performance or its musical context, even with the same event count.</summary>
   [Theory]
   [InlineData("pitch")]
   [InlineData("duration")]
   [InlineData("velocity")]
   [InlineData("offset")]
   [InlineData("id")]
   [InlineData("extra")]
   [InlineData("removed")]
   [InlineData("part")]
   [InlineData("channel")]
   [InlineData("tempo")]
   [InlineData("meter")]
   [InlineData("key")]
   public void RejectsChangesInsideProtectedIntro(string field)
   {
      var (original, _) = Intro();
      var (proposal, plan) = ReadProduction("neon-dreams-32-r2");
      var note = original.Notes[0];
      original = field switch
      {
         "pitch" => original with { Notes = original.Notes.SetItem(0, note with { Pitch = note.Pitch + 1 }) },
         "duration" => original with { Notes = original.Notes.SetItem(0, note with { DurationTicks = 1919 }) },
         "velocity" => original with { Notes = original.Notes.SetItem(0, note with { Velocity = 1 }) },
         "offset" => original with { Notes = original.Notes.SetItem(0, note with { OffsetTick = 1 }) },
         "id" => original with { Notes = original.Notes.SetItem(0, note with { Id = "other" }) },
         "extra" => original with { Notes = original.Notes.Add(note with { Id = "extra" }) },
         "removed" => original with { Notes = original.Notes.RemoveAt(0) },
         "part" => original with { Parts = original.Parts.SetItem(2, original.Parts[2] with { StartTick = 7679 }) },
         "channel" => original with { Voices = original.Voices.SetItem(0, original.Voices[0] with { Channel = 8 }) },
         "tempo" => original with { TempoMap = original.TempoMap.Add(new(15359, 120)) },
         "meter" => original with { MeterMap = original.MeterMap.Add(new(15359, 3, 4)) },
         "key" => original with { KeyMap = original.KeyMap.Add(new(15359, "C", "major")) },
         _ => throw new ArgumentOutOfRangeException(nameof(field))
      };
      Assert.Equal("protected_intro_changed", Assert.Throws<ArgumentException>(() => ProductionPreview.Create(proposal, plan, original, token: TestContext.Current.CancellationToken)).Message);
   }

   /// <summary>Requires a real extension of the specified revision and a blueprint pinned to the proposal.</summary>
   [Fact]
   public void RequiresNewMaterialAndTheMatchingRevisionAndPlan()
   {
      var (original, introPlan) = Intro();
      var (proposal, plan) = ReadProduction("neon-dreams-32-r2");
      foreach (var other in new[] { original with { DocumentId = "other" }, original with { Revision = 2 } })
         Assert.Equal("expected_extension_of_original_revision", Assert.Throws<ArgumentException>(() => ProductionPreview.Create(proposal, plan, other, token: TestContext.Current.CancellationToken)).Message);
      Assert.Equal("missing_continuation_events", Assert.Throws<ArgumentException>(() =>
         ProductionPreview.Create(original with { Revision = 2 }, plan, original, token: TestContext.Current.CancellationToken)).Message);
      Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() => ProductionPreview.Create(proposal, introPlan, original, token: TestContext.Current.CancellationToken)).Message);
   }

   /// <summary>A later edit to theme B can still be checked directly against the original eight bars.</summary>
   [Fact]
   public void AllowsRevisingTheContinuationAgainstTheSameIntro()
   {
      var (original, _) = Intro();
      var (proposal, plan) = ReadProduction("neon-dreams-32-r2");
      var last = proposal.Notes[^1];
      var revised = proposal with { Revision = 3, Notes = proposal.Notes.SetItem(proposal.Notes.Length - 1, last with { Velocity = 99 }) };
      string hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(revised, MusicJsonContext.Default.MusicalDocument)));
      var revisedPlan = plan with { MusicalDocument = plan.MusicalDocument with { Revision = 3, Sha256 = hash } };
      var report = ProductionPreview.Create(revised, revisedPlan, original, token: TestContext.Current.CancellationToken);
      Assert.Equal(62, (int)report["protectedIntro"]!["matchingEvents"]!);
      var events = Events(Assert.Single(report["previews"]!.AsArray())!);
      Assert.Equal(99, Assert.Single(events, note => note.EventId == last.Id).Velocity);
   }
}
