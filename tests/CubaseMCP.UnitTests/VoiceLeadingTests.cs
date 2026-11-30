// Product: CubaseMCP
// Author: Riccardo Mariotti
// Created: 2026-12-01
// Last-Modified: 2026-12-01
// Checks voice identity, exact bass preservation, counterpoint facts and constrained voicing preferences.
// SPDX-License-Identifier: MIT
// Copyright (c) 2026 Riccardo Mariotti. See LICENSE for terms and warranty disclaimer.

using System.Text.Json;
using CubaseMCP.Music;
using Xunit;

namespace CubaseMCP.UnitTests;

/// <summary>Exercises the offline comparison through the versioned document and the native command's query format.</summary>
public sealed class VoiceLeadingTests
{
   private static Stream Fixture(string name) => typeof(VoiceLeadingTests).Assembly.GetManifestResourceStream("Music." + name + ".json")!;
   private static MusicalDocument Document(string name = "voice-leading-am-f")
   {
      using var file = Fixture(name);
      return MusicalDocument.Read(file);
   }

   private static VoiceLeadingQuery Request()
   {
      using var file = Fixture("voice-leading-am-f-query");
      return JsonSerializer.Deserialize(file, MusicJsonContext.Default.VoiceLeadingQuery)!;
   }

   private static MusicalDocument TwoLines(int a, int b, int c, int d) => new(1, "two-lines", 1, "Due linee identificate", 480,
      [new(0, 120)], [new(0, 4, 4)], [], [new("a", "bass", 1), new("b", "melody", 1)],
      [new("one", "a", 100, 1060), new("two", "b", 100, 1060)],
      [new("a1", "one", 0, 480, a, 80), new("b1", "two", 0, 480, b, 72),
       new("a2", "one", 480, 480, c, 81), new("b2", "two", 480, 480, d, 73)]);

   /// <summary>Finds both F/A voicings and explains the lower cost by common tones and travel in identified lines.</summary>
   [Fact]
   public void RanksBothVisionVoicingsAndPreservesTheHeldBass()
   {
      var doc = Document();
      var query = Request();
      var report = VoiceLeading.Compare(doc, query);
      Assert.Equal("ranked", report.Status);
      Assert.True(report.Search!.Complete);
      var bass = Assert.Single(report.LockedBassEvents);
      Assert.Equal(new VoiceEvent("bass-a", "low-part", "bass", 1, 69, 0, 960, 88), bass);
      Assert.Equal(2, report.Alternatives.Length);
      var best = report.Alternatives[0];
      var other = report.Alternatives[1];
      Assert.True(best.IsWritten);
      Assert.False(other.IsWritten);
      Assert.Equal(new[] { 69, 72, 77 }, best.Lines.Select(l => l.To.Pitch));
      Assert.Equal(new[] { 69, 77, 84 }, other.Lines.Select(l => l.To.Pitch));
      Assert.Equal(new[] { 0, 0, 1 }, best.Lines.Select(l => l.Semitones));
      Assert.Equal(new[] { 0, 5, 8 }, other.Lines.Select(l => l.Semitones));
      Assert.Equal((2, 1L, 7, 8), (best.CommonNotes, best.TotalSemitones, best.FromSpan, best.ToSpan));
      Assert.Equal((1, 13L, 15), (other.CommonNotes, other.TotalSemitones, other.ToSpan));
      Assert.Equal(new VoicingCost(1, 2, 0, 0), best.Cost);
      Assert.Equal(new VoicingCost(13, 4, 0, 0), other.Cost);
      Assert.Equal(new VoicingPreference("lowerCost", new(12, 2, 0, 0)), report.Preference);
      Assert.All(report.Alternatives, option =>
      {
         Assert.True(option.LockedBassPreserved);
         var low = Assert.Single(option.Lines, l => l.From.VoiceId == "bass");
         Assert.Equal(bass, low.From);
         Assert.Equal(bass, low.To);
         foreach (var line in option.Lines)
         {
            var original = Assert.Single(report.To, n => n.Id == line.To.Id);
            Assert.Equal(original, line.To with { Pitch = original.Pitch });
            Assert.Equal(Math.Min(line.From.Pitch, line.To.Pitch), line.LowestPitch);
            Assert.Equal(Math.Max(line.From.Pitch, line.To.Pitch), line.HighestPitch);
         }
      });
      var reordered = VoiceLeading.Compare(doc with { Notes = [.. doc.Notes.Reverse()], Parts = [.. doc.Parts.Reverse()] }, query);
      Assert.Equal(JsonSerializer.Serialize(report, MusicJsonContext.Default.VoiceLeadingReport),
         JsonSerializer.Serialize(reordered, MusicJsonContext.Default.VoiceLeadingReport));
   }

