// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Espone il confronto offline di finestre stereo ricevute dal client MCP.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using CubaseMCP.Studio;

namespace CubaseMCP.Protocol;

/// <summary>Pubblica il rapporto B meno A sui campioni inviati dal client.</summary>
internal static class AudioReportTool
{
   internal const string Name = "audio_compare_samples";
   private const int MaxFrames = 192_000;

   /// <summary>Descrive le due finestre e la ripetizione facoltativa di un blocco periodico.</summary>
   internal static JsonObject Definition()
   {
      var schema = JsonNode.Parse("""
         {"type":"object","additionalProperties":false,"required":["before","after"],
          "properties":{"before":{"$ref":"#/$defs/window"},"after":{"$ref":"#/$defs/window"}},
          "$defs":{"channel":{"type":"array","minItems":1,"items":{"type":"number"}},
             "window":{"type":"object","additionalProperties":false,
                "required":["source","sampleRateHz","startFrame","left","right"],
                "properties":{"source":{"type":"string","minLength":1},"sampleRateHz":{"type":"integer","minimum":1,"maximum":2147483647},
                   "startFrame":{"type":"integer","minimum":0},"left":{"$ref":"#/$defs/channel"},"right":{"$ref":"#/$defs/channel"},
                   "repeat":{"type":"integer","minimum":1,"default":1}}}}}
         """)!.AsObject();
      var window = schema["$defs"]!["window"]!;
      window["description"] = $"Aligned left and right float samples, full scale 1. Repeat the whole block for periodic input. At most {MaxFrames} expanded frames.";
      window["properties"]!["repeat"]!["maximum"] = MaxFrames;
      schema["$defs"]!["channel"]!["maxItems"] = MaxFrames;
      return new()
      {
         ["name"] = Name,
         ["description"] = "Compare two inline stereo sample windows offline (after minus before). Report sample peak, RMS, crest, correlation, units and reasons for unavailable metrics. Source labels are supplied by the caller.",
         ["inputSchema"] = schema,
         ["annotations"] = new JsonObject { ["readOnlyHint"] = true, ["destructiveHint"] = false, ["openWorldHint"] = false }
      };
   }

   /// <summary>Applica la misura stereo esistente e conserva le cause di incompatibilità nel risultato MCP.</summary>
   internal static JsonObject Call(JsonObject arguments, CancellationToken cancellation)
   {
      cancellation.ThrowIfCancellationRequested();
      try
      {
         var args = arguments.Deserialize(AudioReportJsonContext.Default.AudioReportArguments)!;
         var before = Measure(args.Before, cancellation);
         var after = Measure(args.After, cancellation);
         var report = before.CompareTo(after);
         report["inputKind"] = "inline_stereo_samples";
         report["deltaDirection"] = "after_minus_before";
         return ToolRegistry.Wrap(report, (string?)report["status"] != "verified");
      }
      catch (Exception ex) when (ex is ArgumentException or JsonException or OverflowException)
      {
         return ToolRegistry.Wrap(new() { ["status"] = "failed", ["reason"] = "invalid_arguments", ["message"] = ex.Message }, true);
      }
   }

   private static StereoSampleMeasurement Measure(AudioSampleWindow window, CancellationToken cancellation)
   {
      cancellation.ThrowIfCancellationRequested();
      int count = window.Left.Length;
      if (count == 0 || count != window.Right.Length)
         throw new ArgumentException("Expected equally sized, nonempty left and right channels.");
      if (window.Repeat < 1 || (long)count * window.Repeat > MaxFrames)
         throw new ArgumentException($"Expected a positive repeat count and at most {MaxFrames} expanded frames.");

      float[] Expand(float[] block)
      {
         if (window.Repeat == 1) return block;
         var samples = new float[count * window.Repeat];
         for (int offset = 0; offset < samples.Length; offset += count)
            block.CopyTo(samples, offset);
         return samples;
      }
      return new StereoSampleMeasurement(window.Source, window.SampleRateHz, window.StartFrame, Expand(window.Left), Expand(window.Right));
   }
}

/// <summary>Contiene un blocco di campioni allineati e la sua posizione nella sorgente dichiarata.</summary>
internal sealed record AudioSampleWindow(string Source, int SampleRateHz, long StartFrame, float[] Left, float[] Right, int Repeat = 1);

/// <summary>Identifica le finestre A e B del confronto.</summary>
internal sealed record AudioReportArguments(AudioSampleWindow Before, AudioSampleWindow After);

/// <summary>Genera i metadati AOT per il contratto chiuso degli argomenti.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, GenerationMode = JsonSourceGenerationMode.Metadata,
   RespectRequiredConstructorParameters = true, RespectNullableAnnotations = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
   AllowDuplicateProperties = false)]
[JsonSerializable(typeof(AudioReportArguments))]
internal partial class AudioReportJsonContext : JsonSerializerContext;
