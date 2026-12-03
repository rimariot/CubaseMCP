// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Espone il preflight e la simulazione riprendibile del Production Blueprint tramite MCP.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using CubaseMCP.Music;
using CubaseMCP.Studio;

namespace CubaseMCP.Protocol;

/// <summary>Adatta il contratto MCP al preflight e al giornale offline della simulazione.</summary>
internal static class BlueprintTools
{
   internal const string Validate = "production_validate";
   internal const string Run = "production_run_offline";

   /// <summary>Descrive piano, partitura e approvazione in linea e le coordinate di ripresa del run.</summary>
   internal static JsonObject Definition(string name)
   {
      var document = MusicTools.DocumentSchema(out var definitions);
      var properties = JsonNode.Parse("""
         {"blueprint":{"type":"object","additionalProperties":false,
            "required":["schemaVersion","blueprintId","goal","musicalDocument","stages"],"properties":{
               "schemaVersion":{"const":1},"blueprintId":{"$ref":"#/$defs/text"},"goal":{"$ref":"#/$defs/text"},
               "musicalDocument":{"type":"object","additionalProperties":false,"required":["documentId","revision","sha256"],
                  "properties":{"documentId":{"$ref":"#/$defs/text"},"revision":{"type":"integer","minimum":1},"sha256":{"$ref":"#/$defs/sha256"}}},
               "stages":{"type":"array","minItems":1,"items":{"type":"object","additionalProperties":false,
                  "required":["id","dependsOn","capability","partIds","expectedNotes","acceptance","maxAttempts","onFailure"],
                  "properties":{"id":{"$ref":"#/$defs/text"},"dependsOn":{"$ref":"#/$defs/ids"},
                     "capability":{"enum":["music_preview_midi","midi_record_composition","midi_capture_playback"]},
                     "partIds":{"$ref":"#/$defs/ids","minItems":1},"expectedNotes":{"type":"integer","minimum":0},
                     "acceptance":{"$ref":"#/$defs/text"},"maxAttempts":{"type":"integer","minimum":1},
                     "onFailure":{"enum":["pause","verify_before_retry"]}}}}}},
          "approval":{"type":["object","null"],"additionalProperties":false,"required":["blueprintSha256","stageIds"],
             "properties":{"blueprintSha256":{"$ref":"#/$defs/sha256"},"stageIds":{"$ref":"#/$defs/ids"}}}}
         """)!.AsObject();
      properties["document"] = document;
      definitions["sha256"] = JsonNode.Parse("""{"type":"string","pattern":"^[a-fA-F0-9]{64}$"}""");
      definitions["ids"] = JsonNode.Parse("""{"type":"array","uniqueItems":true,"items":{"$ref":"#/$defs/text"}}""");
      var required = new JsonArray("blueprint", "document");
      if (name == Run)
      {
         properties["action"] = JsonNode.Parse("""{"enum":["start","resume"]}""");
         properties["runId"] = JsonNode.Parse("""{"type":"string","pattern":"^[a-fA-F0-9]{32}$"}""");
         properties["maxStages"] = JsonNode.Parse("""{"type":"integer","minimum":1,"maximum":2147483647}""");
         foreach (string key in new[] { "action", "runId", "maxStages" }) required.Add((JsonNode?)key);
      }
      return new()
      {
         ["name"] = name,
         ["description"] = name == Validate
            ? "Preflight an inline production blueprint against a v1 musical document. Return the plan hash, stage order and missing simulation approvals."
            : "Simulate production stages offline and persist receipts locally. Start with a new runId or resume with the same ID, blueprint and document. maxStages limits new stages per call. Approval applies only to simulation. No DAW or MIDI access.",
         ["inputSchema"] = new JsonObject { ["type"] = "object", ["additionalProperties"] = false,
            ["properties"] = properties, ["required"] = required, ["$defs"] = definitions },
         ["annotations"] = new JsonObject { ["readOnlyHint"] = name == Validate, ["destructiveHint"] = false, ["openWorldHint"] = false }
      };
   }

   /// <summary>Propaga il token MCP e restituisce lo stato del workflow oppure la causa di rifiuto.</summary>
   internal static JsonObject Call(string name, JsonObject arguments, CancellationToken token)
   {
      token.ThrowIfCancellationRequested();
      try
      {
         if (name == Validate)
         {
            var input = arguments.Deserialize(BlueprintToolJsonContext.Default.BlueprintPreflightArguments)!;
            return ToolRegistry.Wrap(input.Blueprint.Preflight(input.Document, input.Approval), false);
         }
         var run = arguments.Deserialize(BlueprintToolJsonContext.Default.BlueprintRunArguments)!;
         if (run.Action is not ("start" or "resume") || run.RunId.Length != 32 || !Guid.TryParseExact(run.RunId, "N", out var id))
            throw new ArgumentException("Expected start or resume and a runId of 32 hexadecimal digits.");
         var workflow = new BlueprintWorkflow(new StudioStore(StudioStore.DefaultRoot), BlueprintWorkflow.Simulate);
         return ToolRegistry.Wrap(workflow.Run(run.Blueprint, run.Document, run.Approval, id, run.Action == "resume", run.MaxStages, token), false);
      }
      catch (StudioFault ex)
      {
         return ToolRegistry.Wrap(new() { ["status"] = "failed", ["reason"] = ex.Message }, true);
      }
      catch (Exception ex) when (ex is JsonException or ArgumentException)
      {
         return ToolRegistry.Wrap(new() { ["status"] = "failed", ["reason"] = "invalid_arguments", ["message"] = ex.Message }, true);
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         return ToolRegistry.Wrap(new() { ["status"] = "failed", ["reason"] = "checkpoint_io_error" }, true);
      }
   }
}

/// <summary>Ingressi in linea del preflight senza accesso all'archivio.</summary>
internal sealed record BlueprintPreflightArguments(ProductionBlueprint Blueprint, MusicalDocument Document, BlueprintApproval? Approval = null);

/// <summary>Identifica una simulazione e il limite delle nuove fasi consentite per chiamata.</summary>
internal sealed record BlueprintRunArguments(ProductionBlueprint Blueprint, MusicalDocument Document, string Action, string RunId,
   int MaxStages, BlueprintApproval? Approval = null);

/// <summary>Genera i metadati dei contratti MCP chiusi per la pubblicazione nativa.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, GenerationMode = JsonSourceGenerationMode.Metadata,
   RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
   AllowDuplicateProperties = false)]
[JsonSerializable(typeof(BlueprintPreflightArguments))]
[JsonSerializable(typeof(BlueprintRunArguments))]
internal partial class BlueprintToolJsonContext : JsonSerializerContext;