   /// <summary>Identifies motion and strict crossings by voice, including compound fifths, unisons and similar motion.</summary>
   [Theory]
   [InlineData(60, 67, 62, 69, "parallel", true, false)]
   [InlineData(60, 79, 62, 81, "parallel", true, false)]
   [InlineData(60, 64, 60, 65, "oblique", false, false)]
   [InlineData(60, 67, 62, 65, "contrary", false, false)]
   [InlineData(60, 67, 67, 60, "contrary", false, true)]
   [InlineData(60, 64, 62, 69, "similar", false, false)]
   [InlineData(60, 65, 62, 67, "parallel", false, false)]
   [InlineData(60, 67, 60, 67, "stationary", false, false)]
   [InlineData(60, 64, 62, 62, "contrary", false, false)]
   public void StyleChangesTheJudgmentButNotTheMotion(int a, int b, int c, int d, string motion, bool fifth, bool crossing)
   {
      var doc = TwoLines(a, b, c, d);
      var strict = VoiceLeading.Compare(doc, new(100, 580, "contrapuntal"));
      var free = VoiceLeading.Compare(doc, new(100, 580, "parallel-friendly"));
      Assert.Equal("observed", strict.Status);
      var pair = Assert.Single(strict.Written!.Pairs);
      Assert.Equal(new PairMotion("a2", "b2", b - a, d - c, motion, crossing, fifth), pair);
      Assert.Equal(pair, Assert.Single(free.Written!.Pairs));
      Assert.Equal(fifth ? 12 : 0, strict.Written.Cost.ParallelFifths);
      Assert.Equal(0, free.Written.Cost.ParallelFifths);
      Assert.Equal(crossing ? 6 : 0, strict.Written.Cost.Crossings);
      Assert.Equal(fifth ? 12 : 0, strict.Written.Cost.Total - free.Written.Cost.Total);
   }

   /// <summary>Shows the unresolved Artist chord IDs before reporting any crossings, fifths or ranked alternatives.</summary>
   [Fact]
   public void PolyphonicReturnCannotImplyAnInnerVoiceMapping()
   {
      var report = VoiceLeading.Compare(Document("phrase-r2"), new(32642, 34561, "contrapuntal", "bass"));
      Assert.Equal("ambiguous", report.Status);
      var issue = Assert.Single(report.Unresolved);
      Assert.Equal(("chords", "ambiguousPairing"), (issue.VoiceId, issue.Reason));
      Assert.Equal(new[] { "chord-01", "chord-02", "chord-03" }, issue.FromEventIds);
      Assert.Equal(new[] { "chord-07", "chord-08", "chord-09" }, issue.ToEventIds);
      Assert.Null(report.Written);
      Assert.Empty(report.Alternatives);
   }

   /// <summary>Two singleton endpoints do not establish an inner line if unidentified notes overlap between them.</summary>
   [Fact]
   public void InterveningPolyphonyMakesPairingAmbiguous()
   {
      var doc = TwoLines(60, 67, 62, 69);
      doc = doc with { Notes = doc.Notes.Add(new("extra", "one", 200, 80, 65, 75)) };
      var report = VoiceLeading.Compare(doc, new(100, 580, "contrapuntal"));
      var issue = Assert.Single(report.Unresolved);
      Assert.Equal("ambiguous", report.Status);
      Assert.Equal(new[] { "a1", "extra" }, issue.OverlappingIds);
      Assert.Null(report.Written);
   }

   /// <summary>A style that permits parallel fifths can select the original pair while the other favors an alternative.</summary>
   [Fact]
   public void ProfilesCanPreferDifferentFeasibleVoicings()
   {
      var doc = TwoLines(60, 67, 62, 69);
      var query = new VoiceLeadingQuery(100, 580, "contrapuntal", Registers: [new("a", 57, 62), new("b", 62, 69)]);
      var strict = VoiceLeading.Compare(doc, query);
      var free = VoiceLeading.Compare(doc, query with { Profile = "parallel-friendly" });
      Assert.Equal(new long[] { 12, 20 }, strict.Alternatives.Select(a => a.Cost.Total));
      Assert.Equal(new long[] { 8, 12 }, free.Alternatives.Select(a => a.Cost.Total));
      Assert.False(strict.Alternatives[0].IsWritten);
      Assert.True(free.Alternatives[0].IsWritten);
      Assert.Equal(strict.Written!.Pairs, free.Written!.Pairs);
      Assert.Equal(new VoicingCost(-4, 0, 0, 12), strict.Preference!.AdvantageOverSecond);
   }

