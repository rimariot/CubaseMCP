// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Risolve i controlli selezionati, esegue scritture condizionali e rilegge lo stato in Cubase.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using CubaseMCP.Cubase;
using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Descrive un impedimento verificabile durante una transazione di studio.</summary>
internal sealed class StudioFault(string reason, bool uncertain = false) : Exception(reason)
{
   internal bool Uncertain { get; } = uncertain;
}

/// <summary>Adatta i comandi del bridge alle letture e scritture reversibili di un singolo piano.</summary>
internal sealed class StudioHost(BridgeProbe bridge, string context, CancellationToken token)
{
   private static readonly ProjectTool MixSet = new("snapshot_mix_set", "", true, "channelId", "parameter", "binding", "expected", "value");
   private static readonly ProjectTool VstSet = new("snapshot_vst_set", "", true, "channelId", "slot", "instance", "index", "binding", "expected", "value");
   private static readonly ProjectTool RouteSet = new("snapshot_route_set", "", true, "channelId", "field", "previous", "destination");
   private static readonly ProjectTool RecordSet = new("snapshot_record_set", "", true, "channelId", "recordMode", "expected", "enabled");
   private static readonly ProjectTool SelectChannel = new("snapshot_select", "", true, "channelId");
   private string? original;
   private string? selectedByUs;
   private long selectedAt;

   /// <summary>Controlla contesto e trasporto, quindi conserva la selezione originale.</summary>
   internal void Open()
   {
      var transport = Call("transport_state", new());
      if ((bool?)transport["stopped"] != true || (bool?)transport["recording"] != false)
         throw new StudioFault("stopped_transport_required");
      original = (string?)Call("mixconsole_channels", new())["selectedId"];
   }

   private JsonObject Call(string name, JsonObject args) => Call(ProjectTool.All.First(t => t.Name == name), args);

   private JsonObject Call(ProjectTool tool, JsonObject args, CancellationToken? cancellation = null)
   {
      if (tool.Writes || tool.Fields.Contains("context")) args["context"] = context;
      var result = bridge.Execute(tool, args, cancellation ?? token);
      if ((string?)result["status"] != "verified")
         throw new StudioFault((string?)result["reason"] ?? "missing_readback", (string?)result["status"] == "unknown");
      if ((string?)result["context"] != context) throw new StudioFault("stale_context", tool.Writes);
      return result["observed"]!.AsObject();
   }

   private void Select(string channel)
   {
      var bank = Call("mixconsole_channels", new());
      if ((string?)bank["selectedId"] == channel) return;
      if (original is null) throw new StudioFault("original_selection_unavailable");
      if (!bank["tracks"]!.AsArray().Any(t => (string?)t?["channelId"] == channel)) throw new StudioFault("channel_outside_bank");
      SelectPreservingArming(channel, token);
   }

   private Dictionary<string, JsonObject> RecordingBank(CancellationToken cancellation)
   {
      var bank = Call(ProjectTool.All.First(t => t.Name == "midi_record_targets"), new(), cancellation);
      var tracks = bank["tracks"]!.AsArray().OfType<JsonObject>().ToDictionary(t => (string)t["channelId"]!, StringComparer.Ordinal);
      if ((bool?)bank["complete"] != true || tracks.Values.Any(t => t["armed"] is null || t["monitor"] is null))
         throw new StudioFault("record_bank_incomplete");
      return tracks;
   }

   private void SelectPreservingArming(string channel, CancellationToken cancellation)
   {
      var before = RecordingBank(cancellation);
      cancellation.ThrowIfCancellationRequested();
      Call(SelectChannel, new() { ["channelId"] = channel }, CancellationToken.None);
      selectedByUs = channel;
      selectedAt = Environment.TickCount64;
      var after = RecordingBank(CancellationToken.None);
      if (!before.Keys.ToHashSet().SetEquals(after.Keys)) throw new StudioFault("record_bank_changed");
      foreach (var (id, initial) in before)
      {
         foreach (string field in new[] { "armed", "monitor" })
         {
            bool old = (bool)initial[field]!, current = (bool)after[id][field]!;
            if (old != current)
               Call(RecordSet, new() { ["channelId"] = id, ["recordMode"] = field == "armed" ? "arm" : "monitor",
                  ["expected"] = current ? 1.0 : 0.0, ["enabled"] = old }, CancellationToken.None);
         }
      }
   }

   /// <summary>Ripristina la selezione soltanto se l’ultima selezione effettuata è ancora attiva.</summary>
   internal void Close()
   {
      if (selectedByUs is null || original is null || selectedByUs == original) return;
      if ((string?)Call(ProjectTool.All.First(t => t.Name == "mixconsole_channels"), new(), CancellationToken.None)["selectedId"] != selectedByUs)
         throw new StudioFault("selection_changed_externally");
      SelectPreservingArming(original, CancellationToken.None);
   }

