// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Checks the offline production preflight against the reproducible r4 score and scoped approvals.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Verifies revision binding, graph ordering and permission propagation without a DAW.</summary>
public sealed class ProductionBlueprintTests
{
   private static T Read<T>(string name, JsonTypeInfo<T> type)
   {
      using var file = typeof(ProductionBlueprintTests).Assembly.GetManifestResourceStream($"Music.{name}.json")!;
      return JsonSerializer.Deserialize(file, type)!;
   }

   /// <summary>Reproducible r4 score shared by the preflight and checkpoint tests.</summary>
   internal static readonly MusicalDocument Score = R4();

   private static MusicalDocument R4()
   {
      var json = MusicJsonContext.Default;
      return ThemeArrangement.Create(Read("two-bar-motif-r1", json.MusicalDocument), Read("two-bar-motif-variation", json.RhythmVariationQuery))
         .ReviseVelocity(Read("four-section-pad-velocity", json.VelocityEdit)).ApplyReturnTransition()
         .ReviseDensity(Read("four-section-return-density", json.DensityEdit)).Document;
   }

   /// <summary>Reads a fresh copy of the archived return blueprint for each test.</summary>
   internal static ProductionBlueprint Plan() => Read("four-section-return-blueprint", BlueprintJsonContext.Default.ProductionBlueprint);

   /// <summary>Resolves out-of-order stages and the two return parts, and propagates a missing recording approval.</summary>
   [Fact]
   public void ResolvesTheR4ReturnInDependencyOrder()
   {
      var plan = Plan();
      Array.Reverse(plan.Stages);
      var report = plan.Preflight(Score);
      Assert.Equal(180, Score.Notes.Length);
      Assert.Equal("awaiting_authorization", (string?)report["status"]);
      var stages = report["stages"]!.AsArray();
      Assert.Equal(new[] { "preview", "record", "verify" }, stages.Select(s => (string?)s!["id"]));
      Assert.Equal(new[] { "validated", "awaiting_authorization", "blocked_by_dependency" }, stages.Select(s => (string?)s!["preflightStatus"]));
      Assert.Equal(new[] { "not_required", "missing", "not_required" }, stages.Select(s => (string?)s!["approval"]));
      Assert.Equal("record", (string?)Assert.Single(stages[2]!["blockedBy"]!.AsArray()));
      Assert.All(stages, s => Assert.Equal((42, 46080, 61440), ((int)s!["noteCount"]!, (int)s["startTick"]!, (int)s["endTickExclusive"]!)));
      Assert.Equal(report.ToJsonString(), plan.Preflight(Score).ToJsonString());
   }

   /// <summary>Scopes an approval to one stage of one immutable plan, including resources and recovery policy.</summary>
   [Fact]
   public void ApprovalOnlyResolvesItsOwnStageAndPlan()
   {
      var plan = Plan();
      var approval = new BlueprintApproval((string)plan.Preflight(Score)["blueprintSha256"]!, ["record"]);
      var approved = plan.Preflight(Score, approval);
      Assert.Equal("validated", (string?)approved["status"]);
      Assert.Equal("granted_for_preflight", (string?)approved["stages"]![1]!["approval"]);
      Assert.All(approved["stages"]!.AsArray(), s => Assert.Equal("validated", (string?)s!["preflightStatus"]));
      Assert.Throws<ArgumentException>(() => plan.Preflight(Score, approval with { StageIds = ["unknown"] }));
      Assert.Throws<ArgumentException>(() => plan.Preflight(Score, approval with { StageIds = ["record", "record"] }));
      plan.Stages[1] = plan.Stages[1] with { MaxAttempts = 2 };
      Assert.Equal("approval_blueprint_mismatch", Assert.Throws<ArgumentException>(() => plan.Preflight(Score, approval)).Message);
   }

   /// <summary>Keeps independent stages available and reports only the missing prerequisite at a join.</summary>
   [Fact]
   public void PartialApprovalBlocksOnlyDependentStages()
   {
      var source = Plan();
      var first = source.Stages[1];
      var second = first with { Id = "second-record" };
      var verify = source.Stages[2] with { DependsOn = [first.Id, second.Id] };
      var plan = source with { Stages = [verify, second, source.Stages[0], first] };
      var approval = new BlueprintApproval((string)plan.Preflight(Score)["blueprintSha256"]!, [first.Id]);
      var report = plan.Preflight(Score, approval);
      var rows = report["stages"]!.AsArray().ToDictionary(s => (string)s!["id"]!);
      Assert.Equal("validated", (string?)rows[first.Id]!["preflightStatus"]);
      Assert.Equal("awaiting_authorization", (string?)rows[second.Id]!["preflightStatus"]);
      Assert.Equal(second.Id, (string?)Assert.Single(rows[verify.Id]!["blockedBy"]!.AsArray()));
   }

   /// <summary>Rejects both a different revision and changed notes carrying the approved revision number.</summary>
   [Fact]
   public void RequiresThePinnedDocumentContent()
   {
      var plan = Plan();
      var changed = Score with { Notes = Score.Notes.SetItem(0, Score.Notes[0] with { Velocity = 1 }) };
      foreach (var other in new[] { Score with { Revision = 3 }, Score with { DocumentId = "other" }, changed })
         Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() => plan.Preflight(other)).Message);
   }

   /// <summary>Rejects invalid graphs, undefined resources and capabilities, or unsatisfied score conditions.</summary>
   [Theory]
   [InlineData("missing", "invalid_dependency")]
   [InlineData("duplicateDependency", "invalid_dependency")]
   [InlineData("cycle", "dependency_cycle")]
   [InlineData("self", "dependency_cycle")]
   [InlineData("duplicateStage", "invalid_or_duplicate_stage_id")]
   [InlineData("resource", "invalid_part_scope")]
   [InlineData("notes", "expected_note_count_mismatch")]
   [InlineData("capability", "unsupported_capability")]
   [InlineData("attempts", "invalid_stage_policy")]
   public void RejectsInvalidPlans(string problem, string reason)
   {
      var plan = Plan();
      var stage = plan.Stages[0];
      plan.Stages[0] = problem switch
      {
         "missing" => stage with { DependsOn = ["missing"] },
         "duplicateDependency" => stage with { DependsOn = ["verify", "verify"] },
         "cycle" => stage with { DependsOn = ["verify"] },
         "self" => stage with { DependsOn = ["preview"] },
         "duplicateStage" => stage with { Id = "record" },
         "resource" => stage with { PartIds = ["missing"] },
         "notes" => stage with { ExpectedNotes = 40 },
         "capability" => stage with { Capability = "unknown" },
         _ => stage with { MaxAttempts = 0 }
      };
      Assert.StartsWith(reason, Assert.Throws<ArgumentException>(() => plan.Preflight(Score)).Message);
   }
}
