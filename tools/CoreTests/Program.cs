// HR//0D -- Headless test runner for the pure-C# core.
// Compiles the SAME source files Unity uses (../unity/Assets/Scripts/Core/**) and runs the same tests
// Unity's Test Runner runs. This is how the core is verified without opening Unity.
//
//   dotnet run --project tools/CoreTests            (all tests)
//   dotnet run --project tools/CoreTests -- 2000    (generate 2000 seeds and report violations)
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Tests;
using HRZeroDay.Core.Tests;   // v130.50: InboxRuleGates lives here and everywhere else is HRZeroDay.Tests

internal static class Program
{
    private static int Main(string[] args)
    {

        // RENDER THE WALK THROUGH THE GAME'S OWN PAINTERS (v130.72). Not a gate: a tool, so the answer to
        // "what does the walk look like" is a file the painter produced rather than a drawing of my belief.
        if (args.Length > 0 && args[0] == "--dump-walk")
            return DumpWalk.Run(args);
        if (args.Length > 0 && args[0] == "--dump-role-skill-page")
            return RoleSkillTests.DumpPage(args);

        if (args.Length > 0 && int.TryParse(args[0], out int seeds))
            return Soak(seeds);

        Console.WriteLine("HR//0D core test run");
        Console.WriteLine("====================");

        int failed = 0;
        var lines = new List<string>();
        // ONE FAILING SUITE MUST NOT HIDE THE OTHER 400 GATES (v130.70). Every gate used to be called bare, so a
        // `throw` in any one of them ended the run -- a real gate that catches a real fault printed a stack trace
        // and NOTHING else, which answers "something is wrong" and not "and here is everything else that is fine".
        // A suite that throws now reports itself as one FAIL line and the run continues. The exit code is
        // unchanged: any FAIL is still a failed run.
        Run(lines, ref failed, () => GeneratorInvariantTests.RunAll());
        Run(lines, ref failed, () => DemoModeTests.RunAll());
        Run(lines, ref failed, () => GameDataTests.RunAll());
        Run(lines, ref failed, () => InteractionTests.RunAll());
        Run(lines, ref failed, () => InputPathTests.RunAll());
        Run(lines, ref failed, () => MonitorScreenTests.RunAll());
        Run(lines, ref failed, () => MonitorScreenRasterTests.RunAll());
        Run(lines, ref failed, () => LetterViewTests.RunAll());
        Run(lines, ref failed, () => HelpPageTests.Run());
        Run(lines, ref failed, () => InboxGlassTests.Run());
        Run(lines, ref failed, () => MailScreenTests.Run());
        Run(lines, ref failed, () => InboxRuleGates.Run());
        Run(lines, ref failed, () => InboxLoaderTests.Run());
        Run(lines, ref failed, () => PageTests.Run());
        Run(lines, ref failed, () => ScreenMetricsTests.RunAll());
        Run(lines, ref failed, () => PaperworkTests.RunAll());
        Run(lines, ref failed, () => ManifestBridgeTests.RunAll());
        Run(lines, ref failed, () => RepoShapeTests.RunAll());
        Run(lines, ref failed, () => DaylightTests.RunAll());
        Run(lines, ref failed, () => DecisionReceiptTests.RunAll());
        Run(lines, ref failed, () => InteractionTests.RunAll());
        Run(lines, ref failed, () => SweepTests.RunAll());
        Run(lines, ref failed, () => PuzzleTests.RunAll());
        Run(lines, ref failed, () => SideWorkTests.RunAll());
        Run(lines, ref failed, () => WalkTests.RunAll());
        Run(lines, ref failed, () => SweepScriptTests.RunAll());
        Run(lines, ref failed, () => PageTransformTests.RunAll());
        Run(lines, ref failed, () => TextLayoutTests.RunAll());
        Run(lines, ref failed, () => HotspotReachTests.RunAll());
        Run(lines, ref failed, () => CornerPlateTests.RunAll());
        Run(lines, ref failed, () => PagePadTests.RunAll());
        Run(lines, ref failed, () => SaveResumeTests.RunAll());
        Run(lines, ref failed, () => ArcTests.RunAll());
        Run(lines, ref failed, () => PacingTests.RunAll());
        Run(lines, ref failed, () => PacingStep5Tests.RunAll());
        Run(lines, ref failed, () => ContainTests.RunAll());
        Run(lines, ref failed, () => IncidentTests.RunAll());
        Run(lines, ref failed, () => NightCardTests.RunAll());
        Run(lines, ref failed, () => IntroTests.RunAll());
        Run(lines, ref failed, () => EndingContentTests.RunAll());
        Run(lines, ref failed, () => LightingTests.RunAll());
        Run(lines, ref failed, () => AudioTests.RunAll());
        Run(lines, ref failed, () => SecurityTests.RunAll());
        Run(lines, ref failed, () => IdentityInvestigationTests.RunAll());
        Run(lines, ref failed, () => MenuTests.RunAll());
        Run(lines, ref failed, () => TutorialRulesTests.RunAll());
        Run(lines, ref failed, () => HudTests.RunAll());
        Run(lines, ref failed, () => ClipboardTests.RunAll());
        Run(lines, ref failed, () => LinkTellTests.RunAll());
        Run(lines, ref failed, () => StaffTests.RunAll());
        Run(lines, ref failed, () => MonitorRoutingTests.RunAll());
        Run(lines, ref failed, () => RoleSkillTests.RunAll());
        Run(lines, ref failed, () => DeskReadTests.RunAll());
        Run(lines, ref failed, () => ControlAffordanceTests.RunAll());
        Run(lines, ref failed, () => ApplicantInterviewTests.RunAll());
        Run(lines, ref failed, () => LightRigTests.RunAll());

        foreach (var line in lines)
        {
            Console.WriteLine(line);
            if (line.StartsWith("FAIL")) failed++;
        }

        Console.WriteLine();
        Console.WriteLine(failed == 0 ? "ALL TESTS PASSED" : failed + " TEST(S) FAILED");
        return failed == 0 ? 0 : 1;
    }


