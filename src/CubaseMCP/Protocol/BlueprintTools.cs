// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-04
// Espone preflight, simulazione, anteprima e revisione selettiva del Production Blueprint tramite MCP.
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
   internal const string Preview = "production_preview";
   internal const string ReviseThemeB = "production_revise_theme_b";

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
      var schema = new JsonObject { ["type"] = "object", ["additionalProperties"] = false,
         ["properties"] = properties, ["required"] = required, ["$defs"] = definitions };
      if (name is Preview or ReviseThemeB) properties.Remove("approval");
      if (name == Preview)
      {
         properties["mode"] = JsonNode.Parse("""{"enum":["assistant","co_composer","autonomous_composer"]}""");
         properties["original"] = JsonNode.Parse("""{"$ref":"#/properties/document"}""");
         required.Add((JsonNode?)"mode");
         schema["if"] = JsonNode.Parse("""{"properties":{"mode":{"const":"co_composer"}}}""");
         schema["then"] = JsonNode.Parse("""{"required":["original"]}""");
         schema["else"] = JsonNode.Parse("""{"not":{"required":["original"]}}""");
      }
      return new()
      {
         ["name"] = name,
         ["description"] = name switch
         {
            Validate => "Preflight an inline production blueprint against a v1 musical document. Return the plan hash, stage order and missing simulation approvals.",
            Run => "Simulate production stages offline and persist receipts locally. Start with a new runId or resume with the same ID, blueprint and document. maxStages limits new stages per call. Approval applies only to simulation. No DAW or MIDI access.",
            Preview => "Preview a musical document and its blueprint offline. assistant previews the supplied score. co_composer checks that the proposed extension preserves the supplied original. autonomous_composer extends Neon Dreams r2 from 32 to 112 bars and returns the r3 score, blueprint and previews.",
            ReviseThemeB => "Revise the Theme B lead in bars 25–40 of the 112-bar Neon Dreams r3 score offline. Pass the r3 document and its matching blueprint. Returns the r4 document, blueprint, preview and note-by-note comparison with r3.",
            _ => throw new ArgumentOutOfRangeException(nameof(name))
         },
         ["inputSchema"] = schema,
         ["annotations"] = new JsonObject { ["readOnlyHint"] = name != Run, ["destructiveHint"] = false, ["openWorldHint"] = false }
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
         if (name == ReviseThemeB)
         {
            var input = arguments.Deserialize(BlueprintToolJsonContext.Default.ProductionRevisionArguments)!;
            var report = ProductionPreview.ReviseNeonDreams(input.Document, input.Blueprint, token);
            token.ThrowIfCancellationRequested();
            return ToolRegistry.Wrap(report, false);
         }
         if (name == Preview)
         {
            var input = arguments.Deserialize(BlueprintToolJsonContext.Default.ProductionPreviewArguments)!;
            var report = input.Mode switch
            {
               "assistant" when !arguments.ContainsKey("original") => ProductionPreview.Create(input.Document, input.Blueprint, null, token),
               "co_composer" when input.Original is not null => ProductionPreview.Create(input.Document, input.Blueprint, input.Original, token),
               "autonomous_composer" when !arguments.ContainsKey("original") => ProductionPreview.CompleteNeonDreams(input.Document, input.Blueprint, token),
               _ => throw new ArgumentException("Expected assistant, co_composer or autonomous_composer. Supply original only for co_composer, where it is required.")
            };
            token.ThrowIfCancellationRequested();
            return ToolRegistry.Wrap(report, false);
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

/// <summary>Seleziona la modalità di anteprima e identifica la partitura protetta nella proposta Co-Composer.</summary>
internal sealed record ProductionPreviewArguments(ProductionBlueprint Blueprint, MusicalDocument Document, string Mode, MusicalDocument? Original = null);

/// <summary>Partitura r3 e piano associato per la revisione del tema B in memoria.</summary>
internal sealed record ProductionRevisionArguments(ProductionBlueprint Blueprint, MusicalDocument Document);

/// <summary>Identifica una simulazione e il limite delle nuove fasi consentite per chiamata.</summary>
internal sealed record BlueprintRunArguments(ProductionBlueprint Blueprint, MusicalDocument Document, string Action, string RunId,
   int MaxStages, BlueprintApproval? Approval = null);

/// <summary>Genera i metadati dei contratti MCP chiusi per la pubblicazione nativa.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, GenerationMode = JsonSourceGenerationMode.Metadata,
   RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
   AllowDuplicateProperties = false)]
[JsonSerializable(typeof(BlueprintPreflightArguments))]
[JsonSerializable(typeof(BlueprintRunArguments))]
[JsonSerializable(typeof(ProductionPreviewArguments))]
[JsonSerializable(typeof(ProductionRevisionArguments))]
internal partial class BlueprintToolJsonContext : JsonSerializerContext;
