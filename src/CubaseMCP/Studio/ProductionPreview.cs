// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-03
// Last-Modified: 2026-12-03
// Prepara le anteprime offline e il Blueprint della forma completa, con verifica delle battute protette.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;
using CubaseMCP.Midi;
using CubaseMCP.Music;
using CubaseMCP.Protocol;

namespace CubaseMCP.Studio;

/// <summary>Prepara le anteprime simboliche accessibili nel piano a partire dalla partitura identificata.</summary>
internal static class ProductionPreview
{
   /// <summary>Calcola eventi e durata di ogni finestra di anteprima convalidata senza aprire MIDI o DAW.</summary>
   internal static JsonObject Create(MusicalDocument document, ProductionBlueprint blueprint, MusicalDocument? original = null, CancellationToken token = default) =>
      Preview(document, blueprint, original, original is null ? "assistant_offline" : "co_composer_offline", token);

   /// <summary>Convalida la r2, compone la forma completa e consegna partitura, piano e anteprima della r3.</summary>
   internal static JsonObject CompleteNeonDreams(MusicalDocument original, ProductionBlueprint originalPlan, CancellationToken token = default)
   {
      token.ThrowIfCancellationRequested();
      originalPlan.Preflight(original);
      var (document, sections) = NeonDreamsComposer.Compose(original, token);
      string[] parts = [.. document.Parts.Select(p => p.Id)];
      int notes = document.Notes.Length;
      var plan = new ProductionBlueprint(1, "neon-dreams-112-autonomous", "Preparare le 112 battute di Neon Dreams conservando la r2.",
         BlueprintDocument.From(document),
         [
            new("preview", [], CompositionTools.Preview, parts, notes, "Verificare forma, quattro voci e prefisso r2.", 1, "pause"),
            new("record", ["preview"], ComposerSession.Record, parts, notes, "Richiedere conferma della presa sulle destinazioni verificate in Artist.", 1, "verify_before_retry"),
            new("verify", ["record"], ComposerSession.Passive, parts, notes, "Confrontare la presa con il ritorno MIDI indipendente.", 1, "pause")
         ]);
      var report = Preview(document, plan, original, "autonomous_composer_offline", token);
      report["protectedPrefix"]!["sha256"] = originalPlan.MusicalDocument.Sha256;
      var json = MusicJsonContext.Default;
      report["sections"] = JsonSerializer.SerializeToNode(sections, json.ImmutableArrayArrangementSection);
      report["document"] = JsonSerializer.SerializeToNode(document, json.MusicalDocument);
      report["blueprint"] = JsonSerializer.SerializeToNode(plan, BlueprintJsonContext.Default.ProductionBlueprint);
      return report;
   }

   /// <summary>Verifica la r3 rispetto al piano, prepara la r4 e restituisce le differenze per ID dell'evento.</summary>
   internal static JsonObject ReviseNeonDreams(MusicalDocument original, ProductionBlueprint originalPlan, CancellationToken token = default)
   {
      token.ThrowIfCancellationRequested();
      originalPlan.Preflight(original);
      var document = NeonDreamsComposer.ReviseThemeB(original, token);
      var plan = originalPlan with
      {
         BlueprintId = originalPlan.BlueprintId + "-theme-b-r4", Goal = "Rivedere il lead del tema B di Neon Dreams.",
         MusicalDocument = BlueprintDocument.From(document),
         Stages = [.. originalPlan.Stages.Select(stage => stage.Capability == CompositionTools.Preview
            ? stage with { Acceptance = "Verificare il lead nelle battute 25–40 e la conservazione del basso, delle altre voci e delle battute protette." }
            : stage)]
      };
      var report = Preview(document, plan, null, "selective_revision_offline", token);
      report["original"] = JsonSerializer.SerializeToNode(originalPlan.MusicalDocument, BlueprintJsonContext.Default.BlueprintDocument);
      report["comparison"] = DocumentReview.Compare(original, document, token);
      report["document"] = JsonSerializer.SerializeToNode(document, MusicJsonContext.Default.MusicalDocument);
      report["blueprint"] = JsonSerializer.SerializeToNode(plan, BlueprintJsonContext.Default.ProductionBlueprint);
      return report;
   }