    /// <summary>
    /// Run ONE suite, and turn a thrown exception into a single FAIL line (v130.70). Deliberate: a gate that throws
    /// has already proved something is wrong; what it must not also do is silence the rest of the run. The message
    /// keeps the gate's own words and its location, so it is still diagnosable.
    /// </summary>
    private static void Run(List<string> lines, ref int failed, Func<IEnumerable<string>> suite)
    {
        try
        {
            lines.AddRange(suite());   // AddRange takes any IEnumerable, which is what both RunAll shapes return
        }
        catch (Exception e)
        {
            lines.Add("FAIL  a gate threw instead of answering: " + e.Message);
            lines.Add("FAIL      at " + FirstFrame(e));
            failed++;
        }
    }

    private static string FirstFrame(Exception e)
    {
        var t = e.StackTrace;
        if (string.IsNullOrEmpty(t)) return "(no stack)";
        var line = t.Split('\n')[0].Trim();
        return line;
    }

    /// <summary>Soak test: mirrors prototype/generator_sim.py but against the shipping C# code.</summary>
    private static int Soak(int seedCount)
    {
        Console.WriteLine("Soak: " + seedCount + " seeds (5 days each = " + (seedCount * 75) + " applicants)");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int violations = 0, synthetics = 0, humanBait = 0, ordinaryHumans = 0;
        var syntheticTells = new Dictionary<int, int>();
        string firstViolation = null;

        for (int seed = 1; seed <= seedCount; seed++)
        {
            var c = new ShiftController(seed);
            var v = c.Validate();
            if (v.Count > 0)
            {
                violations += v.Count;
                if (firstViolation == null) firstViolation = "seed " + seed + ": " + v[0];
            }
            foreach (var day in c.AllDays.Keys)
                foreach (var a in c.AllDays[day])
                {
                    if (a.Archetype == Archetype.SyntheticPolished || a.Archetype == Archetype.SyntheticCloned ||
                        a.Archetype == Archetype.SyntheticCollusion)
                    {
                        synthetics++;
                        int n = a.tellsPresent.Count;
                        syntheticTells[n] = syntheticTells.TryGetValue(n, out int cur) ? cur + 1 : 1;
                    }
                    else if (a.Archetype == Archetype.HumanBait) humanBait++;
                    else ordinaryHumans++;
                }
        }
        sw.Stop();

        int applicants = synthetics + humanBait + ordinaryHumans;
        Console.WriteLine("applicants                 : " + applicants);
        Console.WriteLine("AI / HumanBait / ordinary  : " + synthetics + " / " + humanBait + " / " + ordinaryHumans +
                          "  (" + Math.Round(100.0 * synthetics / applicants, 1) + "% AI)");
        Console.Write("tells per synthetic: ");
        foreach (var kv in syntheticTells) Console.Write("[" + kv.Key + "]->" + kv.Value + " ");
        Console.WriteLine();
        Console.WriteLine("invariant violations: " + violations + (firstViolation == null ? "" : "  first: " + firstViolation));
        Console.WriteLine("ms per run          : " + Math.Round(sw.Elapsed.TotalMilliseconds / seedCount, 2));
        return violations == 0 ? 0 : 1;
    }
}
