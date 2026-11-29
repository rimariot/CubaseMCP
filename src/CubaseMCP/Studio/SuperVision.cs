// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-11-29
// Risolve il modulo Loudness di SuperVision e legge i suoi risultati tramite DirectAccess.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Globalization;
using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Identifica i risultati del modulo Loudness in base a istanza, modulo, titolo e unità osservati.</summary>
internal static class SuperVision
{
   /// <summary>Interpreta il display nel dominio dichiarato dal plugin, conservando i limiti di scala come dati assenti.</summary>
   internal static double? Metric(JsonObject? parameter, string unit, bool zeroIsFloor = true)
   {
      if (parameter is null || (bool?)parameter["available"] != true || parameter["value"] is null ||
         (zeroIsFloor && (double)parameter["value"]! <= 0)) return null;
      var display = ((string?)parameter["display"])?.Trim();
      var suffix = " " + unit;
      if (display?.EndsWith(suffix, StringComparison.Ordinal) != true) return null;
      return double.TryParse(display[..^suffix.Length].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n)
         && double.IsFinite(n) ? n : null;
   }

   private static int ModuleNumber(JsonObject p)
   {
      var title = (string?)p["title"];
      const string prefix = "Module Type ";
      return title?.StartsWith(prefix, StringComparison.Ordinal) == true && int.TryParse(title.AsSpan(prefix.Length), out var n) ? n : 0;
   }

   /// <summary>Legge le pagine della sola istanza richiesta e convalida di nuovo il modulo dopo la misura.</summary>
   internal static JsonObject Read(JsonObject args, Func<string, JsonObject, JsonObject> call)
   {
      string channel = (string)args["channelId"]!;
      int insert = (int)args["insert"]!;
      string slot = "insert." + insert;
      var slots = call("vst_slots", new() { ["channelId"] = channel, ["offset"] = insert - 1 });
      var plugin = slots["slots"]!.AsArray().OfType<JsonObject>().FirstOrDefault(s => (string?)s["slot"] == slot);
      if ((string?)plugin?["name"] != "SuperVision" || (string?)plugin?["vendor"] != "Steinberg Media Technologies" || plugin?["instance"] is null)
         throw new StudioFault("supervision_not_found");
      string instance = (string)plugin["instance"]!;
      JsonArray Page(int offset) => call("vst_parameters", new() { ["channelId"] = channel,
         ["slot"] = slot, ["instance"] = instance, ["offset"] = offset })["parameters"]!.AsArray();
      int total = (int)plugin["parameterCount"]!;
      int chosen = 0, header = -1, first = -1;
      string? pause = null, unit = null, autoReset = null, hold = null;
      JsonObject? peakBinding = null;
      bool finished = false;
      for (int offset = 0; offset < total && !finished;)
      {
         var page = Page(offset);
         if (page.Count == 0) throw new StudioFault("incomplete_parameter_page");
         foreach (var p in page.OfType<JsonObject>())
         {
            var number = ModuleNumber(p);
            if (number > 0)
            {
               if (chosen > 0) { finished = true; break; }
               if ((string?)p["display"] == "Loudness" && (args["module"] is null || (int)args["module"]! == number))
               {
                  chosen = number;
                  header = (int)p["index"]!;
               }
            }
            if (chosen == 0) continue;
            var title = (string?)p["title"];
            if (title == "Unit") unit = (string?)p["display"];
            if (title == "Pause " + chosen) pause = (string?)p["display"];
            if (title == "Auto-Pause " + chosen) hold = (string?)p["display"];
            if (title == "Auto-Reset " + chosen) autoReset = (string?)p["display"];
            if (title == "True Peak") { first = (int)p["index"]!; peakBinding = p; finished = true; break; }
         }
         offset += page.Count;
      }
      if (chosen == 0) throw new StudioFault("loudness_module_unavailable");
      if (first < 0) throw new StudioFault("loudness_results_unavailable");
      // Questi risultati adiacenti provengono da un unico callback del bridge.
      var metrics = Page(first).OfType<JsonObject>().TakeWhile(p => ModuleNumber(p) == 0).ToArray();
      JsonObject? Find(string name) => metrics.FirstOrDefault(p => (string?)p["title"] == name);
      var peak = Find("True Peak");
      var integrated = Find("Integrated");
      if (integrated is null || peak is null || !JsonNode.DeepEquals(peak["binding"], peakBinding!["binding"]))
         throw new StudioFault("loudness_layout_changed");
      var check = Page(header).OfType<JsonObject>().ToArray();
      if (check.Length == 0 || ModuleNumber(check[0]) != chosen || (string?)check[0]["display"] != "Loudness")
         throw new StudioFault("loudness_layout_changed");
      pause = (string?)check.FirstOrDefault(p => (string?)p["title"] == "Pause " + chosen)?["display"] ?? pause;
      var reading = new JsonObject { ["source"] = "SuperVision/DirectAccess", ["channelId"] = channel, ["slot"] = slot, ["instance"] = instance,
         ["pluginVersion"] = (string?)plugin["version"], ["module"] = chosen, ["unit"] = unit, ["pause"] = pause, ["autoReset"] = autoReset,
         ["holdOnStop"] = hold, ["freshness"] = "unverified", ["integratedIndex"] = (int?)integrated["index"], ["truePeakIndex"] = first,
         ["integratedBinding"] = (string?)integrated["binding"], ["truePeakBinding"] = (string?)peak["binding"] };
      return Decode(reading, metrics);
   }

   /// <summary>Rilegge insieme le misure della stessa istanza, verificando le identità dei due parametri principali.</summary>
   internal static JsonObject Refresh(JsonObject initial, Func<string, JsonObject, JsonObject> call)
   {
      var page = call("vst_parameters", new() { ["channelId"] = (string?)initial["channelId"], ["slot"] = (string?)initial["slot"],
         ["instance"] = (string?)initial["instance"], ["offset"] = (int)initial["truePeakIndex"]! });
      return Decode((JsonObject)initial.DeepClone(), page["parameters"]!.AsArray().OfType<JsonObject>().TakeWhile(p => ModuleNumber(p) == 0).ToArray());
   }

   private static JsonObject Decode(JsonObject reading, JsonObject[] metrics)
   {
      JsonObject? Find(string name) => metrics.FirstOrDefault(p => (string?)p["title"] == name);
      var peak = Find("True Peak");
      var integrated = Find("Integrated");
      if (peak is null || integrated is null || !JsonNode.DeepEquals(peak["binding"], reading["truePeakBinding"]) ||
         !JsonNode.DeepEquals(integrated["binding"], reading["integratedBinding"])) throw new StudioFault("loudness_layout_changed");
      reading["integratedLufs"] = (string?)reading["unit"] == "LUFS" ? Metric(integrated, "LUFS") : null;
      reading["truePeakDbtp"] = Metric(peak, "dB");
      reading["shortTermLufs"] = Metric(Find("Short-Term"), "LUFS");
      reading["momentaryLufs"] = Metric(Find("Momentary"), "LUFS");
      reading["rangeLu"] = Metric(Find("Range"), "LU", false);
      reading["integratedDisplay"] = (string?)integrated["display"];
      reading["truePeakDisplay"] = (string?)peak["display"];
      return reading;
   }
}
