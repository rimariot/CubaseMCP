// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-04
// Avvia il server MCP su STDIO e gestisce la chiusura della sessione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Protocol;
using CubaseMCP.Studio;
using CubaseMCP.Transport;
using System.Text;
using System.Text.Json;

namespace CubaseMCP;

/// <summary>Collega i flussi standard del processo alla sessione MCP.</summary>
internal static class Program
{
   /// <summary>Serve richieste MCP o esegue un comando locale sul bridge, sul documento o sulla teoria musicale.</summary>
   /// <param name="args">Nessun argomento per MCP, altrimenti il comando locale con i suoi argomenti.</param>
   /// <returns>Zero per successo, uno per errore, due per una sonda senza connessione verificata.</returns>
   internal static int Main(string[] args)
   {
      try
      {
         if (args is ["--preview-production", var previewScorePath, var blueprintPath, .. var previewOptions] &&
            previewOptions is [] or ["--co-compose", _] or ["--autonomous", "neon-dreams"] or ["--revise", "neon-dreams-theme-b"])
         {
            try
            {
               using var score = File.OpenRead(previewScorePath);
               using var plan = File.OpenRead(blueprintPath);
               var blueprint = JsonSerializer.Deserialize(plan, BlueprintJsonContext.Default.ProductionBlueprint) ?? throw new JsonException("Missing blueprint.");
               var document = MusicalDocument.Read(score);
               MusicalDocument? original = null;
               if (previewOptions is ["--co-compose", var originalPath])
               {
                  using var intro = File.OpenRead(originalPath);
                  original = MusicalDocument.Read(intro);
               }
               var report = previewOptions switch
               {
                  ["--autonomous", "neon-dreams"] => ProductionPreview.CompleteNeonDreams(document, blueprint),
                  ["--revise", "neon-dreams-theme-b"] => ProductionPreview.ReviseNeonDreams(document, blueprint),
                  _ => ProductionPreview.Create(document, blueprint, original)
               };
               Console.Error.WriteLine(report.ToJsonString());
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--preflight-blueprint", ..]) return RunBlueprintCommand(args, CancellationToken.None);
         if (args is ["--run-blueprint-offline", ..]) return RunCancellableBlueprint(args);
         if (args is ["--compare-harmonizations", var reportPath])
         {
            try
            {
               var json = MusicJsonContext.Default;
               using var source = File.OpenRead(reportPath);
               var proposals = JsonSerializer.Deserialize(source, json.HarmonizationResult) ?? throw new JsonException("Missing harmonizations.");
               Console.Error.WriteLine(JsonSerializer.Serialize(HarmonyRubric.Compare(proposals), json.HarmonyRubricReport));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--revise-harmony", var proposalsPath, var editPath])
         {
            try
            {
               var json = MusicJsonContext.Default;
               using var source = File.OpenRead(proposalsPath);
               using var request = File.OpenRead(editPath);
               var proposals = JsonSerializer.Deserialize(source, json.HarmonizationResult) ?? throw new JsonException("Missing harmonizations.");
               var edit = JsonSerializer.Deserialize(request, json.HarmonyEdit) ?? throw new JsonException("Missing harmony edit.");
               Console.Error.WriteLine(JsonSerializer.Serialize(BriefHarmonizer.Revise(proposals, edit), json.HarmonizationResult));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--harmonize-brief", var melodyPath, var harmonyPath])
         {
            try
            {
               var json = MusicJsonContext.Default;
               using var melodyFile = File.OpenRead(melodyPath);
               using var harmonyFile = File.OpenRead(harmonyPath);
               var melody = JsonSerializer.Deserialize(melodyFile, json.CompositionBrief) ?? throw new JsonException("Missing melody brief.");
               var harmony = JsonSerializer.Deserialize(harmonyFile, json.HarmonizationBrief) ?? throw new JsonException("Missing harmony brief.");
               Console.Error.WriteLine(JsonSerializer.Serialize(BriefHarmonizer.Compose(melody, harmony), json.HarmonizationResult));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--chord", ..] && args.Length is 6 or 7) return DescribeChord(args);
         if (args is ["--revise-density", var arrangementPath, var densityPath])
         {
            try
            {
               var json = MusicJsonContext.Default;
               using var source = File.OpenRead(arrangementPath);
               using var request = File.OpenRead(densityPath);
               var arrangement = JsonSerializer.Deserialize(source, json.ThemeArrangement) ?? throw new JsonException("Missing arrangement.");
               var edit = JsonSerializer.Deserialize(request, json.DensityEdit) ?? throw new JsonException("Missing density edit.");
               Console.Error.WriteLine(JsonSerializer.Serialize(arrangement.ReviseDensity(edit), json.ThemeArrangement));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--arrange-theme", var motifFile, var ruleFile, .. var arrangementOptions])
         {
            bool transition = arrangementOptions is [.., "--transition"];
            if (transition) arrangementOptions = arrangementOptions[..^1];
            if (arrangementOptions.Length <= 1) return ArrangeTheme(motifFile, ruleFile, arrangementOptions.FirstOrDefault(), transition);
         }
         if (args is ["--compose-brief", var briefPath])
         {
            try
            {
               using var file = File.OpenRead(briefPath);
               var brief = JsonSerializer.Deserialize(file, MusicJsonContext.Default.CompositionBrief)
                  ?? throw new JsonException("Missing composition brief.");
               var result = BriefComposer.Compose(brief);
               Console.Error.WriteLine(JsonSerializer.Serialize(result, MusicJsonContext.Default.BriefComposition));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--assemble-phrase", var proposalPath, var responsePath])
         {
            try
            {
               using var proposal = File.OpenRead(proposalPath);
               using var response = File.OpenRead(responsePath);
               var phrase = PhraseAssembly.Create(MusicalDocument.Read(proposal), MusicalDocument.Read(response));
               Console.Error.WriteLine(JsonSerializer.Serialize(phrase, MusicJsonContext.Default.AssembledPhrase));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--vary-rhythm", var motifPath, var variationPath])
         {
            try
            {
               using var source = File.OpenRead(motifPath);
               using var options = File.OpenRead(variationPath);
               var query = JsonSerializer.Deserialize(options, MusicJsonContext.Default.RhythmVariationQuery)
                  ?? throw new JsonException("Missing rhythm variation query.");
               var result = RhythmVariation.Apply(MusicalDocument.Read(source), query);
               Console.Error.WriteLine(JsonSerializer.Serialize(result, MusicJsonContext.Default.RhythmVariationResult));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--voice-leading", var documentPath, var queryPath])
         {
            try
            {
               using var source = File.OpenRead(documentPath);
               using var options = File.OpenRead(queryPath);
               var query = JsonSerializer.Deserialize(options, MusicJsonContext.Default.VoiceLeadingQuery)
                  ?? throw new JsonException("Missing voice-leading query.");
               var result = VoiceLeading.Compare(MusicalDocument.Read(source), query);
               Console.Error.WriteLine(JsonSerializer.Serialize(result, MusicJsonContext.Default.VoiceLeadingReport));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--analyze-harmony", var filePath, var from, var to])
         {
            try
            {
               if (!int.TryParse(from, out int start) || !int.TryParse(to, out int end))
                  throw new ArgumentException("Expected integer startTick and endTick.");
               using var file = File.OpenRead(filePath);
               var report = HarmonicAnalysis.Analyze(MusicalDocument.Read(file), start, end);
               Console.Error.WriteLine(JsonSerializer.Serialize(report, MusicJsonContext.Default.HarmonyReport));
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--validate-document", var path])
         {
            try
            {
               using var file = File.OpenRead(path);
               var document = MusicalDocument.Read(file);
               Console.Error.WriteLine($"{document.DocumentId} revision {document.Revision}: {document.Parts.Length} parts, {document.Notes.Length} notes.");
               return 0;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         var midi = new WinMmDeviceCatalog();
         var bridge = new BridgeProbe(new WinMmBridgeTransport(midi));
         if (args is ["--check-production-routing", var scorePath, var routingPlanPath, var expectedContext])
         {
            try
            {
               using var score = File.OpenRead(scorePath);
               using var plan = File.OpenRead(routingPlanPath);
               var blueprint = JsonSerializer.Deserialize(plan, BlueprintJsonContext.Default.ProductionBlueprint) ?? throw new JsonException("Missing blueprint.");
               var registry = new ToolRegistry(midi, bridge);
               var report = ProductionRouting.Inspect(MusicalDocument.Read(score), blueprint, expectedContext, (name, input) =>
                  Task.FromResult(registry.Call(name, ServerIdentity.Modern, CancellationToken.None, input)["structuredContent"]!.AsObject())).GetAwaiter().GetResult();
               Console.Error.WriteLine(report.ToJsonString());
               return (string?)report["status"] == "prepared" ? 0 : 2;
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
               Console.Error.WriteLine(ex.Message);
               return 1;
            }
         }
         if (args is ["--install-bridge"])
         {
            string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (string.IsNullOrEmpty(documents)) throw new IOException("Documents folder unavailable.");
            Console.WriteLine(BridgeInstaller.Install(Path.Combine(documents, "Steinberg", "Cubase", "MIDI Remote", "Driver Scripts")));
            return 0;
         }
         if (args is ["--probe"])
         {
            var status = bridge.Read(CancellationToken.None);
            Console.WriteLine(status.ToJsonString());
            return (bool)status["connectionVerified"]! ? 0 : 2;
         }
         if (args.Length != 0)
         {
            Console.Error.WriteLine("Usage: CubaseMCP --check-production-routing <document.json> <blueprint.json> <observed-context>");
            Console.Error.WriteLine("Usage: CubaseMCP --preview-production <document.json> <blueprint.json> [--co-compose <original.json> | --autonomous neon-dreams | --revise neon-dreams-theme-b]");
            Console.Error.WriteLine("Usage: CubaseMCP --preflight-blueprint <arrangement.json> <blueprint.json> [approval.json]");
            Console.Error.WriteLine(BlueprintRunUsage);
            Console.Error.WriteLine("Usage: CubaseMCP --harmonize-brief <melody-brief.json> <harmony-brief.json>");
            Console.Error.WriteLine("Usage: CubaseMCP --revise-harmony <harmonizations.json> <edit.json>");
            Console.Error.WriteLine("Usage: CubaseMCP --compare-harmonizations <harmonizations.json>");
            Console.Error.WriteLine("Usage: CubaseMCP [--probe | --install-bridge | --validate-document <file.json> | --vary-rhythm <file.json> <query.json> | --assemble-phrase <motif.json> <variant.json> | --compose-brief <brief.json> | --arrange-theme <motif.json> <variation.json> [velocity-edit.json] [--transition] | --revise-density <arrangement.json> <density-edit.json> | --analyze-harmony <file.json> <startTick> <endTick> | --voice-leading <file.json> <query.json> | --chord <tonic> <mode> <degree> <3|4> <inversion> [target-tonic]]");
            return 1;
         }
         using var input = Console.OpenStandardInput();
         using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false))
         {
            NewLine = "\n",
            AutoFlush = true
         };
         var session = new McpSession(new ToolRegistry(midi, bridge), output);
         Console.Error.WriteLine($"CubaseMCP {ServerIdentity.Version} listening on stdio.");
         StdioReader.Read(input, session.Receive);
         session.Drain();
         return 0;
      }
      catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
      {
         Console.Error.WriteLine(ex.Message);
         return 1;
      }
   }

   private const string BlueprintRunUsage = "Usage: CubaseMCP --run-blueprint-offline <arrangement.json> <blueprint.json> <start|resume> <runId:N> <maxStages> [approval.json]";

   /// <summary>Inoltra Ctrl+C alla simulazione locale e rilascia il gestore al termine del comando.</summary>
   private static int RunCancellableBlueprint(string[] args)
   {
      using var stop = new CancellationTokenSource();
      void Cancel(object? sender, ConsoleCancelEventArgs e)
      {
         e.Cancel = true;
         stop.Cancel();
      }
      Console.CancelKeyPress += Cancel;
      try { return RunBlueprintCommand(args, stop.Token); }
      catch (OperationCanceledException) when (stop.IsCancellationRequested)
      {
         Console.Error.WriteLine("workflow_cancelled");
         return 2;
      }
      finally { Console.CancelKeyPress -= Cancel; }
   }

   /// <summary>Valida o simula il Blueprint prima di aprire il MIDI, usando le stesse sorgenti del preflight.</summary>
   private static int RunBlueprintCommand(string[] args, CancellationToken token)
   {
      bool workflow = args[0] == "--run-blueprint-offline";
      if (!workflow && args.Length is not (3 or 4))
      {
         Console.Error.WriteLine("Expected --preflight-blueprint <arrangement.json> <blueprint.json> [approval.json].");
         return 1;
      }
      Guid runId = default;
      int maxStages = 0;
      if (workflow && (args.Length is not (6 or 7) || args[3] is not ("start" or "resume") ||
         !Guid.TryParseExact(args[4], "N", out runId) || !int.TryParse(args[5], out maxStages) || maxStages < 1))
      {
         Console.Error.WriteLine(BlueprintRunUsage);
         return 1;
      }
      try
      {
         using var score = File.OpenRead(args[1]);
         using var plan = File.OpenRead(args[2]);
         var arrangement = JsonSerializer.Deserialize(score, MusicJsonContext.Default.ThemeArrangement) ?? throw new JsonException("Missing arrangement.");
         var json = BlueprintJsonContext.Default;
         var blueprint = JsonSerializer.Deserialize(plan, json.ProductionBlueprint) ?? throw new JsonException("Missing blueprint.");
         BlueprintApproval? approval = null;
         if (args.Length == (workflow ? 7 : 4))
         {
            using var file = File.OpenRead(args[^1]);
            approval = JsonSerializer.Deserialize(file, json.BlueprintApproval) ?? throw new JsonException("Missing approval.");
         }
         var report = workflow
            ? new BlueprintWorkflow(new StudioStore(StudioStore.DefaultRoot), BlueprintWorkflow.Simulate)
               .Run(blueprint, arrangement.Document, approval, runId, args[3] == "resume", maxStages, token)
            : blueprint.Preflight(arrangement.Document, approval);
         Console.Error.WriteLine(report.ToJsonString());
         return (string?)report["status"] is "validated" or "completed" ? 0 : 2;
      }
      catch (Exception ex) when (ex is JsonException or ArgumentException or StudioFault)
      {
         Console.Error.WriteLine(ex.Message);
         return 1;
      }
   }

   /// <summary>Genera l'arrangiamento offline con l'eventuale revisione delle velocity e la transizione alla ripresa.</summary>
   private static int ArrangeTheme(string motifPath, string rulePath, string? editPath, bool transition)
   {
      try
      {
         var json = MusicJsonContext.Default;
         using var motif = File.OpenRead(motifPath);
         using var rule = File.OpenRead(rulePath);
         var variation = JsonSerializer.Deserialize(rule, json.RhythmVariationQuery) ?? throw new JsonException("Missing variation.");
         var result = ThemeArrangement.Create(MusicalDocument.Read(motif), variation);
         if (editPath is not null)
         {
            using var file = File.OpenRead(editPath);
            var edit = JsonSerializer.Deserialize(file, json.VelocityEdit) ?? throw new JsonException("Missing velocity edit.");
            result = result.ReviseVelocity(edit);
         }
         if (transition) result = result.ApplyReturnTransition();
         Console.Error.WriteLine(JsonSerializer.Serialize(result, json.ThemeArrangement));
         return 0;
      }
      catch (Exception ex) when (ex is JsonException or ArgumentException)
      {
         Console.Error.WriteLine(ex.Message);
         return 1;
      }
   }

   /// <summary>Costruisce un accordo sul grado richiesto ed eventualmente trasporta scala e disposizione alla tonica data.</summary>
   private static int DescribeChord(string[] args)
   {
      try
      {
         var pattern = ScalePattern.Find(args[2]) ?? throw new ArgumentException("Unknown scale: " + args[2]);
         if (!int.TryParse(args[3], out int degree) || !int.TryParse(args[4], out int size) || !int.TryParse(args[5], out int inversion))
            throw new ArgumentException("Expected integer degree, size and inversion.");
         var scale = new MusicalScale(SpelledPitch.Parse(args[1]), pattern);
         var chord = TertianChord.FromDegree(scale, degree, size, inversion);
         if (args.Length == 7)
         {
            var interval = MusicalInterval.Between(scale.Tonic, SpelledPitch.Parse(args[6]));
            scale = scale.Transpose(interval);
            chord = chord.Transpose(interval);
            Console.Error.WriteLine($"Transposition: {interval.LetterSteps} letter steps, {interval.Semitones} semitones");
         }
         Console.Error.WriteLine($"Scale: {string.Join(" ", scale.Tones)}");
         Console.Error.WriteLine($"Degree {scale.DegreeOf(chord.Root).Number}, root {chord.Root}, {chord.Quality}, bass {chord.Bass}, inversion {chord.Inversion}");
         Console.Error.WriteLine(string.Join(" ", chord.Tones.Select(tone => $"{tone}({tone.Midi})")));
         return 0;
      }
      catch (ArgumentException ex)
      {
         Console.Error.WriteLine(ex.Message);
         return 1;
      }
   }
}
