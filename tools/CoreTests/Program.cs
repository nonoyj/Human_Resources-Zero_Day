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

        if (args.Length > 0 && int.TryParse(args[0], out int seeds))
            return Soak(seeds);

        Console.WriteLine("HR//0D core test run");
        Console.WriteLine("====================");

        int failed = 0;
        var lines = new List<string>();
        lines.AddRange(GeneratorInvariantTests.RunAll());
        lines.AddRange(GameDataTests.RunAll());        // art -> Unity data bridge
        lines.AddRange(InteractionTests.RunAll());     // desk -> evidence -> stamp loop
        lines.AddRange(InputPathTests.RunAll());       // v130.40: the pointer needs no camera
        lines.AddRange(MonitorScreenTests.RunAll());   // the CRT glass is a real character grid
        lines.AddRange(MonitorScreenRasterTests.RunAll()); // glyph atlas -> pixels, clipped and tinted
        lines.AddRange(LetterViewTests.RunAll());      // paperwork: wrap, paginate, flag scoring
        lines.AddRange(HelpPageTests.Run());           // v130.28: the help page draws, fits, and has a way out
        lines.AddRange(InboxGlassTests.Run());        // v130.51, A07: the day's mail on the CRT, and the switch
        lines.AddRange(MailScreenTests.Run());         // v130.54, A32: the mail reads as a mail client
        lines.AddRange(InboxRuleGates.Run());          // v130.50, A07: selection, fairness, and the prices
        lines.AddRange(InboxLoaderTests.Run());        // v130.50, A07: the fifteen files, and the mirror
        lines.AddRange(PageTests.Run());               // v130.32: the WHOLE FRAME, and the router's own press path
        lines.AddRange(ScreenMetricsTests.RunAll());   // one source of truth for the glass grid
        lines.AddRange(PaperworkTests.RunAll());       // slow-clock ruling, one-read ruling, letter generation
        lines.AddRange(ManifestBridgeTests.RunAll());  // json -> Unity: serializable, frame names, rects
        lines.AddRange(RepoShapeTests.RunAll());       // v130.41: asmdef vs code, and every asset has a .meta
        lines.AddRange(DaylightTests.RunAll());        // day -> dusk -> night, from the shift clock
        lines.AddRange(InteractionTests.RunAll());     // hotspots, evidence ledger, tool budget
        lines.AddRange(SweepTests.RunAll());           // after-hours sweep: one trace per wrong hire
        lines.AddRange(PuzzleTests.RunAll());          // v130.69: 6-10 puzzles a day, and their glossary
        lines.AddRange(SweepScriptTests.RunAll());     // ...and the pages it is read on
        lines.AddRange(PageTransformTests.RunAll());   // drawn where we think it is drawn
        lines.AddRange(TextLayoutTests.RunAll());      // ...and saying what we think it says
        lines.AddRange(HotspotReachTests.RunAll());    // can the player actually touch what they see?
        lines.AddRange(CornerPlateTests.RunAll());     // v130.47: the corner plates, pressed like a hand
        lines.AddRange(PagePadTests.RunAll());        // v130.48: the pads INSIDE an open page
        lines.AddRange(SaveResumeTests.RunAll());      // save -> quit -> relaunch lands on the same desk
        lines.AddRange(ArcTests.RunAll());             // day 1 -> day 5 -> an ending, end to end
        lines.AddRange(ContainTests.RunAll());         // v130.16: the third verdict, and the pool it shrinks
        lines.AddRange(IncidentTests.RunAll());        // v130.17: the night the building fought back
        lines.AddRange(NightCardTests.RunAll());       // v130.18: the night on screen, and BUG-093's fix
        lines.AddRange(IntroTests.RunAll());
        lines.AddRange(LightingTests.RunAll());        // lamps, tubes, shadows, two-tap: the light rules           // the intro slot: BE2's script, our frame
        lines.AddRange(AudioTests.RunAll());           // the mix: what the game sounds like, as numbers
        lines.AddRange(SecurityTests.RunAll());        // the company's one number, and its four alerts
        lines.AddRange(MenuTests.RunAll());            // the front door, and the consent it has to ask for
        lines.AddRange(HudTests.RunAll());       // the HUD as objects: geometry, states, hits
        lines.AddRange(DeskReadTests.RunAll());  // v130.25: the readings' budget and the pointer's manners
        lines.AddRange(LightRigTests.RunAll()); // v130: several lights, stepped light, cast shadows
        foreach (var line in lines)
        {
            Console.WriteLine(line);
            if (line.StartsWith("FAIL")) failed++;
        }

        Console.WriteLine();
        Console.WriteLine(failed == 0 ? "ALL TESTS PASSED" : failed + " TEST(S) FAILED");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>Soak test: mirrors prototype/generator_sim.py but against the shipping C# code.</summary>
    private static int Soak(int seedCount)
    {
        Console.WriteLine("Soak: " + seedCount + " seeds (5 days each = " + (seedCount * 23) + " applicants)");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int violations = 0, synthetics = 0, humans = 0;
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
                    if (a.IsSynthetic)
                    {
                        synthetics++;
                        int n = a.tellsPresent.Count;
                        syntheticTells[n] = syntheticTells.TryGetValue(n, out int cur) ? cur + 1 : 1;
                    }
                    else humans++;
                }
        }
        sw.Stop();

        Console.WriteLine("applicants        : " + (synthetics + humans));
        Console.WriteLine("synthetic / human : " + synthetics + " / " + humans +
                          "  (" + Math.Round(100.0 * synthetics / (synthetics + humans), 1) + "% synthetic)");
        Console.Write("tells per synthetic: ");
        foreach (var kv in syntheticTells) Console.Write("[" + kv.Key + "]->" + kv.Value + " ");
        Console.WriteLine();
        Console.WriteLine("invariant violations: " + violations + (firstViolation == null ? "" : "  first: " + firstViolation));
        Console.WriteLine("ms per run          : " + Math.Round(sw.Elapsed.TotalMilliseconds / seedCount, 2));
        return violations == 0 ? 0 : 1;
    }
}
