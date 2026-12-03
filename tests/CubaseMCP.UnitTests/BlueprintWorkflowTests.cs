// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Verifies durable offline r4 checkpoints and counts stage invocations across workflow restarts.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.IO.Pipes;
using System.Text;
using System.Text.Json.Nodes;
using CubaseMCP.Music;
using CubaseMCP.Studio;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Checks recovery from a fresh workflow instance backed by the same on-disk journal.</summary>
public sealed class BlueprintWorkflowTests : IDisposable
{
   private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("CubaseMCP-blueprint-");
   private readonly Guid id = Guid.NewGuid();
   private readonly ProductionBlueprint plan = ProductionBlueprintTests.Plan();
   private readonly MusicalDocument score = ProductionBlueprintTests.Score;
   private readonly List<string> calls = [];

   private BlueprintApproval Approval => new((string)plan.Preflight(score)["blueprintSha256"]!, ["record"]);

   private BlueprintStageReceipt CountInvocation(MusicalDocument document, BlueprintStage stage,
      IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token)
   {
      calls.Add(stage.Id);
      return BlueprintWorkflow.Simulate(document, stage, completed, token);
   }

   private JsonObject Run(bool resume, int limit, BlueprintApproval? approval = null, SimulateBlueprintStage? simulate = null,
      CancellationToken? token = null) =>
      new BlueprintWorkflow(new StudioStore(directory.FullName), simulate ?? CountInvocation)
         .Run(plan, score, approval, id, resume, limit, token ?? TestContext.Current.CancellationToken);

   private JsonObject SavedCheckpoint()
   {
      var store = new StudioStore(directory.FullName);
      using var held = store.Lock();
      return store.Get("blueprint-offline", id.ToString("N"));
   }

   private void CheckRecovery(JsonObject before, BlueprintApproval? approval, string[] remaining, string[] expectedCalls)
   {
      var resumed = Run(true, 3, approval);
      Assert.Equal("completed", (string?)resumed["status"]);
      Assert.Equal(remaining, resumed["executedStages"]!.AsArray().Select(s => (string?)s));
      var receipts = resumed["checkpoint"]!["completedStages"]!.AsArray();
      Assert.Equal(new[] { "preview", "record", "verify" }, receipts.Select(r => (string?)r!["stageId"]));
      Assert.All(receipts, r => Assert.Equal(42, (int)r!["noteCount"]!));
      var previous = before["completedStages"]!.AsArray();
      for (int i = 0; i < previous.Count; i++) Assert.True(JsonNode.DeepEquals(previous[i], receipts[i]));
      Assert.Empty(Run(true, 3)["executedStages"]!.AsArray());
      Assert.True(JsonNode.DeepEquals(resumed["checkpoint"], SavedCheckpoint()));
      Assert.Equal(expectedCalls, calls);
   }

   /// <summary>Changes one observed return note and restores the observation before resuming the same run.</summary>
   [Fact]
   public void ConflictingReadbackResumesAfterTheExpectedTakeIsRestored()
   {
      var before = Run(false, 2, Approval)["checkpoint"]!.AsObject();
      var original = score.Notes.First(n => n.PartId == "return.bass");
      var changed = original with { Velocity = original.Velocity == 1 ? 2 : 1 };
      var observed = score with { Notes = score.Notes.Replace(original, changed) };
      BlueprintStageReceipt ReadChangedTake(MusicalDocument _, BlueprintStage stage,
         IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token) =>
         CountInvocation(observed, stage, completed, token);

      Assert.Equal("simulated_take_mismatch", Assert.Throws<StudioFault>(() => Run(true, 3, simulate: ReadChangedTake)).Message);
      Assert.True(JsonNode.DeepEquals(before, SavedCheckpoint()));
      CheckRecovery(before, null, ["verify"], ["preview", "record", "verify", "verify"]);
   }

   /// <summary>A lost client reply after commit leaves the simulated recording available for verification.</summary>
   [Fact]
   public async Task LostClientReplyAfterCommitSkipsRecordingOnResume()
   {
      var before = Run(false, 1)["checkpoint"]!.AsObject();
      var reply = Encoding.UTF8.GetBytes(Run(true, 1, Approval).ToJsonString());
      await Assert.ThrowsAsync<EndOfStreamException>(() => DropReply(reply, reader => reader.ReadExactly(new byte[reply.Length])));
      var saved = SavedCheckpoint();
      Assert.Equal(new[] { "preview", "record" }, saved["completedStages"]!.AsArray().Select(r => (string?)r!["stageId"]));
      Assert.True(JsonNode.DeepEquals(before["completedStages"]![0], saved["completedStages"]![0]));
      CheckRecovery(saved, null, ["verify"], ["preview", "record", "verify"]);
   }

