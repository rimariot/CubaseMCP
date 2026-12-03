// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-11-29
// Last-Modified: 2026-12-03
// Scambia messaggi JSON con un processo figlio durante il collaudo.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace CubaseMCP.Tests;

/// <summary>Scambia righe JSON con un processo figlio e raccoglie STDERR su un flusso indipendente.</summary>
internal sealed class JsonProcess : IAsyncDisposable
{
   private readonly Process process;
   private readonly Task<string> stderr;
   private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

   /// <summary>Legge i contatori del processo server dopo aver aggiornato la vista di Windows.</summary>
   internal (long PrivateBytes, int Handles, double CpuMs) Counters()
   {
      process.Refresh();
      return (process.PrivateMemorySize64, process.HandleCount, process.TotalProcessorTime.TotalMilliseconds);
   }

   /// <summary>Avvia il processo con i tre flussi standard reindirizzati.</summary>
   /// <param name="file">Eseguibile da avviare.</param>
   /// <param name="arguments">Argomenti passati singolarmente al processo.</param>
   /// <param name="codexHome">Directory del profilo temporaneo per i test di Codex.</param>
   /// <param name="stateDirectory">Archivio isolato per i giornali prodotti dall'EXE sotto collaudo.</param>
   internal JsonProcess(string file, IEnumerable<string>? arguments = null, string? codexHome = null, string? stateDirectory = null)
   {
      var start = new ProcessStartInfo(file)
      {
         UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
         RedirectStandardError = true, CreateNoWindow = true, StandardInputEncoding = new UTF8Encoding(false),
         StandardOutputEncoding = new UTF8Encoding(false, true), StandardErrorEncoding = Encoding.UTF8
      };
      foreach (var argument in arguments ?? [])
         start.ArgumentList.Add(argument);
      if (codexHome is not null)
         start.Environment["CODEX_HOME"] = codexHome;
      if (stateDirectory is not null)
         start.Environment["CUBASEMCP_STATE_DIR"] = stateDirectory;
      process = Process.Start(start) ?? throw new InvalidOperationException($"Cannot start {file}.");
      stderr = process.StandardError.ReadToEndAsync();
   }

   /// <summary>Invia un frame UTF-8 seguito da LF.</summary>
   internal async Task Send(string line)
   {
      await Bytes(Encoding.UTF8.GetBytes(line + "\n"));
   }

   /// <summary>Scrive sul flusso di ingresso i byte forniti, anche se il frame è malformato.</summary>
   internal async Task Bytes(byte[] bytes)
   {
      await process.StandardInput.BaseStream.WriteAsync(bytes).AsTask().WaitAsync(Timeout);
      await process.StandardInput.BaseStream.FlushAsync().WaitAsync(Timeout);
   }

   /// <summary>Legge un oggetto JSON da STDOUT entro il timeout di prova.</summary>
   internal async Task<JsonObject> Read(TimeSpan? timeout = null)
   {
      string? line = await process.StandardOutput.ReadLineAsync().WaitAsync(timeout ?? Timeout);
      if (line is null)
         throw new InvalidDataException("Unexpected EOF. " + await stderr.WaitAsync(Timeout));
      return JsonNode.Parse(line)?.AsObject() ?? throw new InvalidDataException("Expected JSON object on stdout.");
   }

   /// <summary>Invia una richiesta e verifica versione JSON-RPC e ID della risposta.</summary>
   internal async Task<JsonObject> Exchange(string request, TimeSpan? timeout = null)
   {
      await Send(request);
      var reply = await Read(timeout);
      var id = JsonNode.Parse(request)!["id"];
      if (!JsonNode.DeepEquals(id, reply["id"]) || (string?)reply["jsonrpc"] != "2.0")
         throw new InvalidDataException("Uncorrelated JSON-RPC response: " + reply);
      return reply;
   }

   /// <summary>Chiude STDIN e verifica l’uscita del processo.</summary>
   /// <returns>Il contenuto di STDERR, dopo il completamento del processo.</returns>
   internal async Task<string> Finish()
   {
      process.StandardInput.Close();
      var tail = process.StandardOutput.ReadToEndAsync();
      await Task.WhenAll(process.WaitForExitAsync(), tail, stderr).WaitAsync(Timeout);
      if (process.ExitCode != 0 || tail.Result.Length != 0)
         throw new InvalidDataException($"Exit {process.ExitCode}, unexpected stdout: {tail.Result}, stderr: {stderr.Result}");
      return stderr.Result;
   }

   /// <summary>Termina il processo se ancora attivo e rilascia gli handle del collaudo.</summary>
   public async ValueTask DisposeAsync()
   {
      if (!process.HasExited)
      {
         process.Kill(entireProcessTree: true);
         await process.WaitForExitAsync().WaitAsync(Timeout);
      }
      process.Dispose();
   }
}
