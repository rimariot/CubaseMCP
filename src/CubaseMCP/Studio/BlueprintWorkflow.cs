// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Esegue la simulazione offline del Blueprint e riprende le fasi pendenti da un checkpoint atomico.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Midi;
using CubaseMCP.Music;

namespace CubaseMCP.Studio;

/// <summary>Riscontro offline della fase, riferito agli eventi MIDI ordinati della partitura.</summary>
internal sealed record BlueprintStageReceipt(string StageId, string Capability, int NoteCount, string EventsSha256);

/// <summary>Calcola l'esito simbolico di una fase usando le ricevute già acquisite, senza effetti esterni.</summary>
internal delegate BlueprintStageReceipt SimulateBlueprintStage(MusicalDocument score, BlueprintStage stage,
   IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token);

/// <summary>Salva ogni fase simulata nello stesso archivio atomico usato dai workflow di studio.</summary>
internal sealed class BlueprintWorkflow(StudioStore store, SimulateBlueprintStage simulate)
{
   private const string Kind = "blueprint-offline";

   /// <summary>Riapre lo stesso run oppure ne crea uno nuovo ed esegue al massimo il numero di fasi richiesto.</summary>
   internal JsonObject Run(ProductionBlueprint plan, MusicalDocument score, BlueprintApproval? approval,
      Guid runId, bool resume, int maxStages, CancellationToken token)
   {
      ArgumentOutOfRangeException.ThrowIfLessThan(maxStages, 1);
      token.ThrowIfCancellationRequested();
      var preflight = plan.Preflight(score, approval);
      var stages = plan.Stages.ToDictionary(stage => stage.Id);
      var order = preflight["stages"]!.AsArray();
      string id = runId.ToString("N");
      using var held = store.Lock();
      var checkpoint = resume ? store.Get(Kind, id) : new JsonObject
      {
         ["formatVersion"] = 1, ["kind"] = Kind, ["id"] = id, ["blueprintId"] = plan.BlueprintId,
         ["blueprintSha256"] = preflight["blueprintSha256"]!.DeepClone(),
         ["musicalDocument"] = preflight["musicalDocument"]!.DeepClone(), ["completedStages"] = new JsonArray()
      };
      if (!JsonNode.DeepEquals(checkpoint["blueprintId"], preflight["blueprintId"]) ||
         !JsonNode.DeepEquals(checkpoint["blueprintSha256"], preflight["blueprintSha256"]) ||
         !JsonNode.DeepEquals(checkpoint["musicalDocument"], preflight["musicalDocument"]))
         throw new StudioFault("checkpoint_blueprint_mismatch");
      var completed = ReadReceipts(checkpoint, stages);
      if (!resume) store.Save(checkpoint, overwrite: false);

      var executed = new JsonArray();
      string status = "completed";
      foreach (var row in order)
      {
         token.ThrowIfCancellationRequested();
         var stage = stages[(string)row!["id"]!];
         if (completed.ContainsKey(stage.Id)) continue;
         if ((string?)row["approval"] == "missing" || !stage.DependsOn.All(completed.ContainsKey))
         {
            status = "awaiting_authorization";
            continue;
         }
         if (executed.Count == maxStages)
         {
            status = "paused";
            break;
         }

         var receipt = simulate(score, stage, completed, token);
         CheckReceipt(receipt, stage);
         // Da questo controllo al salvataggio atomico il commit della fase procede fino in fondo.
         token.ThrowIfCancellationRequested();
         checkpoint["completedStages"]!.AsArray().Add(JsonSerializer.SerializeToNode(receipt, BlueprintJsonContext.Default.BlueprintStageReceipt));
         store.Save(checkpoint);
         completed.Add(stage.Id, receipt);
         executed.Add((JsonNode?)stage.Id);
      }

      return new() { ["mode"] = "offline_simulation", ["status"] = status, ["executedStages"] = executed, ["checkpoint"] = checkpoint };
   }

   private static Dictionary<string, BlueprintStageReceipt> ReadReceipts(JsonObject checkpoint, Dictionary<string, BlueprintStage> stages)
   {
      var receipts = checkpoint["completedStages"]?.Deserialize(BlueprintJsonContext.Default.BlueprintStageReceiptArray)
         ?? throw new StudioFault("invalid_blueprint_checkpoint");
      var completed = new Dictionary<string, BlueprintStageReceipt>(StringComparer.Ordinal);
      foreach (var receipt in receipts)
      {
         if (receipt is null || !stages.TryGetValue(receipt.StageId, out var stage) ||
            !stage.DependsOn.All(completed.ContainsKey) || !completed.TryAdd(stage.Id, receipt))
            throw new StudioFault("invalid_blueprint_checkpoint");
         CheckReceipt(receipt, stage);
      }
      return completed;
   }

   private static void CheckReceipt(BlueprintStageReceipt receipt, BlueprintStage stage)
   {
      if (receipt.StageId != stage.Id || receipt.Capability != stage.Capability || receipt.NoteCount != stage.ExpectedNotes ||
         receipt.EventsSha256.Length != 64 || !receipt.EventsSha256.All(char.IsAsciiHexDigit))
         throw new StudioFault("invalid_stage_receipt");
   }

   /// <summary>Proietta le note della fase e confronta la verifica con la ricevuta della presa simulata richiesta.</summary>
   internal static BlueprintStageReceipt Simulate(MusicalDocument score, BlueprintStage stage,
      IReadOnlyDictionary<string, BlueprintStageReceipt> completed, CancellationToken token)
   {
      var preview = DocumentReview.Preview(score, token);
      var parts = stage.PartIds.ToHashSet(StringComparer.Ordinal);
      var scope = preview with { Events = preview.Events.Where(note => parts.Contains(note.PartId)).ToArray() };
      string digest = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(scope, MusicJsonContext.Default.DocumentPreview)));
      if (stage.Capability == ComposerSession.Passive &&
         !stage.DependsOn.Select(id => completed[id]).Any(r => r.Capability == ComposerSession.Record && r.EventsSha256 == digest))
         throw new StudioFault("simulated_take_mismatch");
      return new(stage.Id, stage.Capability, scope.Events.Length, digest);
   }
}