   /// <summary>Legge valore e identità del binding richiesto direttamente nella DAW.</summary>
   internal JsonObject Read(JsonObject target)
   {
      string channel = (string)target["channelId"]!;
      string? section = (string?)target["section"];
      string? parameter = (string?)target["parameter"];
      JsonObject data;
      if (section == "recording")
      {
         var tracks = Call("midi_record_targets", new())["tracks"]!.AsArray();
         var track = tracks.FirstOrDefault(t => (string?)t?["channelId"] == channel);
         bool? flag = (bool?)track?[parameter == "arm" ? "armed" : "monitor"];
         if (flag is null) throw new StudioFault("record_control_unavailable");
         data = new() { ["binding"] = "record/" + parameter, ["value"] = flag.Value ? 1.0 : 0.0,
            ["display"] = flag.Value ? "on" : "off", ["kind"] = "switch" };
      }
      else if (section == "routing")
      {
         var tracks = Call("midi_record_targets", new())["tracks"]!.AsArray();
         var route = (string?)tracks.FirstOrDefault(t => (string?)t?["channelId"] == channel)?["routing"]?[parameter!];
         if (string.IsNullOrWhiteSpace(route)) throw new StudioFault("routing_unavailable");
         data = new() { ["binding"] = "MidiChannel/" + parameter, ["value"] = route, ["display"] = route, ["kind"] = "routing" };
      }
      else
      {
         Select(channel);
         if (section is null)
         {
            while (true)
            {
               try
               {
                  data = Call("vst_parameter_read", VstArgs(target))["parameter"]!.AsObject();
                  break;
               }
               catch (StudioFault e) when (selectedByUs == channel && Environment.TickCount64 - selectedAt <= 1500 &&
                  e.Message is "empty_slot" or "instance_unavailable" or "instance_changed" or "parameter_unavailable")
               {
                  if (token.WaitHandle.WaitOne(50)) token.ThrowIfCancellationRequested();
               }
            }
         }
         else
         {
            // Cubase può confermare la selezione prima di pubblicare titoli e valori del nuovo canale.
            do
            {
               var observed = Call("mixconsole_read", new() { ["channelId"] = channel, ["section"] = section });
               data = observed["controls"]!.AsArray().OfType<JsonObject>().FirstOrDefault(p => (string?)p["parameter"] == parameter)
                  ?? throw new StudioFault("parameter_unavailable");
               if ((bool?)data["available"] == true || selectedByUs != channel || Environment.TickCount64 - selectedAt > 1500) break;
               if (token.WaitHandle.WaitOne(50)) token.ThrowIfCancellationRequested();
            } while (true);
         }
         if ((bool?)data["available"] != true || data["binding"] is null || data["value"] is null)
            throw new StudioFault("parameter_unavailable");
      }
      return new() { ["key"] = Key(target), ["target"] = target.DeepClone(), ["binding"] = data["binding"]!.DeepClone(),
         ["value"] = data["value"]!.DeepClone(), ["display"] = data["display"]?.DeepClone(),
         ["kind"] = (string?)data["kind"] ?? (string?)data["type"], ["writable"] = (bool?)data["writable"] ?? true };
   }

   /// <summary>Invia valore atteso e richiesto nello stesso comando condizionale della DAW.</summary>
   internal void Write(JsonObject target, string binding, JsonNode previous, JsonNode desired)
   {
      string channel = (string)target["channelId"]!;
      if ((string?)target["section"] == "recording")
      {
         Call(RecordSet, new() { ["channelId"] = channel, ["recordMode"] = (string?)target["parameter"],
            ["expected"] = previous.DeepClone(), ["enabled"] = desired.GetValue<double>() == 1 });
         return;
      }
      Select(channel);
      if ((string?)target["section"] == "routing")
      {
         Call(RouteSet, new() { ["channelId"] = channel, ["field"] = (string?)target["parameter"],
            ["previous"] = previous.DeepClone(), ["destination"] = desired.DeepClone() });
         return;
      }
      bool vst = target["slot"] is not null;
      var args = vst ? VstArgs(target) : new JsonObject { ["channelId"] = channel, ["parameter"] = (string?)target["parameter"] };
      args["binding"] = binding;
      args["expected"] = previous.DeepClone();
      args["value"] = desired.DeepClone();
      Call(vst ? VstSet : MixSet, args);
   }

   private static JsonObject VstArgs(JsonObject target) => new() { ["channelId"] = (string?)target["channelId"],
      ["slot"] = (string?)target["slot"], ["instance"] = (string?)target["instance"], ["index"] = (int?)target["index"] };

   /// <summary>Identifica una posizione indipendentemente dal valore o dall’istanza che la occupa.</summary>
   internal static string Key(JsonObject target) => target["slot"] is null
      ? $"{target["channelId"]}/{target["section"]}/{target["parameter"]}"
      : $"{target["channelId"]}/vst/{target["slot"]}/{target["index"]}";

   /// <summary>Confronta valori nella scala nativa usando la stessa tolleranza del bridge.</summary>
   internal static bool Equal(JsonNode? a, JsonNode? b) => a is JsonValue av && b is JsonValue bv &&
      av.TryGetValue<double>(out var x) && bv.TryGetValue<double>(out var y)
         ? Math.Abs(x - y) < 0.0001 : JsonNode.DeepEquals(a, b);
}
