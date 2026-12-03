// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-03
// Conserva snapshot e giornali locali tramite sostituzione atomica e lock tra processi.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json.Nodes;

namespace CubaseMCP.Studio;

/// <summary>Archivio locale versionato con file atomici e accesso esclusivo condiviso dai processi MCP.</summary>
internal sealed class StudioStore(string root)
{
   internal static string DefaultRoot => Environment.GetEnvironmentVariable("CUBASEMCP_STATE_DIR")
      ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CubaseMCP", "studio");

   /// <summary>Serializza le operazioni sull’archivio e sul progetto durante un comando composto.</summary>
   internal FileStream Lock()
   {
      Directory.CreateDirectory(root);
      try { return new FileStream(Path.Combine(root, "studio.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
      catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33) { throw new StudioFault("studio_busy"); }
   }

   private string PathFor(string kind, string id)
   {
      if (!Guid.TryParseExact(id, "N", out _)) throw new StudioFault("invalid_id");
      return Path.Combine(root, kind + "-" + id + ".json");
   }

   /// <summary>Carica un record verificandone formato, ID e tipo.</summary>
   internal JsonObject Get(string kind, string id)
   {
      string path = PathFor(kind, id);
      if (!File.Exists(path)) throw new StudioFault(kind + "_not_found");
      var record = JsonNode.Parse(File.ReadAllBytes(path)) as JsonObject;
      if (record is null || (int?)record["formatVersion"] != 1 || (string?)record["id"] != id || (string?)record["kind"] != kind)
         throw new StudioFault("invalid_stored_record");
      return record;
   }

   /// <summary>Scrive e scarica il file temporaneo prima della sostituzione nella stessa directory.</summary>
   internal void Save(JsonObject record, bool overwrite = true)
   {
      string path = PathFor((string)record["kind"]!, (string)record["id"]!);
      string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
      try
      {
         using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
         {
            using var writer = new System.Text.Json.Utf8JsonWriter(stream);
            record.WriteTo(writer);
            writer.Flush();
            stream.Flush(true);
         }
         File.Move(temp, path, overwrite);
      }
      catch (IOException ex) when (!overwrite && (ex.HResult & 0xffff) is 80 or 183) { throw new StudioFault("record_already_exists"); }
      finally { File.Delete(temp); }
   }

   /// <summary>Elenca una pagina di intestazioni senza esporre un percorso arbitrario al client.</summary>
   internal JsonObject List(string kind, int offset)
   {
      var rows = new JsonArray();
      var paths = Directory.EnumerateFiles(root, kind + "-*.json").OrderByDescending(File.GetLastWriteTimeUtc)
         .ThenBy(p => p, StringComparer.Ordinal).Skip(offset).Take(51).ToArray();
      foreach (var path in paths.Take(50))
      {
         var id = Path.GetFileNameWithoutExtension(path)[(kind.Length + 1)..];
         var item = Get(kind, id);
         rows.Add((JsonNode)new JsonObject { ["id"] = id, ["label"] = (string?)item["label"],
            ["createdUtc"] = (string?)item["createdUtc"], ["phase"] = (string?)item["phase"] });
      }
      return new() { ["status"] = "verified", ["records"] = rows, ["nextOffset"] = paths.Length > 50 ? offset + 50 : null };
   }
}
