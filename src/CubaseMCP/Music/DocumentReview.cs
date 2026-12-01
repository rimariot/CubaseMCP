// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Confronta le revisioni per identità e prepara le note MIDI in ordine di esecuzione.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace CubaseMCP.Music;

/// <summary>Proiezione di una nota con identità simbolica e coordinate MIDI assolute.</summary>
internal sealed record MidiPreviewNote(string EventId, string PartId, string VoiceId, int Channel, int Pitch,
   int Velocity, int Tick, int DurationTicks);

/// <summary>Note ordinate e risoluzione temporale della revisione proiettata in memoria.</summary>
internal sealed record DocumentPreview(string DocumentId, int Revision, int TicksPerQuarter, MidiPreviewNote[] Events);

/// <summary>Confronto simbolico e proiezione delle revisioni senza accesso a porte o dispositivi.</summary>
internal static class DocumentReview
{
   /// <summary>Ordina per attacco, canale, altezza e ID ordinale, anche per note simultanee e sovrapposte.</summary>
   internal static DocumentPreview Preview(MusicalDocument document, CancellationToken token)
   {
      var score = document.ToScoreNotes();
      var parts = document.Parts.ToDictionary(part => part.Id);
      var events = document.Notes.Select(note =>
      {
         token.ThrowIfCancellationRequested();
         var midi = score[note.Id];
         return new MidiPreviewNote(note.Id, note.PartId, parts[note.PartId].VoiceId, midi.Channel,
            midi.Pitch, midi.Velocity, midi.Tick, midi.Duration);
      }).OrderBy(note => note.Tick).ThenBy(note => note.Channel).ThenBy(note => note.Pitch)
         .ThenBy(note => note.EventId, StringComparer.Ordinal).ToArray();
      return new(document.DocumentId, document.Revision, document.TicksPerQuarter, events);
   }

   /// <summary>Confronta le note per ID, riportando campi modificati, aggiunte, rimozioni e contesto del documento.</summary>
   internal static JsonObject Compare(MusicalDocument before, MusicalDocument after, CancellationToken token)
   {
      before.Validate();
      after.Validate();
      if (before.DocumentId != after.DocumentId || after.Revision <= before.Revision)
         throw new ArgumentException("Expected a later revision of the same document.");
      var json = MusicJsonContext.Default;
      var left = before.Notes.ToDictionary(note => note.Id);
      var right = after.Notes.ToDictionary(note => note.Id);
      var changes = new JsonArray();
      foreach (string id in left.Keys.Union(right.Keys).Order(StringComparer.Ordinal))
      {
         token.ThrowIfCancellationRequested();
         bool existed = left.TryGetValue(id, out var oldNote);
         bool exists = right.TryGetValue(id, out var newNote);
         if (existed && exists && oldNote == newNote) continue;
         var change = new JsonObject { ["eventId"] = id };
         if (!existed || !exists)
         {
            change["kind"] = existed ? "removed" : "added";
            change[existed ? "before" : "after"] = JsonSerializer.SerializeToNode(existed ? oldNote : newNote, json.MusicalNote);
         }
         else
         {
            change["kind"] = "modified";
            change["fields"] = Differences(JsonSerializer.SerializeToNode(oldNote, json.MusicalNote)!.AsObject(),
               JsonSerializer.SerializeToNode(newNote, json.MusicalNote)!.AsObject());
         }
         changes.Add((JsonNode)change);
      }

      // Parti e voci sono identificate per ID. Le mappe sono già ordinate per tick dal validatore v1.
      static JsonObject Context(MusicalDocument doc)
      {
         var context = new JsonObject { ["source"] = doc.Source };
         var metadata = MusicJsonContext.Default;
         context["tempoMap"] = JsonSerializer.SerializeToNode(doc.TempoMap, metadata.ImmutableArrayTempoChange);
         context["meterMap"] = JsonSerializer.SerializeToNode(doc.MeterMap, metadata.ImmutableArrayMeterChange);
         context["keyMap"] = JsonSerializer.SerializeToNode(doc.KeyMap, metadata.ImmutableArrayKeyChange);
         context["parts"] = new JsonArray(doc.Parts.OrderBy(p => p.Id, StringComparer.Ordinal)
            .Select(p => JsonSerializer.SerializeToNode(p, metadata.MusicalPart)).ToArray());
         context["voices"] = new JsonArray(doc.Voices.OrderBy(v => v.Id, StringComparer.Ordinal)
            .Select(v => JsonSerializer.SerializeToNode(v, metadata.MusicalVoice)).ToArray());
         return context;
      }
      return new() { ["documentId"] = before.DocumentId, ["beforeRevision"] = before.Revision,
         ["afterRevision"] = after.Revision, ["documentChanges"] = Differences(Context(before), Context(after)), ["events"] = changes };
   }

   private static JsonObject Differences(JsonObject before, JsonObject after)
   {
      var fields = new JsonObject();
      foreach (var (key, value) in before)
         if (!JsonNode.DeepEquals(value, after[key]))
            fields[key] = new JsonObject { ["before"] = value?.DeepClone(), ["after"] = after[key]?.DeepClone() };
      return fields;
   }
}
