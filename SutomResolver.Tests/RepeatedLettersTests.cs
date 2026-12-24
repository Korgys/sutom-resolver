using SutomResolver.solver;

namespace SutomResolver.Tests;

[TestClass]
public class RepeatedLettersTests
{
    // ---------------------------------------------------------------------
    // GetResultFromGuess
    // ---------------------------------------------------------------------

    [TestMethod]
    public void GetResultFromGuess_ShouldMarkOnlyFirstCopyMisplaced_WhenGuessHasLetterTwiceAndTargetOnce()
    {
        Assert.AreEqual("+____", SutomHelper.GetResultFromGuess("AAXYZ", "BCDEA"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldNotMarkExtraCopyMisplaced_WhenTheOnlyOccurrenceIsAlreadyExact()
    {
        Assert.AreEqual("_A___", SutomHelper.GetResultFromGuess("AAXYZ", "BADEF"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldGiveExactMatchPriority_OverEarlierMisplacedCopy()
    {
        // The exact match at the end consumes the single A, so the earlier A gets nothing.
        Assert.AreEqual("____A", SutomHelper.GetResultFromGuess("AXYZA", "BCDEA"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldMarkSingleCopyMisplaced_WhenTargetHasLetterTwice()
    {
        Assert.AreEqual("+____", SutomHelper.GetResultFromGuess("AXYZW", "BAACD"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldMarkBothCopiesMisplaced_WhenTargetHasLetterTwiceElsewhere()
    {
        Assert.AreEqual("++___", SutomHelper.GetResultFromGuess("AABCD", "EFGAA"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldMixExactAndMisplaced_WhenGuessHasThreeCopiesAndTargetTwo()
    {
        Assert.AreEqual("A+___", SutomHelper.GetResultFromGuess("AAAXY", "ABCAD"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldMarkExtraCopyAbsent_WhenAllTargetOccurrencesAreExact()
    {
        Assert.AreEqual("A_A__", SutomHelper.GetResultFromGuess("AXAXA", "ABACD"));
    }

    [TestMethod]
    public void GetResultFromGuess_ShouldReturnTheWord_WhenGuessEqualsTargetWithRepeatedLetters()
    {
        Assert.AreEqual("AABBA", SutomHelper.GetResultFromGuess("AABBA", "AABBA"));
    }

    // ---------------------------------------------------------------------
    // Candidate filtering with constraints
    // ---------------------------------------------------------------------

    [TestMethod]
    public void Filter_ShouldAllowExactlyOneOccurrence_WhenLetterGuessedTwiceButPresentOnce()
    {
        var remaining = Filter(
            ["BACDE", "CABDE", "BAADE", "AACDE", "BAXDE"],
            ("AAXYZ", "BACDE"));

        CollectionAssert.AreEquivalent(new[] { "BACDE", "CABDE" }, remaining);
    }

    [TestMethod]
    public void Filter_ShouldKeepCandidatesWithOneOrMoreCopies_WhenLetterGuessedOnceButPresentMultipleTimes()
    {
        // A single misplaced A only proves "at least one A"; it does not cap the count.
        var remaining = Filter(
            ["BAACD", "BACDE", "ABCDE", "BCDEF", "BAXCD"],
            ("AXYZW", "BAACD"));

        CollectionAssert.AreEquivalent(new[] { "BAACD", "BACDE" }, remaining);
    }

    [TestMethod]
    public void Filter_ShouldRequireAtLeastTwoCopiesAwayFromGuessedSlots_WhenRepeatedLetterIsMisplacedTwice()
    {
        var remaining = Filter(
            ["EFGAA", "EFAGA", "EFAAA", "EAFAG", "EFGHA", "BFGAA"],
            ("AABCD", "EFGAA"));

        CollectionAssert.AreEquivalent(new[] { "EFGAA", "EFAGA", "EFAAA" }, remaining);
    }

    [TestMethod]
    public void Filter_ShouldCapCountAtExactMatches_WhenRepeatedExactMatchesAreMixedWithAbsentCopy()
    {
        // Two green A + one gray A means the word has exactly two A.
        var remaining = Filter(
            ["ABACD", "AEAFG", "ABAAD", "ABACA", "AXACD", "BBACD"],
            ("AXAXA", "ABACD"));

        CollectionAssert.AreEquivalent(new[] { "ABACD", "AEAFG" }, remaining);
    }

    [TestMethod]
    public void Filter_ShouldCombineConstraints_AcrossSuccessiveGuessesWithRepeatedLetters()
    {
        var remaining = Filter(
            ["BAACD", "BACAD", "BADCA", "BACDE", "BAADC"],
            ("AXYZW", "BAACD"),
            ("BACDE", "BAACD"));

        CollectionAssert.AreEquivalent(new[] { "BAACD", "BADCA" }, remaining);
    }

    [TestMethod]
    [DataRow("AAXYZ", "BACDE")]
    [DataRow("AXYZW", "BAACD")]
    [DataRow("AABCD", "EFGAA")]
    [DataRow("AXAXA", "ABACD")]
    [DataRow("AAAXY", "ABAAD")]
    [DataRow("AXYZA", "BCDEA")]
    public void Filter_ShouldKeepExactlyTheCandidatesThatWouldProduceTheSameFeedback(string guess, string target)
    {
        var expected = RepeatedLetterCorpus
            .Where(word => SutomHelper.GetResultFromGuess(guess, word) == SutomHelper.GetResultFromGuess(guess, target))
            .ToList();

        var remaining = Filter(RepeatedLetterCorpus, (guess, target));

        CollectionAssert.AreEquivalent(expected, remaining);
        CollectionAssert.Contains(remaining, target);
    }

    // ---------------------------------------------------------------------
    // End-to-end solver regressions
    // ---------------------------------------------------------------------

    [TestMethod]
    [DataRow("V1", "AABCD")]
    [DataRow("V1", "BAAAC")]
    [DataRow("V1", "EFGAA")]
    [DataRow("V2", "ABACD")]
    [DataRow("V2", "CABBA")]
    [DataRow("V2", "AAAAB")]
    [DataRow("V3", "BAACD")]
    [DataRow("V3", "ABACA")]
    [DataRow("V3", "BCDEA")]
    public void Solver_ShouldFindTargetWithRepeatedLetters_WithoutEverDiscardingIt(string version, string target)
    {
        ISolver solver = version switch
        {
            "V1" => new SutomResolver.solver.v1.Solver(),
            "V2" => new SutomResolver.solver.v2.Solver(),
            _ => new SutomResolver.solver.v3.Solver()
        };
        solver.Initialize("_____");
        SetCandidates(solver, new List<string>(RepeatedLetterCorpus));

        var solved = false;
        for (int turn = 0; turn < 6 && !solved; turn++)
        {
            var guess = solver.GetNextGuess();
            var result = SutomHelper.GetResultFromGuess(guess, target);

            if (guess == target)
            {
                solved = true;
                break;
            }

            solver.ProcessResponse(guess, result);
            CollectionAssert.Contains(solver.CandidatesWords, target, $"Target discarded after guess {guess} ({result}).");
        }

        Assert.IsTrue(solved, $"{version} did not find {target} within 6 turns.");
    }

    [TestMethod]
    public void V1Solver_ProcessResponse_ShouldLeaveExpectedCandidates_AfterRepeatedLetterFeedback()
    {
        var solver = new SutomResolver.solver.v1.Solver();
        solver.Initialize("_____");
        solver.CandidatesWords = new List<string>(RepeatedLetterCorpus);

        solver.ProcessResponse("AXAXA", SutomHelper.GetResultFromGuess("AXAXA", "ABACD"));

        var expected = RepeatedLetterCorpus
            .Where(word => word != "AXAXA" && word[0] == 'A' && word[2] == 'A' && word.Count(c => c == 'A') == 2 && !word.Contains('X'))
            .ToList();
        CollectionAssert.AreEquivalent(expected, solver.CandidatesWords);
    }

    [TestMethod]
    public void V2Solver_ProcessResponse_ShouldNarrowToSameSet_AsV3Solver_ForSameRepeatedLetterFeedback()
    {
        var v2 = new SutomResolver.solver.v2.Solver();
        var v3 = new SutomResolver.solver.v3.Solver();
        v2.Initialize("_____");
        v3.Initialize("_____");
        v2.CandidatesWords = new List<string>(RepeatedLetterCorpus);
        v3.CandidatesWords = new List<string>(RepeatedLetterCorpus);

        foreach (var guess in new[] { "AABCD", "EFAGA" })
        {
            var result = SutomHelper.GetResultFromGuess(guess, "EFGAA");
            v2.ProcessResponse(guess, result);
            v3.ProcessResponse(guess, result);
        }

        CollectionAssert.AreEquivalent(v2.CandidatesWords, v3.CandidatesWords);
        CollectionAssert.AreEquivalent(new[] { "EFGAA" }, v3.CandidatesWords);
    }

    // ---------------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------------

    private static readonly IReadOnlyList<string> RepeatedLetterCorpus =
    [
        "ABCDE", "AABCD", "ABACA", "BAAAC", "CABBA", "AAAAB",
        "ABACD", "AEAFG", "ABAAD", "BAACD", "BACDE", "EFGAA",
        "EFAGA", "EFAAA", "BCDEA", "BADCA", "AXAXA", "BBBBB"
    ];

    private static List<string> Filter(IEnumerable<string> candidates, params (string Guess, string Target)[] rounds)
    {
        var length = rounds[0].Guess.Length;
        var constraints = SutomConstraints.CreateEmpty(length);

        foreach (var (guess, target) in rounds)
        {
            var result = SutomHelper.GetResultFromGuess(guess, target);
            constraints = constraints.Merge(SutomConstraints.FromGuessAndResult(guess, result));
        }

        return candidates.Where(constraints.Matches).ToList();
    }

    private static void SetCandidates(ISolver solver, List<string> candidates)
    {
        switch (solver)
        {
            case SutomResolver.solver.v1.Solver v1: v1.CandidatesWords = candidates; break;
            case SutomResolver.solver.v2.Solver v2: v2.CandidatesWords = candidates; break;
            case SutomResolver.solver.v3.Solver v3: v3.CandidatesWords = candidates; break;
        }
    }
}