   private static JsonObject Preview(MusicalDocument document, ProductionBlueprint blueprint, MusicalDocument? original, string mode, CancellationToken token)
   {
      var midi = DocumentReview.Preview(document, token);
      var protectedIntro = original is null ? null : VerifyIntro(original, document, midi, token);
      var preflight = blueprint.Preflight(document);
      var json = MusicJsonContext.Default;
      var previews = new JsonArray();
      foreach (var stage in preflight["stages"]!.AsArray())
      {
         token.ThrowIfCancellationRequested();
         if ((string?)stage!["capability"] != CompositionTools.Preview || (string?)stage["preflightStatus"] != "validated") continue;
         var parts = stage["partIds"]!.AsArray().Select(id => (string)id!).ToHashSet(StringComparer.Ordinal);
         int start = (int)stage["startTick"]!, end = (int)stage["endTickExclusive"]!;
         var events = midi.Events.Where(note => parts.Contains(note.PartId)).ToArray();
         previews.Add((JsonNode)new JsonObject
         {
            ["stageId"] = (string)stage["id"]!, ["startTick"] = start, ["endTickExclusive"] = end,
            ["plannedDurationMs"] = document.DurationMilliseconds(start, end),
            ["events"] = JsonSerializer.SerializeToNode(events, json.MidiPreviewNoteArray)
         });
      }

      var report = new JsonObject
      {
         ["mode"] = mode,
         ["source"] = document.Source, ["ticksPerQuarter"] = midi.TicksPerQuarter,
         ["tempoMap"] = JsonSerializer.SerializeToNode(document.TempoMap, json.ImmutableArrayTempoChange),
         ["meterMap"] = JsonSerializer.SerializeToNode(document.MeterMap, json.ImmutableArrayMeterChange),
         ["keyMap"] = JsonSerializer.SerializeToNode(document.KeyMap, json.ImmutableArrayKeyChange),
         ["preflight"] = preflight, ["previews"] = previews,
         ["hostEvidence"] = new JsonObject { ["trackRouting"] = "not_observed", ["midiPlayback"] = "not_observed", ["audio"] = "not_measured" }
      };
      if (protectedIntro is not null)
         report[mode == "co_composer_offline" ? "protectedIntro" : "protectedPrefix"] = protectedIntro;
      return report;
   }

   /// <summary>Confronta l'intera partitura di partenza con la stessa finestra della revisione proposta.</summary>
   private static JsonObject VerifyIntro(MusicalDocument original, MusicalDocument proposal, DocumentPreview midi, CancellationToken token)
   {
      var before = DocumentReview.Preview(original, token);
      if (original.DocumentId != proposal.DocumentId || proposal.Revision <= original.Revision || original.Parts.IsEmpty)
         throw new ArgumentException("expected_extension_of_original_revision");

      int end = original.Parts.Max(part => part.EndTick);
      var voices = proposal.Voices.ToDictionary(voice => voice.Id);
      var protectedVoices = original.Parts.Select(part => part.VoiceId).ToHashSet(StringComparer.Ordinal);
      var parts = proposal.Parts.Where(part => part.StartTick < end).OrderBy(part => part.Id, StringComparer.Ordinal);
      if (!original.Parts.OrderBy(part => part.Id, StringComparer.Ordinal).SequenceEqual(parts) ||
         !original.Voices.Where(voice => protectedVoices.Contains(voice.Id)).All(voice => voices.TryGetValue(voice.Id, out var current) && current == voice) ||
         !original.TempoMap.TakeWhile(t => t.Tick < end).SequenceEqual(proposal.TempoMap.TakeWhile(t => t.Tick < end)) ||
         !original.MeterMap.TakeWhile(m => m.Tick < end).SequenceEqual(proposal.MeterMap.TakeWhile(m => m.Tick < end)) ||
         !original.KeyMap.TakeWhile(k => k.Tick < end).SequenceEqual(proposal.KeyMap.TakeWhile(k => k.Tick < end)) ||
         !before.Events.SequenceEqual(midi.Events.TakeWhile(note => note.Tick < end)))
         throw new ArgumentException("protected_intro_changed");
      if (midi.Events.Length == before.Events.Length) throw new ArgumentException("missing_continuation_events");

      return new() { ["documentId"] = original.DocumentId, ["revision"] = original.Revision,
         ["startTick"] = 0, ["endTickExclusive"] = end, ["matchingEvents"] = before.Events.Length };
   }
}
