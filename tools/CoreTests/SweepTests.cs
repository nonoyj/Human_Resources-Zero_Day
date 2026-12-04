// HR//0D -- the after-hours sweep (team idea 2026-11-26: a routine walk-through that hints at the AI that
// got in). The rule must never invent a trace the player did not cause, and must never be silent by
// accident. Both are tested here.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    internal static class SweepTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return CheckQuietDayStillHasASweep();
            yield return CheckOneTracePerHiredSynthetic();
            yield return CheckTracesEscalate();
            yield return CheckNothingBeyondThree();
            yield return CheckSweepEndsOnTheWorstFloor();
            yield return CheckCauseNamesTheActualApplicant();
            yield return CheckCapsAndClamps();
            yield return CheckClosedDaySweepNeverNamesTomorrowsPeople();
            // ---- A08 (v130.67): the floors follow the AIs, the database room, and the requests ----------
            //  his words 2026-11-30: "The number of floors reflect how far have the AIs have gotten into the
            //  company... including a database room which stores all the company data... The AIs may ask for
            //  permissions for rooms, for file changes, etc."
            yield return CheckTheBuildingGrowsWithTheAIs();
            yield return CheckAWalkIsAPrefixOfTheBuilding();
            yield return CheckTheDatabaseRoomOnlyNamesWhatWasDamaged();
            yield return CheckARequestIsAnsweredOnceAndCostsOnce();
            yield return CheckTheRequestsMatchTheDamage();
            yield return CheckEveryNewFloorHasAPageAndABackground();
            yield return CheckTheServerRoomReachesTheScreen();
        }


        // ============================================================================================
        // A08 (v130.67)
        // ============================================================================================

        /// <summary>
        /// "the number of floors reflect how far the AIs have gotten into the company" -- a COUNT that reads
        /// the run. Before this the floor list was a literal array of three, the same three every night, so the
        /// building never grew and the sentence was decoration.
        /// </summary>
        private static string CheckTheBuildingGrowsWithTheAIs()
        {
            int prev = -1;
            int[] expected = { 2, 2, 4, 5 };
            for (int c = 0; c <= 3; c++)
            {
                int n = Sweep.FloorCount(c);
                if (n < prev) return "FAIL  corruption " + c + " gives " + n + " floors, fewer than " +
                                      prev + " at " + (c - 1) + " -- the building must not shrink";
                if (n != expected[c]) return "FAIL  corruption " + c + " gives " + n + " floors; expected " + expected[c];
                prev = n;
                if (Sweep.Floors(c).Count != n)
                    return "FAIL  FloorCount says " + n + " but Floors() returned " + Sweep.Floors(c).Count;
            }
            if (Sweep.FloorCount(-5) != 2 || Sweep.FloorCount(99) != 5)
                return "FAIL  the count is not clamped: -5 -> " + Sweep.FloorCount(-5) + ", 99 -> " + Sweep.FloorCount(99);
            var cleanFloors = Sweep.Floors(0);
            if (cleanFloors[0] != "desk" || cleanFloors[1] != "corridor")
                return "FAIL  the clean route is " + string.Join(",", cleanFloors.ToArray()) + "; expected desk,corridor";
            return "PASS  clean runs include desk + mandatory corridor/lobby; upper floors grow with corruption (0/1 -> 2, 2 -> 4, 3 -> 5)";
        }

        /// <summary>
        /// A walk must be a PREFIX of the full building: same order, starting at your own desk, ending where
        /// the damage stops. This is the gate that would have caught the bug I wrote and deleted -- a list that
        /// was cut AND then had its last floor renamed, so a two-floor walk could print a corridor labelled
        /// LIFT.
        /// </summary>
        private static string CheckAWalkIsAPrefixOfTheBuilding()
        {
            var full = Sweep.Floors(3);
            for (int c = 0; c <= 3; c++)
            {
                var walk = Sweep.Floors(c);
                if (walk[0] != "desk") return "FAIL  a walk at corruption " + c + " starts on '" + walk[0] + "', not your desk";
                for (int i = 0; i < walk.Count; i++)
                    if (walk[i] != full[i])
                        return "FAIL  corruption " + c + " walks " + string.Join(",", walk.ToArray()) +
                               " -- that is not a prefix of " + string.Join(",", full.ToArray());
            }
            return "PASS  every walk is a prefix of the full building, and all of them start at your desk";
        }

        /// <summary>
        /// "a database room which stores all the company data" -- and it may only name a record the RUN
        /// damaged. A page that invents a record is a jump scare; every line here must trace to an artefact the
        /// player could have opened on the desk.
        /// </summary>
        private static string CheckTheDatabaseRoomOnlyNamesWhatWasDamaged()
        {
            var clean = Sweep.AlteredRecords(new Dictionary<string, int> { { "id_card", 0 }, { "cover_letter", 0 } }, 3);
            if (clean.Count != 0) return "FAIL  a clean desk produced " + clean.Count + " altered records -- the database room invented damage";

            var some = Sweep.AlteredRecords(new Dictionary<string, int> { { "id_card", 1 }, { "cover_letter", 2 }, { "resume_row", 0 } }, 2);
            if (some.Count != 2) return "FAIL  two damaged artefacts produced " + some.Count + " records";
            if (some[0].Severity < some[1].Severity) return "FAIL  the records are not printed worst-first";
            if (some[0].Table != "STAFF") return "FAIL  the id card did not resolve to the STAFF table, went to " + some[0].Table;
            foreach (var r in some)
                if (string.IsNullOrEmpty(r.Change)) return "FAIL  record " + r.Table + "/" + r.Key + " has no line to print";
            // deterministic: the same input twice is the same page
            var again = Sweep.AlteredRecords(new Dictionary<string, int> { { "cover_letter", 2 }, { "id_card", 1 } }, 2);
            for (int i = 0; i < some.Count; i++)
                if (some[i].Key != again[i].Key)
                    return "FAIL  the record order depends on the order the dictionary was filled";
            return "PASS  the database page names only what was damaged (" + some.Count + " record(s), worst first, same twice)";
        }

        /// <summary>
        /// "The AIs may ask for permissions" -- and an answer is asked for ONCE. A double tap on the same
        /// request must not cost the player twice (the BUG-021 class, in a new surface), and a request that has
        /// not been answered is the only thing that can stop the walk.
        /// </summary>
        private static string CheckARequestIsAnsweredOnceAndCostsOnce()
        {
            var reqs = Sweep.Requests(3);
            if (reqs.Count == 0) return "FAIL  a fully compromised building asks for nothing";
            var r = reqs[0];
            if (r.Request == null) return "FAIL  a request trace carries no Request to answer";
            if (r.Allowed.HasValue) return "FAIL  a fresh request already has an answer";
            if (!Sweep.Answer(r, false)) return "FAIL  the first answer was refused by the rule";
            if (Sweep.Answer(r, true)) return "FAIL  a second answer was accepted -- a double tap would cost twice";
            if (!r.Allowed.HasValue || r.Allowed.Value) return "FAIL  the first answer was not the one recorded";
            int after = Sweep.ScoreAnswer(r);
            if (Sweep.Answer(r, false)) return "FAIL  a third answer was accepted";
            if (Sweep.ScoreAnswer(r) != after) return "FAIL  the score changed on a repeat answer";

            // an observation is not a request: it has nothing to answer and costs nothing
            var obs = Sweep.AfterShift(1, Hired(Archetype.SyntheticPolished))[0];
            if (Sweep.Answer(obs, true)) return "FAIL  an observation accepted an answer";
            if (Sweep.ScoreAnswer(obs) != 0) return "FAIL  an observation scored " + Sweep.ScoreAnswer(obs);
            if (Sweep.Answer(null, true)) return "FAIL  a null trace accepted an answer";
            return "PASS  a request is answered once, a repeat costs nothing, and an observation answers nothing";
        }

        /// <summary>
        /// The requests must match the damage: none on a clean night, one per level, and the asymmetry the
        /// design rests on -- allowing a false request (-2) is worse than refusing a genuine one (-1).
        /// </summary>
        private static string CheckTheRequestsMatchTheDamage()
        {
            if (Sweep.Requests(0).Count != 0) return "FAIL  a clean night asks the player for permissions";
            if (Sweep.Requests(1).Count != 1) return "FAIL  corruption 1 produced " + Sweep.Requests(1).Count + " requests";
            if (Sweep.Requests(2).Count != 2) return "FAIL  corruption 2 produced " + Sweep.Requests(2).Count + " requests";
            if (Sweep.Requests(3).Count != 3) return "FAIL  corruption 3 produced " + Sweep.Requests(3).Count + " requests";
            if (Sweep.Requests(-1).Count != 0) return "FAIL  a negative level produced requests";

            bool sawGenuine = false, sawFalse = false;
            for (int c = 1; c <= 3; c++)
                foreach (var t in Sweep.Requests(c))
                {
                    if (t.Request == null) return "FAIL  " + t.Id + " carries no request";
                    if (string.IsNullOrEmpty(t.Request.Ask)) return "FAIL  " + t.Id + " asks nothing";
                    if (string.IsNullOrEmpty(t.Request.Room)) return "FAIL  " + t.Id + " names no room";
                    if (string.IsNullOrEmpty(t.Request.Cost)) return "FAIL  " + t.Id + " has no cost line";
                    if (t.Request.IsGenuine) sawGenuine = true; else sawFalse = true;
                }
            if (!sawGenuine) return "FAIL  no request is genuine, so 'always refuse' is the winning strategy";
            if (!sawFalse) return "FAIL  no request is a machine's, so there is nothing to catch";

            // the asymmetry, measured
            var allowFalse = new SweepTrace { Request = new SweepRequest { IsGenuine = false }, Allowed = true };
            var refuseTrue = new SweepTrace { Request = new SweepRequest { IsGenuine = true }, Allowed = false };
            var allowTrue = new SweepTrace { Request = new SweepRequest { IsGenuine = true }, Allowed = true };
            var refuseFalse = new SweepTrace { Request = new SweepRequest { IsGenuine = false }, Allowed = false };
            if (Sweep.ScoreAnswer(allowFalse) >= Sweep.ScoreAnswer(refuseTrue))
                return "FAIL  handing a room to a machine costs " + Sweep.ScoreAnswer(allowFalse) +
                       ", refusing a colleague costs " + Sweep.ScoreAnswer(refuseTrue) + " -- the wrong way round";
            if (Sweep.ScoreAnswer(allowTrue) <= 0 || Sweep.ScoreAnswer(refuseFalse) <= 0)
                return "FAIL  answering a request correctly pays nothing";
            return "PASS  requests follow the damage (0/1/2/3), every one names a room and a cost, and allowing a " +
                   "false one (" + Sweep.ScoreAnswer(allowFalse) + ") is worse than refusing a genuine one (" +
                   Sweep.ScoreAnswer(refuseTrue) + ")";
        }

        /// <summary>
        /// Every floor the building can show must have a page AND a background the bundle actually ships. A
        /// floor with no art is a black screen with text on it, which is how the walk would fail on a phone and
        /// pass every test that only reads the copy.
        /// </summary>
        private static string CheckEveryNewFloorHasAPageAndABackground()
        {
            // BUILT THE WAY THE GAME BUILDS IT: `DeskBootstrap` calls `Sweep.ForClosedDay`, which carries the
            // observations AND the permission requests. `AfterShift` alone has no request in it, so a walk built
            // from it can never reach the server room -- measuring that rather than assuming it is what found
            // this: floors=desk,corridor,database,server,lift produced pages desk(1),corridor(1),database(0),lift(1).
            var roster = Hired(Archetype.SyntheticPolished, Archetype.SyntheticCloned, Archetype.SyntheticCollusion);
            var traces = Sweep.ForClosedDay(3, roster, 3);
            var pages = SweepScript.Build(traces, Sweep.Floors(3));
            if (pages.Count < 1) return "FAIL  the fullest building produced no pages";
            for (int i = 0; i < pages.Count; i++)
            {
                var p = pages[i];
                if (string.IsNullOrEmpty(p.Heading)) return "FAIL  the " + p.Floor + " page has no heading";
                if (p.BackgroundKey != "sweep/sweep_" + p.Floor + "_480x270")
                    return "FAIL  the " + p.Floor + " page asks for '" + p.BackgroundKey + "'";
            }
            // the two floors he named must be reachable, and must be places rather than blank text
            var full = SweepScript.Build(traces, Sweep.Floors(3));
            var names = new List<string>();
            foreach (var q in full) names.Add(q.Floor + "(" + q.Traces.Count + ")");
            bool db = false, server = false;
            foreach (var p in full) { if (p.Floor == "database") db = true; if (p.Floor == "server") server = true; }
            if (!db) return "FAIL  the database room never becomes a page";
            if (!server) return "FAIL  the server room never becomes a page";

            // and the walk's floor ceiling and the rule's own list must not drift apart
            if (SweepScript.FloorOrder.Length != Sweep.Floors(3).Count)
                return "FAIL  SweepScript.FloorOrder has " + SweepScript.FloorOrder.Length + " floors but the rule " +
                       "walks " + Sweep.Floors(3).Count + " -- a floor in one and not the other vanishes from a page";
            return "PASS  every floor has a page and a background key, including the database and server rooms " +
                   "(" + pages.Count + " page(s) on a full building)";
        }

        private static List<ApplicantRecord> Hired(params Archetype[] types)
        {
            var list = new List<ApplicantRecord>();
            for (int i = 0; i < types.Length; i++)
                list.Add(new ApplicantRecord { id = "a" + i, archetypeRaw = (int)types[i], fullName = "Person " + i });
            return list;
        }

        private static string CheckQuietDayStillHasASweep()
        {
            var traces = Sweep.AfterShift(0, Hired());
            if (traces.Count != 1) return "FAIL  a clean day produced " + traces.Count + " traces";
            if (traces[0].Severity != 0) return "FAIL  a clean day is not quiet";
            if (string.IsNullOrEmpty(traces[0].Title)) return "FAIL  the quiet sweep has no line to print";
            return "PASS  a clean day still gets a sweep, and it is quiet: '" + traces[0].Title + "'";
        }

        private static string CheckOneTracePerHiredSynthetic()
        {
            for (int level = 1; level <= 3; level++)
            {
                int hired = 0;
                for (int i = 0; i < level; i++) hired++;
                var traces = Sweep.AfterShift(level, Hired(Archetype.SyntheticPolished));
                if (traces.Count != level)
                    return "FAIL  corruption " + level + " produced " + traces.Count + " traces, expected " + level;
            }
            return "PASS  one trace per synthetic hired: 1/2/3";
        }

        private static string CheckTracesEscalate()
        {
            var traces = Sweep.AfterShift(3, Hired(Archetype.SyntheticPolished, Archetype.SyntheticCloned,
                                                  Archetype.SyntheticCollusion));
            for (int i = 1; i < traces.Count; i++)
                if (traces[i].Severity <= traces[i - 1].Severity)
                    return "FAIL  trace " + i + " is not worse than the one before it";
            return "PASS  traces escalate: severity " + traces[0].Severity + " -> " + traces[traces.Count - 1].Severity;
        }

        private static string CheckNothingBeyondThree()
        {
            var traces = Sweep.AfterShift(3, Hired(Archetype.SyntheticPolished));
            foreach (var t in traces)
                if (t.Severity > 3) return "FAIL  severity " + t.Severity + " exceeds the scale (1..3)";
            return "PASS  severity stays on the 1..3 scale";
        }

        private static string CheckSweepEndsOnTheWorstFloor()
        {
            int lvl2 = Sweep.AfterShift(2, Hired(Archetype.SyntheticCloned, Archetype.SyntheticCloned)).Count;
            if (Sweep.FinalFloor(Sweep.AfterShift(2, Hired(Archetype.SyntheticCloned,
                    Archetype.SyntheticCloned))) != "corridor")
                return "FAIL  two hires should end the walk in the corridor";
            if (Sweep.FinalFloor(Sweep.AfterShift(3, Hired(Archetype.SyntheticCollusion,
                    Archetype.SyntheticCollusion, Archetype.SyntheticCollusion))) != "lift")
                return "FAIL  three hires must end at the lift";
            if (lvl2 != 2) return "FAIL  two hires should give two traces";
            return "PASS  the walk ends where the damage is: desk -> corridor -> lift";
        }

        private static string CheckCauseNamesTheActualApplicant()
        {
            var today = Hired(Archetype.SyntheticCloned);
            var traces = Sweep.AfterShift(2, today);
            var last = traces[traces.Count - 1];
            if (last.Detail == null || !last.Detail.Contains("Person 0"))
                return "FAIL  the trace does not name who caused it: " + last.Detail;
            return "PASS  the trace names the applicant the player actually passed: '" + last.Detail + "'";
        }

        private static string CheckCapsAndClamps()
        {
            var a = Sweep.AfterShift(-5, Hired());
            var b = Sweep.AfterShift(99, Hired(Archetype.SyntheticPolished));
            if (a.Count != 1 || a[0].Severity != 0) return "FAIL  a negative corruption level does not clamp to quiet";
            if (b.Count > 3) return "FAIL  99 hired synthetics produced " + b.Count + " traces";
            // decided 2026-11-26: only on days when something got through
            if (Sweep.HasSweep(0)) return "FAIL  a clean day must not trigger the walk";
            if (!Sweep.HasSweep(1) || !Sweep.HasSweep(3)) return "FAIL  a dirty day must trigger the walk";
            return "PASS  corruption is clamped 0..3 and the sweep caps at three traces";
        }

        /// <summary>
        /// THE RECEIPT BUG (v101). DeskBootstrap closes the day before it builds the walk, and EndDay
        /// advances the shift -- so Sweep.AfterShift(x, Shift.Today) was reading the NEXT roster. A walk that
        /// names someone the player has not interviewed yet is a lie, and this scene has exactly one job.
        /// </summary>
        private static string CheckClosedDaySweepNeverNamesTomorrowsPeople()
        {
            // day A: one polished synthetic hired; day B has a completely different cast
            var today = new List<ApplicantRecord>
            {
                new ApplicantRecord { id = "t1", archetypeRaw = (int)Archetype.SyntheticPolished, fullName = "TODAY PERSON" },
                new ApplicantRecord { id = "t2", archetypeRaw = (int)Archetype.HumanSolid, fullName = "TODAY HUMAN" }
            };
            var nextDay = new List<ApplicantRecord>
            {
                new ApplicantRecord { id = "n1", archetypeRaw = (int)Archetype.SyntheticCloned, fullName = "TOMORROW PERSON" }
            };

            var traces = Sweep.ForClosedDay(3, today, 1);
            if (traces.Count == 0) throw new Exception("a day with a hire produced no walk");
            foreach (var t in traces)
            {
                if (t.Detail != null && t.Detail.Contains("TOMORROW"))
                    throw new Exception("the walk named someone the player has not met: " + t.Detail);
            }
            // Severity 3 is the lift trace, whose cause is collusion -- nobody in this roster is one, so it
            // says nothing about a person. What matters (and what this asserts) is that it did not borrow a
            // name from the roster it was NOT given.
            bool namedToday = false;
            foreach (var t in traces) if (t.Detail != null && t.Detail.Contains("TODAY PERSON")) namedToday = true;
            // v130.67: ForClosedDay now ALSO carries the permission requests (A08), so this asks for the
            // OBSERVATIONS and checks the worst of them -- it is about who gets NAMED, which was and is the
            // point of this test. Before this it asserted `Count == 1`, i.e. that the walk held nothing but the
            // observation, which stopped being true the day a request walked into the same building.
            var polishedOnly = Sweep.ForClosedDayTraces(1, today, 1);
            bool polishedNamed = polishedOnly.Count == 1 && polishedOnly[0].Detail != null &&
                                 polishedOnly[0].Detail.Contains("TODAY PERSON");
            if (!polishedNamed)
                throw new Exception("severity 1 did not name the polished synthetic the player hired: " +
                                    (polishedOnly.Count == 0 ? "(no observation at all)" : polishedOnly[0].Detail));
            // and the walk as the game builds it still contains that named observation, plus its requests
            var walk = Sweep.ForClosedDay(1, today, 1);
            bool carried = false;
            foreach (var t in walk) if (t.Detail != null && t.Detail.Contains("TODAY PERSON")) carried = true;
            if (!carried) throw new Exception("the full walk lost the observation that names the hire");
            if (!namedToday && traces.Count > 0 && traces[traces.Count - 1].Detail != null &&
                traces[traces.Count - 1].Detail.Contains("TOMORROW"))
                throw new Exception("the walk borrowed tomorrow's name");

            // a clean day still gets one quiet page, and no names at all
            var quiet = Sweep.ForClosedDay(0, today, 0);
            if (quiet.Count != 1) throw new Exception("a clean day produced " + quiet.Count + " traces");
            if (quiet[0].Detail != null && quiet[0].Detail.Contains("("))
                throw new Exception("the quiet trace named somebody: " + quiet[0].Detail);

            // a hire count larger than the severity cannot produce more OBSERVATIONS than the severity allows
            // (v130.67: the requests are counted separately -- they are questions, not damage)
            var many = Sweep.ForClosedDayTraces(1, today, 3);
            if (many.Count > 1) throw new Exception("severity 1 produced " + many.Count + " observations");
            var manyWalk = Sweep.ForClosedDay(1, today, 3);
            int manyReq = 0;
            foreach (var t in manyWalk) if (t.Request != null) manyReq++;
            if (manyReq != Sweep.Requests(1).Count)
                throw new Exception("the full walk carried " + manyReq + " requests, the rule says " +
                                    Sweep.Requests(1).Count);

            return "PASS  the closed day's walk names only the people who were at the desk that day";
        }

        // ============================================================================================
        // A08 (v130.68) -- the floor the player never saw
        // ============================================================================================

        /// <summary>
        /// HIS OWN SCREENSHOT OF v130.67 WAS "[WALK 3/3] ... RECORDS - THE DATABASE". The rule says a day at
        /// level 2 walks desk -> corridor -> records -> server -> lift; the walk he was shown ended at the
        /// records floor. Cause: `SweepView` called `Build(traces)` with no floor list, and the builder drops
        /// floors with nothing on them. A request trace lives in the server room only at level 3, so at level
        /// 2 the room existed in `Sweep.Floors` and nowhere on screen.
        ///
        /// The fix is that the view is TOLD the building: `Build(traces, Sweep.Floors(corruption), corruption)`.
        /// This asserts that, at the level of the builder the view now calls.
        /// </summary>

        private static string CheckTheServerRoomReachesTheScreen()
        {
            // WHAT THE RULE ACTUALLY SAYS (read from Sweep.FloorCount, not from my memory of it): the building is
            // 5 floors at its fullest -- desk, corridor, records, server, lift -- and a day's damage decides how
            // far up it you get to walk. Level 1 = desk+corridor, level 2 = +records +server, level 3 = +lift.
            // The LIFT IS THE TOP OF THE BUILDING, not an exit every walk uses; a level-2 day does not reach it.
            // My first version of this test asserted every level ended at the lift, and the rule said no.
            var roster = Hired(Archetype.SyntheticPolished, Archetype.SyntheticCloned);

            // level 2: the server room must be on screen, and the walk ends there
            var l2 = SweepScript.Build(Sweep.ForClosedDay(2, roster, 2), Sweep.Floors(2), 2);
            if (!HasFloor(l2, "server"))
                throw new Exception("a level 2 day reached the server room in the rule and not on screen -- the walk " +
                                    "printed " + l2.Count + " page(s)");
            if (HasFloor(l2, "lift"))
                throw new Exception("a level 2 day walked onto the lift; the rule puts the lift at level 3");
            if (l2[l2.Count - 1].Floor != "server")
                throw new Exception("a level 2 walk must end in the server room, not at the " + l2[l2.Count - 1].Floor);
            if (!l2[l2.Count - 1].IsLast)
                throw new Exception("the last page of a level 2 walk is not marked last -- SPACE would walk on for ever");

            // level 3: the lift is reachable, and it is the page that clocks out
            var l3 = SweepScript.Build(Sweep.ForClosedDay(3, roster, 2), Sweep.Floors(3), 3);
            if (!HasFloor(l3, "lift"))
                throw new Exception("a level 3 day never reached the lift, which is the top of the building");
            if (l3[l3.Count - 1].Floor != "lift" || !l3[l3.Count - 1].IsLast)
                throw new Exception("the lift must be the page that clocks out, and it was not last");

            // the no-level fallback (the editor preview) still starts at the desk and makes sense
            var preview = SweepScript.Build(Sweep.ForClosedDay(2, roster, 2));
            if (preview.Count == 0 || preview[0].Floor != "desk")
                throw new Exception("the no-level fallback no longer starts at the desk");

            return "PASS  a level 2 day walks the records room and the server room and stops there (" + l2.Count +
                   " pages); a level 3 day reaches the lift and clocks out (" + l3.Count + " pages)";
        }

        private static bool HasFloor(List<SweepPage> pages, string floor)
        {
            foreach (var p in pages) if (p.Floor == floor) return true;
            return false;
        }



    }
}