   /// <summary>An incomplete stage receipt leaves record pending and still subject to approval.</summary>
   [Fact]
   public async Task DisconnectedStageBeforeCommitResumesFromPreview()
   {
      var before = Run(false, 1)["checkpoint"]!.AsObject();
      byte[] expected = Convert.FromHexString((string)before["completedStages"]![0]!["eventsSha256"]!);
      void RunWithReadback(Stream reader)
      {
         Run(true, 1, Approval, (document, stage, completed, token) =>
         {
            var receipt = CountInvocation(document, stage, completed, token);
            var received = new byte[expected.Length];
            reader.ReadExactly(received);
            Assert.Equal(receipt.EventsSha256, Convert.ToHexString(received));
            return receipt;
         });
      }
      await Assert.ThrowsAsync<EndOfStreamException>(() => DropReply(expected, RunWithReadback));
      Assert.True(JsonNode.DeepEquals(before, SavedCheckpoint()));
      Assert.Equal("awaiting_authorization", (string?)Run(true, 3)["status"]);
      CheckRecovery(before, Approval, ["record", "verify"], ["preview", "record", "record", "verify"]);
   }

   private static async Task DropReply(byte[] reply, Action<Stream> receive)
   {
      using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
      timeout.CancelAfter(TimeSpan.FromSeconds(10));
      string pipe = "cubasemcp-" + Guid.NewGuid().ToString("N");
      using var reader = new NamedPipeServerStream(pipe, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
      using var writer = new NamedPipeClientStream(".", pipe, PipeDirection.Out, PipeOptions.Asynchronous);
      var listening = reader.WaitForConnectionAsync(timeout.Token);
      await writer.ConnectAsync(timeout.Token);
      await listening;
      var reading = Task.Run(() => receive(reader), timeout.Token);
      try { await writer.WriteAsync(reply.AsMemory(0, reply.Length / 2), timeout.Token); }
      finally { writer.Close(); }
      await reading.WaitAsync(timeout.Token);
   }

   /// <summary>Requests cancellation after computing a stage but before committing its receipt to disk.</summary>
   [Theory]
   [InlineData(1)]
   [InlineData(2)]
   public void CancelledStageRemainsPendingUntilExplicitResume(int savedStages)
   {
      var before = Run(false, savedStages, Approval)["checkpoint"]!.AsObject();
      using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
      BlueprintStageReceipt CancelAfterCalculation(MusicalDocument document, BlueprintStage stage,
         IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token)
      {
         var receipt = CountInvocation(document, stage, completed, token);
         stop.Cancel();
         return receipt;
      }
      var cancelled = Assert.ThrowsAny<OperationCanceledException>(() => Run(true, 3, Approval, CancelAfterCalculation, stop.Token));
      Assert.Equal(stop.Token, cancelled.CancellationToken);
      Assert.True(JsonNode.DeepEquals(before, SavedCheckpoint()));
      if (savedStages == 1)
         CheckRecovery(before, Approval, ["record", "verify"], ["preview", "record", "record", "verify"]);
      else
         CheckRecovery(before, null, ["verify"], ["preview", "record", "verify", "verify"]);
   }

   /// <summary>Counts real simulation calls before and after each r4 stage boundary, including a completed-run retry.</summary>
   [Theory]
   [InlineData(1)]
   [InlineData(2)]
   public void ResumesOnlyUnfinishedStages(int limit)
   {
      string[] order = ["preview", "record", "verify"];
      var first = Run(false, limit, Approval);
      Assert.Equal("paused", (string?)first["status"]);
      Assert.Equal(order.Take(limit), calls);
      var previous = first["checkpoint"]!["completedStages"]!.AsArray();
      Assert.Equal(limit, previous.Count);

      // When record is already committed, verification only needs its persisted receipt.
      var resumed = Run(true, 3, limit == 1 ? Approval : null);
      Assert.Equal("completed", (string?)resumed["status"]);
      Assert.Equal(order.Skip(limit), resumed["executedStages"]!.AsArray().Select(s => (string?)s));
      var receipts = resumed["checkpoint"]!["completedStages"]!.AsArray();
      Assert.Equal(order, receipts.Select(s => (string?)s!["stageId"]));
      Assert.All(receipts, s => Assert.Equal(42, (int)s!["noteCount"]!));
      for (int i = 0; i < previous.Count; i++) Assert.True(JsonNode.DeepEquals(previous[i], receipts[i]));

      var again = Run(true, 3);
      Assert.Empty(again["executedStages"]!.AsArray());
      Assert.True(JsonNode.DeepEquals(resumed["checkpoint"], again["checkpoint"]));
      Assert.Equal(order, calls);
   }

   /// <summary>Preserves the last committed stage when the next offline computation is interrupted.</summary>
   [Fact]
   public void InterruptedVerificationResumesFromRecordedTake()
   {
      BlueprintStageReceipt Interrupt(MusicalDocument document, BlueprintStage stage,
         IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token)
      {
         if (stage.Id != "verify") return CountInvocation(document, stage, completed, token);
         calls.Add(stage.Id);
         throw new OperationCanceledException();
      }
      Assert.Throws<OperationCanceledException>(() => Run(false, 3, Approval, Interrupt));
      var resumed = Run(true, 3);
      Assert.Equal("completed", (string?)resumed["status"]);
      Assert.Equal("verify", (string?)Assert.Single(resumed["executedStages"]!.AsArray()));
      Assert.Equal(new[] { "preview", "record", "verify", "verify" }, calls);
   }

   /// <summary>Checks missing authorization, repeat starts, plan binding and a missing checkpoint.</summary>
   [Fact]
   public void BlockedOrMismatchedRequestsPreserveProgress()
   {
      Assert.Throws<StudioFault>(() => Run(true, 3));
      var waiting = Run(false, 3);
      Assert.Equal("awaiting_authorization", (string?)waiting["status"]);
      Assert.Equal("record_already_exists", Assert.Throws<StudioFault>(() => Run(false, 3, Approval)).Message);
      var stillWaiting = Run(true, 3);
      Assert.True(JsonNode.DeepEquals(waiting["checkpoint"], stillWaiting["checkpoint"]));
      var changed = plan with { Goal = "Different run" };
      var workflow = new BlueprintWorkflow(new StudioStore(directory.FullName), CountInvocation);
      var token = TestContext.Current.CancellationToken;
      Assert.Equal("checkpoint_blueprint_mismatch", Assert.Throws<StudioFault>(() => workflow.Run(changed, score, null, id, true, 3, token)).Message);
      Assert.Equal("musical_document_mismatch", Assert.Throws<ArgumentException>(() =>
         workflow.Run(plan, score with { Revision = 3 }, null, id, true, 3, token)).Message);
      Assert.Equal(new[] { "preview" }, calls);
      Assert.Equal("completed", (string?)Run(true, 3, Approval)["status"]);
      Assert.Equal(new[] { "preview", "record", "verify" }, calls);
   }

   /// <summary>A missing prerequisite or a differing simulated take cannot be reported as verified.</summary>
   [Theory]
   [InlineData(true, "invalid_blueprint_checkpoint")]
   [InlineData(false, "simulated_take_mismatch")]
   public void RejectsInconsistentReceipts(bool removePreview, string reason)
   {
      var checkpoint = Run(false, 2, Approval)["checkpoint"]!.AsObject();
      var receipts = checkpoint["completedStages"]!.AsArray();
      if (removePreview) receipts.RemoveAt(0);
      else receipts[1]!["eventsSha256"] = new string('0', 64);
      var store = new StudioStore(directory.FullName);
      using (store.Lock()) store.Save(checkpoint);

      Assert.Equal(reason, Assert.Throws<StudioFault>(() => Run(true, 3)).Message);
      using (store.Lock()) Assert.True(JsonNode.DeepEquals(checkpoint, store.Get("blueprint-offline", id.ToString("N"))));
      Assert.Equal(1, calls.Count(s => s == "record"));
   }

   /// <summary>Rejects a second caller while a stage is running under the shared store lock.</summary>
   [Fact]
   public void ConcurrentResumeCannotDispatchTheSameStage()
   {
      BlueprintStageReceipt WhileRunning(MusicalDocument document, BlueprintStage stage,
         IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token)
      {
         Assert.Equal("studio_busy", Assert.Throws<StudioFault>(() => Run(true, 1)).Message);
         return CountInvocation(document, stage, completed, token);
      }
      Run(false, 1, simulate: WhileRunning);
      Assert.Equal("completed", (string?)Run(true, 3, Approval)["status"]);
      Assert.Equal(new[] { "preview", "record", "verify" }, calls);
   }

   /// <summary>Removes the private checkpoint directory created for this test instance.</summary>
   public void Dispose() => directory.Delete(recursive: true);
}
