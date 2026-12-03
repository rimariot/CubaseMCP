// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Valida offline le fasi di un piano produttivo rispetto a una revisione immutabile della partitura.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Protocol;

namespace CubaseMCP.Studio;

/// <summary>Identifica il contenuto della revisione con il digest del documento musicale v1.</summary>
internal sealed record BlueprintDocument(string DocumentId, int Revision, string Sha256)
{
   /// <summary>Calcola l'identità della partitura con la serializzazione canonica usata nel preflight.</summary>
   internal static BlueprintDocument From(MusicalDocument document) => new(document.DocumentId, document.Revision,
      Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(document, MusicJsonContext.Default.MusicalDocument))));
}

/// <summary>Descrive le dipendenze, le risorse musicali e le condizioni previste per una fase.</summary>
internal sealed record BlueprintStage(string Id, string[] DependsOn, string Capability, string[] PartIds, int ExpectedNotes,
   string Acceptance, int MaxAttempts, string OnFailure);

/// <summary>Autorizzazioni dichiarate per il solo preflight, circoscritte alle fasi della specifica impronta.</summary>
internal sealed record BlueprintApproval(string BlueprintSha256, string[] StageIds);

/// <summary>Piano produttivo v1 riferito ai dati di una partitura esterna.</summary>
internal sealed record ProductionBlueprint(int SchemaVersion, string BlueprintId, string Goal, BlueprintDocument MusicalDocument,
   BlueprintStage[] Stages)
{
   /// <summary>Controlla il documento, risolve il grafo e restituisce lo stato del preflight per ciascuna fase.</summary>
   internal JsonObject Preflight(MusicalDocument document, BlueprintApproval? approval = null)
   {
      document.Validate();
      if (SchemaVersion != 1 || string.IsNullOrWhiteSpace(BlueprintId) || string.IsNullOrWhiteSpace(Goal) || Stages.Length == 0)
         throw new ArgumentException("Expected a v1 blueprint with ID, goal and stages.");
      if (MusicalDocument.DocumentId != document.DocumentId || MusicalDocument.Revision != document.Revision ||
         !string.Equals(MusicalDocument.Sha256, BlueprintDocument.From(document).Sha256, StringComparison.OrdinalIgnoreCase))
         throw new ArgumentException("musical_document_mismatch");
      var json = BlueprintJsonContext.Default;
      string planHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(this, json.ProductionBlueprint)));
      var order = DependencyOrder();
      var granted = new HashSet<string>(StringComparer.Ordinal);
      if (approval is not null)
      {
         if (!string.Equals(approval.BlueprintSha256, planHash, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("approval_blueprint_mismatch");
         var eligible = order.Where(stage => stage.Capability == ComposerSession.Record).Select(stage => stage.Id).ToHashSet();
         foreach (string id in approval.StageIds)
            if (!eligible.Contains(id) || !granted.Add(id)) throw new ArgumentException("invalid_approval_stage");
      }

      var parts = document.Parts.ToDictionary(part => part.Id);
      var notes = document.Notes.ToLookup(note => note.PartId);
      var blocked = new HashSet<string>(StringComparer.Ordinal);
      var rows = new JsonArray();
      foreach (var stage in order)
      {
         bool needsApproval = stage.Capability switch
         {
            ComposerSession.Record => true,
            CompositionTools.Preview or ComposerSession.Passive => false,
            _ => throw new ArgumentException($"unsupported_capability: {stage.Capability}")
         };
         if (string.IsNullOrWhiteSpace(stage.Acceptance) || stage.ExpectedNotes < 0 || stage.MaxAttempts < 1 ||
            stage.OnFailure is not ("pause" or "verify_before_retry"))
            throw new ArgumentException($"invalid_stage_policy: {stage.Id}");
         if (stage.PartIds.Length == 0 || stage.PartIds.Distinct().Count() != stage.PartIds.Length ||
            stage.PartIds.Any(id => string.IsNullOrEmpty(id) || !parts.ContainsKey(id)))
            throw new ArgumentException($"invalid_part_scope: {stage.Id}");
         int noteCount = stage.PartIds.Sum(id => notes[id].Count());
         if (stage.ExpectedNotes != noteCount) throw new ArgumentException($"expected_note_count_mismatch: {stage.Id}");

         string[] blockers = stage.DependsOn.Where(blocked.Contains).ToArray();
         bool missingApproval = needsApproval && !granted.Contains(stage.Id);
         string status = missingApproval ? "awaiting_authorization" : blockers.Length > 0 ? "blocked_by_dependency" : "validated";
         if (status != "validated") blocked.Add(stage.Id);
         var row = JsonSerializer.SerializeToNode(stage, json.BlueprintStage)!.AsObject();
         row["preflightStatus"] = status;
         row["approval"] = needsApproval ? (missingApproval ? "missing" : "granted_for_preflight") : "not_required";
         row["blockedBy"] = JsonSerializer.SerializeToNode(blockers, json.StringArray);
         row["startTick"] = stage.PartIds.Min(id => parts[id].StartTick);
         row["endTickExclusive"] = stage.PartIds.Max(id => parts[id].EndTick);
         row["noteCount"] = noteCount;
         rows.Add((JsonNode)row);
      }
      return new() { ["mode"] = "offline_preflight", ["status"] = blocked.Count == 0 ? "validated" : "awaiting_authorization",
         ["blueprintId"] = BlueprintId, ["blueprintSha256"] = planHash, ["goal"] = Goal,
         ["musicalDocument"] = JsonSerializer.SerializeToNode(MusicalDocument, json.BlueprintDocument), ["stages"] = rows };
   }

   private List<BlueprintStage> DependencyOrder()
   {
      var byId = new Dictionary<string, BlueprintStage>(StringComparer.Ordinal);
      foreach (var stage in Stages)
         if (stage is null || string.IsNullOrWhiteSpace(stage.Id) || !byId.TryAdd(stage.Id, stage))
            throw new ArgumentException("invalid_or_duplicate_stage_id");
      var followers = new Dictionary<string, List<BlueprintStage>>(StringComparer.Ordinal);
      var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
      var ready = new Queue<BlueprintStage>();
      foreach (var stage in Stages)
      {
         var seen = new HashSet<string>(StringComparer.Ordinal);
         foreach (string dependency in stage.DependsOn)
         {
            if (string.IsNullOrEmpty(dependency) || !byId.ContainsKey(dependency) || !seen.Add(dependency))
               throw new ArgumentException($"invalid_dependency: {stage.Id} -> {dependency}");
            if (!followers.TryGetValue(dependency, out var next)) followers.Add(dependency, next = []);
            next.Add(stage);
         }
         remaining[stage.Id] = seen.Count;
         if (seen.Count == 0) ready.Enqueue(stage);
      }
      var order = new List<BlueprintStage>(Stages.Length);
      while (ready.TryDequeue(out var stage))
      {
         order.Add(stage);
         if (followers.TryGetValue(stage.Id, out var next))
            foreach (var dependent in next)
               if (--remaining[dependent.Id] == 0) ready.Enqueue(dependent);
      }
      if (order.Count != Stages.Length) throw new ArgumentException("dependency_cycle");
      return order;
   }
}

/// <summary>Metadati JSON generati per leggere il contratto chiuso v1 e scrivere il rapporto anche su Native AOT.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, GenerationMode = JsonSourceGenerationMode.Metadata,
   RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
   AllowDuplicateProperties = false)]
[JsonSerializable(typeof(ProductionBlueprint))]
[JsonSerializable(typeof(BlueprintApproval))]
[JsonSerializable(typeof(BlueprintStageReceipt[]))]
internal partial class BlueprintJsonContext : JsonSerializerContext;