   /// <summary>Separates an incomplete search from a proof of incompatibility and reproduces the ranking with more work.</summary>
   [Fact]
   public void BoundedSearchOnlyClaimsOptimalityAfterCompletion()
   {
      var doc = Document();
      var query = Request();
      var partial = VoiceLeading.Compare(doc, query with { ChoiceLimit = 2 });
      Assert.Equal("searchIncomplete", partial.Status);
      Assert.Equal(new VoicingSearchInfo(2, 2, false), partial.Search);
      Assert.True(Assert.Single(partial.Alternatives).LockedBassPreserved);
      Assert.Empty(partial.Conflicts);
      Assert.Null(partial.Preference);
      Assert.Equal("ranked", VoiceLeading.Compare(doc, query with { ChoiceLimit = 6 }).Status);
      Assert.Throws<ArgumentException>(() => VoiceLeading.Compare(doc, query with { ChoiceLimit = 0 }));
   }

   /// <summary>A sustained event resolves its own correspondence in a polyphonic voice and cannot be revoiced.</summary>
   [Fact]
   public void ASharedEventSurvivesPolyphonicPairing()
   {
      var doc = TwoLines(60, 64, 62, 65);
      doc = doc with { Parts = [doc.Parts[0], doc.Parts[1] with { VoiceId = "a" }],
         Notes = [doc.Notes[0] with { DurationTicks = 960 }, doc.Notes[1], doc.Notes[3]] };
      var report = VoiceLeading.Compare(doc, new(100, 580, "contrapuntal", Registers: [new("a", 48, 77)]));
      Assert.Equal("ranked", report.Status);
      foreach (var option in report.Alternatives)
      {
         var held = Assert.Single(option.Lines, l => l.From.Id == "a1");
         Assert.Equal(held.From, held.To);
         Assert.Equal("b2", Assert.Single(option.Lines, l => l.From.Id == "b1").To.Id);
      }
   }

   /// <summary>Reports the specific missing pitch class when both upper registers can only take the other class.</summary>
   [Fact]
   public void RegisterCapacityExplainsWhyNoSolutionExists()
   {
      var report = VoiceLeading.Compare(Document(), Request() with { Registers = [new("middle", 72, 72), new("upper", 72, 76)] });
      Assert.Equal("incompatible", report.Status);
      Assert.Empty(report.Alternatives);
      var issue = Assert.Single(report.Conflicts);
      Assert.Equal("insufficientRegisterCapacity", issue.Reason);
      Assert.Equal(new[] { 5 }, issue.PitchClasses);
      Assert.Equal(1, issue.RequiredSlots);
      Assert.Empty(issue.EligibleEventIds!);
   }

   /// <summary>Retains the written reading as evidence even when only a crossed alternative obeys the ranges.</summary>
   [Fact]
   public void RegistersCanExcludeTheWrittenTargetButStillAdmitASolution()
   {
      var query = Request() with { Registers = [new("middle", 72, 77), new("upper", 72, 76)] };
      var report = VoiceLeading.Compare(Document(), query);
      Assert.Equal("ranked", report.Status);
      var solution = Assert.Single(report.Alternatives);
      Assert.False(solution.IsWritten);
      Assert.Equal(new[] { 69, 77, 72 }, solution.Lines.Select(l => l.To.Pitch));
      Assert.Equal(1, solution.CrossingCount);
      Assert.True(solution.LockedBassPreserved);
      Assert.True(report.Written!.IsWritten);
      Assert.Equal(new VoicingPreference("onlyFeasible", null), report.Preference);
   }

   /// <summary>Equal-cost alternatives receive no unique stylistic preference.</summary>
   [Fact]
   public void EqualDistanceInEitherOctaveIsReportedAsATie()
   {
      var doc = TwoLines(48, 66, 48, 72);
      var report = VoiceLeading.Compare(doc, new(100, 580, "contrapuntal", "a", [new("b", 60, 72)]));
      Assert.Equal(new[] { 60, 72 }, report.Alternatives.Select(v => v.Lines[1].To.Pitch));
      Assert.Equal(new VoicingPreference("equalCost", new(0, 0, 0, 0)), report.Preference);
   }

   /// <summary>Checks a moving locked line across parts and includes its notes outside the two sampled instants.</summary>
   [Fact]
   public void LockProtectsTheEntireWrittenLineIncludingRearticulation()
   {
      var doc = TwoLines(48, 67, 50, 69);
      doc = doc with { Parts = doc.Parts.Add(new("later", "a", 1000, 1300)),
         Notes = doc.Notes.Add(new("a3", "later", 61, 190, 53, 78)) };
      var report = VoiceLeading.Compare(doc, new(100, 580, "contrapuntal", "a", [new("b", 48, 81)]));
      Assert.Equal("ranked", report.Status);
      Assert.Equal(new[] { "a1", "a2", "a3" }, report.LockedBassEvents.Select(e => e.Id));
      Assert.Equal((1061, 1251), (report.LockedBassEvents[2].StartTick, report.LockedBassEvents[2].EndTick));
      Assert.All(report.Alternatives, option =>
      {
         Assert.True(option.LockedBassPreserved);
         var low = Assert.Single(option.Lines, l => l.From.VoiceId == "a");
         Assert.Equal(report.LockedBassEvents[0], low.From);
         Assert.Equal(report.LockedBassEvents[1], low.To);
         Assert.Equal(2, low.Semitones);
         Assert.All(option.Lines, l => Assert.True(l.To.Pitch >= low.To.Pitch));
      });
      var impossible = VoiceLeading.Compare(doc, new(100, 580, "contrapuntal", "a", [new("a", 48, 49)]));
      Assert.Contains(impossible.Conflicts, c => c is { Reason: "fixedTargetOutsideRegister", VoiceId: "a", EventId: "a2" });
   }

   /// <summary>Ranks the two best assignments against independent exhaustive enumeration, including crossings and doublings.</summary>
   [Theory]
   [InlineData(55, 60, 64, 57, 65, 72)]
   [InlineData(55, 67, 64, 60, 72, 67)]
   [InlineData(60, 67, 72, 62, 69, 74)]
   public void SearchMatchesIndependentFiniteOracle(int a, int b, int c, int x, int y, int z)
   {
      int[] from = [a, b, c], target = [x, y, z];
      var doc = Document();
      doc = doc with { Notes = [
         new("b1", "low-part", 0, 480, a, 80), new("b2", "low-part", 480, 480, x, 80),
         new("m1", "mid-part", 0, 480, b, 80), new("m2", "mid-part", 480, 480, y, 80),
         new("u1", "high-part", 0, 480, c, 80), new("u2", "high-part", 480, 480, z, 80)] };
      var report = VoiceLeading.Compare(doc, new(0, 480, "contrapuntal", Registers: [.. doc.Voices.Select(v => new VoiceRegister(v.Id, 53, 76))]));
      int[] classes = [.. target.Select(n => n % 12).Order()];
      var costs = new List<long>();
      for (int i = 53; i <= 76; i++)
         for (int j = 53; j <= 76; j++)
            for (int k = 53; k <= 76; k++)
            {
               int[] pitches = [i, j, k];
               if (!pitches.Select(n => n % 12).Order().SequenceEqual(classes)) continue;
               int cost = 0;
               for (int v = 0; v < 3; v++)
               {
                  int movement = pitches[v] - from[v];
                  if (movement != 0) cost += Math.Abs(movement) + 2;
                  for (int w = 0; w < v; w++)
                  {
                     int start = from[v] - from[w], end = pitches[v] - pitches[w];
                     if (start * end < 0) cost += 6;
                     else if (movement * (pitches[w] - from[w]) > 0 && Math.Abs(start) % 12 == 7 && Math.Abs(end) % 12 == 7) cost += 12;
                  }
               }
               costs.Add(cost);
            }
      Assert.True(report.Search!.Complete);
      Assert.Equal(costs.Order().Take(2), report.Alternatives.Select(v => v.Cost.Total));
      Assert.All(report.Alternatives, option => Assert.Equal(classes, option.Lines.Select(l => l.To.Pitch % 12).Order()));
   }

   /// <summary>Honors half-open releases and distinguishes silence, unmatched identities, invalid input and hard constraints.</summary>
   [Fact]
   public void FailsExplicitlyOnUnmatchedOrInvalidRequests()
   {
      var doc = Document();
      Assert.Equal("insufficientEvidence", VoiceLeading.Compare(doc, new(960, 961, "contrapuntal")).Status);
      var exits = VoiceLeading.Compare(doc, new(479, 960, "contrapuntal"));
      Assert.Null(exits.Written);
      Assert.All(exits.Unresolved, u => Assert.Equal("entryOrExit", u.Reason));
      Assert.Throws<ArgumentException>(() => VoiceLeading.Compare(doc, new(480, 480, "contrapuntal")));
      Assert.Throws<ArgumentException>(() => VoiceLeading.Compare(doc, new(0, 480, "unknown")));
      Assert.Throws<ArgumentException>(() => VoiceLeading.Compare(doc, new(0, 480, "contrapuntal", "absent")));
      Assert.Throws<ArgumentException>(() => VoiceLeading.Compare(doc, Request() with { Registers = [new("upper", 90, 80)] }));
      Assert.Throws<ArgumentException>(() => VoiceLeading.Compare(doc, Request() with { Registers = [new("upper", 0, 127), new("upper", 0, 127)] }));
      var conflict = VoiceLeading.Compare(doc, Request() with { Registers = [new("upper", 77, 80)] });
      Assert.Contains(conflict.Conflicts, c => c is { Reason: "sourceOutsideRegister", EventId: "high-e" });
      Assert.Equal("incompatible", VoiceLeading.Compare(doc, Request() with { LockedBassVoiceId = "upper" }).Status);
   }
}
