// HR//0D -- the after-hours sweep. What the player's own mistakes left in the office.
//
// IDEA (from the team, 2026-11-26): after the shift ends there is a routine walk-through of the office,
// and it hints at the AI that got through. This file is that idea as a rule rather than a cutscene, so it
// can be tested and so it cannot cheat.
//
// THE DESIGN CONSTRAINT THAT MAKES IT HONEST
//   The sweep may only report things the player actually caused. If it invented creepy events, it would be
//   a jump-scare; because every trace is keyed to a specific synthetic the player approved, it is a
//   receipt. That also means it works as a teaching tool: "this is the tell you missed, and here is what
//   it is doing now."
//
//   One trace per hired synthetic, never more, and the traces escalate: the first is deniable (a mug that
//   moved), the last is not (a chair still warm, a badge photo that is not the person who came in). The
//   order a trace appears in comes from the shift, not from a random number, so a player who hires
//   nothing gets a quiet, empty office -- which is its own reward and its own kind of unsettling.
//
// Pure C#, no UnityEngine: tested headlessly in tools/CoreTests/SweepTests.cs.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    /// <summary>One thing left behind in the office after the shift.</summary>
    public sealed class SweepTrace
    {
        public string Id;                 // stable id for art + telemetry
        public string Title;              // one line, plain language
        public string Detail;             // the second line: what it means
        public int Severity;              // 1 deniable .. 3 unmistakable
        public string Floor;              // which part of the office: desk / corridor / lift / server / database
        public string CauseArchetype;     // the synthetic whose hire put it there (null = always present)

        // ---- A08 (v130.67): A TRACE THE PLAYER MUST ANSWER -------------------------------------------
        /// <summary>
        /// A PERMISSION REQUEST is a trace with a question attached: the AI asked for a room, a file, a
        /// change, and somebody -- you, on the record -- says yes or no. `Request` is null on an ordinary
        /// observation (a mug that moved has nothing to answer); when it is set the walk cannot move on
        /// until the player has answered it.
        /// </summary>
        public SweepRequest Request;
        /// <summary>The answer the player gave: null = unanswered, true = allowed, false = refused.</summary>
        public bool? Allowed;
    }

    /// <summary>
    /// What an AI asked for. Distinct from an observation: an observation is something that HAS happened and
    /// you cannot change it; a request is something that has not happened YET, and your answer decides.
    ///
    /// THE THREE KINDS ARE THE PLAYER'S OWN WORDS (2026-11-30): *"The AIs may ask for permissions for rooms,
    /// for file changes, etc."* -- a room, a file, an edit. Each carries the room it is about, so the page can
    /// say WHERE, and that is the whole point of making them floors.
    /// </summary>
    public sealed class SweepRequest
    {
        public string Kind;        // room | file | change
        public string Room;        // which floor it concerns: database / records / server / lift
        public string Ask;         // one line, the request in the AI's own voice
        public bool IsGenuine;     // true = the work really needed it; false = it did not
        public string Cost;        // what a wrong answer prints, in the player's terms
    }

    /// <summary>One record that was actually altered on the shift, for the database room's page.</summary>
    public sealed class AlteredRecord
    {
        public string Table;       // PAYROLL / STAFF / APPLICANTS
        public string Key;         // the row
        public string Field;       // which column was edited
        public string Change;      // plain language
        public int Severity;       // 1 deniable .. 3 unmistakable
    }

    public static class Sweep
    {
        /// <summary>Traces, cheapest to most damning. Keyed by corruption level (0..3).</summary>
        private static readonly SweepTrace[] ByLevel =
        {
            new SweepTrace { Id = "quiet", Severity = 0, Floor = "desk",
                Title = "The office is exactly as you left it.",
                Detail = "Everyone you passed through was a person. The lift panel is warm.", CauseArchetype = null },

            new SweepTrace { Id = "mug_moved", Severity = 1, Floor = "desk",
                Title = "Your mug has been moved to the other side of the desk.",
                Detail = "Nobody else has a key. It is still warm.", CauseArchetype = "synthetic_polished" },

            new SweepTrace { Id = "chair_warm", Severity = 2, Floor = "corridor",
                Title = "The interview chair is still warm.",
                Detail = "The badge you filed is face down on the seat. It is a different face.", CauseArchetype = "synthetic_cloned" },

            new SweepTrace { Id = "lift_waits", Severity = 3, Floor = "lift",
                Title = "The lift is holding on your floor with the doors open.",
                Detail = "It has been holding since 00:00. The call button is lit from the inside.", CauseArchetype = "synthetic_collusion" },
        };

        /// <summary>
        /// Builds the sweep for a finished day. `corruption` is ShiftController.CorruptionLevel (0..3).
        /// Returns at least one trace; a clean day returns the quiet one, never an empty list, so the sweep
        /// never reads as "the game forgot to say anything".
        /// </summary>
        public static List<SweepTrace> AfterShift(int corruption, IList<ApplicantRecord> today)
        {
            var traces = new List<SweepTrace>();
            int level = corruption < 0 ? 0 : (corruption > 3 ? 3 : corruption);

            if (level == 0)
            {
                traces.Add(ByLevel[0]);
                return traces;
            }

            // one trace per hired synthetic, capped at the level, escalating with it
            for (int i = 1; i <= level && i < ByLevel.Length; i++)
                traces.Add(WithCause(ByLevel[i], today));
            return traces;
        }

        /// <summary>
        /// THE WALK FOR A CLOSED DAY (v101) -- and the reason it is not just AfterShift().
        ///
        /// The caller closes the day FIRST (DeskBootstrap.Continue -> Session.CloseDay -> Shift.EndDay), and
        /// EndDay advances the shift. So `Today` at that moment is the NEXT day's roster. The walk was being
        /// built from it: the fifth walk of a run could name somebody the player had not met yet, which is
        /// the one thing this scene must never do -- it is a receipt, and a receipt for a future shift is a
        /// lie. This overload takes the closed day's roster and the shifts' hired synthetics explicitly, so
        /// it can only name people from the day just played.
        ///
        /// `hiresToday` is the number of synthetics the player hired on THAT day (DayResult.SyntheticsHired),
        /// not the run total: the walk is about this day's damage. Severity still escalates with the run's
        /// total corruption, because the office gets worse as the run does.
        /// </summary>
        public static List<SweepTrace> ForClosedDay(int corruption, IList<ApplicantRecord> closedDayRoster,
                                                    int hiresToday)
        {
            var walk = ForClosedDayTraces(corruption, closedDayRoster, hiresToday);
            // A08 (v130.67): the machines that are still inside ask for things on the way out. Appended AFTER
            // the observations, because the page reads as "here is the damage" then "and now it wants more" --
            // and because the requests are the only traces the player can still change.
            walk.AddRange(Requests(corruption));
            return walk;
        }

        /// <summary>The observations only -- the traces nobody can answer any more.</summary>
        public static List<SweepTrace> ForClosedDayTraces(int corruption, IList<ApplicantRecord> closedDayRoster,
                                                          int hiresToday)
        {
            var traces = new List<SweepTrace>();
            int level = corruption < 0 ? 0 : (corruption > 3 ? 3 : corruption);
            if (level == 0 || hiresToday <= 0)
            {
                traces.Add(ByLevel[0]);
                return traces;
            }

            // One trace per hire made TODAY, walking up the escalation table from the run's severity, so a
            // player who hires one synthetic on day 4 still sees the worst trace they earned.
            int count = hiresToday > level ? level : hiresToday;
            for (int i = 0; i < count; i++)
            {
                int idx = level - count + 1 + i;
                if (idx < 1) idx = 1;
                if (idx >= ByLevel.Length) idx = ByLevel.Length - 1;
                traces.Add(WithCause(ByLevel[idx], closedDayRoster));
            }
            return traces;
        }


        // =====================================================================================
        // A08 (v130.67): THE FLOORS FOLLOW THE AIS, THE DATABASE ROOM, AND THE REQUESTS
        // =====================================================================================
        //
        // HIS WORDS (2026-11-30): *"The after shift routine walk in which the player conduct inspection through
        // out the company building on the different floors including a database room which stores all the
        // company data. The number of floors reflect how far have the AIs have gotten into the company... The
        // AIs may ask for permissions for rooms, for file changes, etc."*
        //
        // Three separate claims in that sentence, and each is a rule rather than a drawing:
        //   1. "the number of floors reflect how far the AIs have gotten" -- a COUNT, from the run, not a
        //      constant. Before v130.67 the floor list was a literal array of three, always the same three.
        //   2. "including a database room which stores all the company data" -- a page whose SUBJECT is the
        //      records, and it may only name a record the run actually damaged.
        //   3. "the AIs may ask for permissions" -- a trace you ANSWER, not just read.

        /// <summary>
        /// HOW MANY FLOORS THE WALK COVERS today. The desk and hallway/elevator lobby are mandatory even on a
        /// clean run; corruption adds the upper records/server floors and then the lift. Zero damage is not a
        /// reason to skip the exit from the work room or the lobby the player must physically reach.
        ///
        /// `corruption` is ShiftController.CorruptionLevel -- the count of AIs that got past the player and are
        /// inside the building. That is literally "how far the AIs have gotten", which is what he asked the
        /// number of floors to reflect. It reads the RUN, not the day: a day-5 shift in which you caught
        /// everything is a walk around your own empty floor, and a day-3 shift with three hires is a building
        /// you barely recognise. A day number would have been a schedule; this is a consequence.
        /// </summary>
        public static int FloorCount(int corruption)
        {
            int level = corruption < 0 ? 0 : (corruption > 3 ? 3 : corruption);
            if (level <= 0) return 2;      // desk + mandatory hallway/elevator lobby
            if (level == 1) return 2;      // desk + hallway; one trace does not unlock another floor
            if (level == 2) return 4;      // + database, + server
            return 5;                      // + lift
        }

        /// <summary>
        /// THE FLOORS, IN WALKING ORDER, cut to <see cref="FloorCount"/>. The desk is always first, and a walk
        /// is always a PREFIX of the full building -- you walk out of your own office and stop where the damage
        /// stops. The database room sits before the server room because the data is what they came for and the
        /// hardware is where they did it.
        /// </summary>
        public static List<string> Floors(int corruption)
        {
            // The order the building is walked in, longest first. A short walk is a PREFIX of this, so the
            // player always walks out of their own office and into the building in the same direction; only
            // how far they get changes.
            //
            // THE BUG THIS REPLACES (mine, caught before it shipped): the first version CUT the list and then
            // force-replaced the last floor with "lift", and then special-cased two floors back to
            // desk+corridor -- three rules fighting over one list, which would have produced a corridor
            // labelled LIFT on some input. A prefix has no special cases, and it matches the sentence: a short
            // walk ends early, it does not end somewhere else.
            var full = new List<string> { "desk", "corridor", "database", "server", "lift" };
            int n = FloorCount(corruption);
            if (n > full.Count) n = full.Count;
            if (n < 1) n = 1;
            var cut = new List<string>();
            for (int i = 0; i < n; i++) cut.Add(full[i]);
            return cut;
        }

        /// <summary>
        /// WHAT WAS ALTERED, from the run's own artefacts: one record per tell that actually reached a
        /// document the player could have opened. Nothing is invented -- if the player hired nobody, this is an
        /// empty list and the database page does not exist, because the building has nothing in it to show.
        ///
        /// `altered` maps an artefact on the desk (id_card, cover_letter, resume_row, metadata ...) to the
        /// number of tells found on it. Those are the SAME tells the interview showed: the database room's
        /// page is the same evidence, one floor later, which is what makes the walk a receipt instead of a
        /// second game.
        /// </summary>
        public static List<AlteredRecord> AlteredRecords(IDictionary<string, int> altered, int corruption)
        {
            var list = new List<AlteredRecord>();
            if (altered == null) return list;
            int level = corruption < 0 ? 0 : (corruption > 3 ? 3 : corruption);
            foreach (var pair in altered)
            {
                if (pair.Value <= 0) continue;                  // a clean document is not a trace
                var rec = RecordFor(pair.Key, pair.Value, level);
                if (rec != null) list.Add(rec);
            }
            // deterministic order: the worst first, then by table and key, so the page reads the same twice
            list.Sort(delegate (AlteredRecord a, AlteredRecord b)
            {
                int c = b.Severity.CompareTo(a.Severity);
                if (c != 0) return c;
                c = string.CompareOrdinal(a.Table, b.Table);
                if (c != 0) return c;
                return string.CompareOrdinal(a.Key, b.Key);
            });
            return list;
        }

        /// <summary>
        /// The record a given artefact lives in. THIS IS A TABLE, deliberately: the mapping from "the thing you
        /// looked at on the desk" to "the row they edited in the building" is the whole joke of the database
        /// room, so it is written down once and gated, not improvised per call.
        /// </summary>
        private static AlteredRecord RecordFor(string artifact, int tells, int level)
        {
            string a = artifact == null ? string.Empty : artifact.ToLowerInvariant();
            if (a.Contains("id") || a.Contains("badge")) return new AlteredRecord {
                Table = "STAFF", Key = "badge", Field = "PHOTO", Severity = 3,
                Change = "The photo on file is not the face that came to the desk." };
            if (a.Contains("letter")) return new AlteredRecord {
                Table = "APPLICANTS", Key = "cover_letter", Field = "BODY", Severity = 2,
                Change = "The letter was replaced after the interview, not before it." };
            if (a.Contains("resume") || a.Contains("employer")) return new AlteredRecord {
                Table = "EMPLOYMENT", Key = "employer", Field = "FOUNDED", Severity = 1,
                Change = "The employer's founding year was edited to fit the story." };
            if (a.Contains("meta") || a.Contains("file")) return new AlteredRecord {
                Table = "RECORDS", Key = "file_metadata", Field = "AUTHOR", Severity = level >= 2 ? 2 : 1,
                Change = "A record was written by an account that had already clocked out." };
            return new AlteredRecord {
                Table = "RECORDS", Key = a.Length == 0 ? "unknown" : a, Field = "ROW", Severity = 1,
                Change = "One record was touched on this shift and not by you." };
        }

        /// <summary>
        /// THE REQUESTS, one per machine that is still inside, and the answer is a decision with a cost on both
        /// sides -- which is what separates this from a receipt. Refusing a request that was GENUINE costs you
        /// the person who needed it (the work stops, and so does their trust in you). Allowing one that was
        /// NOT hands over a room to a machine that asked for it politely.
        ///
        /// They are generated from the same corruption level as the floors, so on a day where nothing got
        /// through there are no requests to answer -- an empty corridor does not ask you for anything.
        /// </summary>
        public static List<SweepTrace> Requests(int corruption)
        {
            var list = new List<SweepTrace>();
            int level = corruption < 0 ? 0 : (corruption > 3 ? 3 : corruption);
            if (level <= 0) return list;

            // 1. A ROOM. The first thing anything asks for is more space.
            list.Add(new SweepTrace {
                Id = "req_room", Severity = 1, Floor = "corridor",
                Title = "A request on the door panel: access to the records floor.",
                Detail = "Filed at 00:41 by a badge that clocked out at 18:00.",
                Request = new SweepRequest {
                    Kind = "room", Room = "database", IsGenuine = false,
                    Ask = "ALLOW THE RECORDS FLOOR. I AM ON AN EARLY SHIFT TOMORROW.",
                    Cost = "THE RECORDS FLOOR STOOD OPEN ALL NIGHT." }
            });

            // 2. A FILE. The second is always a file, and whether it is genuine depends on the run: at
            //    corruption 2 there really was a person who needed the payroll sheet, and they are the one you
            //    will refuse if you say no to everything.
            if (level >= 2)
                list.Add(new SweepTrace {
                    Id = "req_file", Severity = 2, Floor = "database",
                    Title = "A request on the file server: read access to payroll.",
                    Detail = "The account is in the roster for today. The hours are not.",
                    Request = new SweepRequest {
                        Kind = "file", Room = "database", IsGenuine = true,
                        Ask = "READ ACCESS TO PAYROLL. THE SHEET WAS FILED UNDER THE WRONG MONTH.",
                        Cost = "THE PERSON WHO ASKED NEEDED IT. THEY DID NOT ASK AGAIN." }
                });

            // 3. A CHANGE. The last one only exists when the building is fully compromised, and it is the one
            //    that is unmistakably a machine: an edit request with no author.
            if (level >= 3)
                list.Add(new SweepTrace {
                    Id = "req_change", Severity = 3, Floor = "server",
                    Title = "An edit request on a live record: no author on it.",
                    Detail = "Somebody wants one row changed, and wants it to look like the night shift did it.",
                    Request = new SweepRequest {
                        Kind = "change", Room = "server", IsGenuine = false,
                        Ask = "CHANGE ONE ROW. IT IS ALREADY WRONG. YOU WOULD BE FIXING IT.",
                        Cost = "THE ROW WAS NOT WRONG. IT WAS YOUR OWN APPLICANT LIST." }
                });
            return list;
        }

        /// <summary>
        /// THE ANSWER, and it is the rule the whole feature rests on: an answer is only asked for once. A
        /// second press on a request that has been answered does nothing, and returns false, so a page that
        /// receives a double tap cannot cost the player twice -- the same class as BUG-021 (repeat taps that
        /// counted twice) but in the new surface.
        /// </summary>
        public static bool Answer(SweepTrace trace, bool allow)
        {
            if (trace == null || trace.Request == null) return false;   // not a request: nothing to answer
            if (trace.Allowed.HasValue) return false;                    // already answered: no double cost
            trace.Allowed = allow;
            return true;
        }

        /// <summary>
        /// What one answer costs or pays, as a number the run can spend. Kept beside the answer so a page cannot
        /// show one thing and the score count another.
        ///
        ///   right  (allow a genuine request / refuse a false one) -> +1 trust, the room stays yours
        ///   wrong  (refuse a genuine one)                          -> -1 person: the work stops
        ///   wrong  (allow a false one)                             -> -2: a room handed over
        /// The asymmetry is deliberate: handing a room to a machine is worse than turning away a colleague,
        /// because one is a mistake you can apologise for and the other is a foothold inside the building.
        /// </summary>
        public static int ScoreAnswer(SweepTrace trace)
        {
            if (trace == null || trace.Request == null || !trace.Allowed.HasValue) return 0;
            bool correct = trace.Allowed.Value == trace.Request.IsGenuine;
            if (correct) return 1;
            return trace.Allowed.Value ? -2 : -1;
        }

        /// <summary>
        /// Whether the walk happens at all. DECIDED 2026-11-26: only on days when something got through.
        /// A quiet office is not a scene -- it is the summary screen, and that keeps the walk meaningful
        /// instead of a chore the player learns to skip.
        /// </summary>
        public static bool HasSweep(int corruption) { return corruption > 0; }

        /// <summary>How long the player has to walk the office, in seconds. Fixed: no clock pressure here.</summary>
        public const double WalkSeconds = 45.0;

        /// <summary>
        /// The floor the sweep must end on. Ending at the lift on a bad day is the point: the doors were
        /// already open.
        /// </summary>
        public static string FinalFloor(IList<SweepTrace> traces)
        {
            if (traces == null || traces.Count == 0) return "desk";
            var worst = traces[0];
            for (int i = 1; i < traces.Count; i++)
                if (traces[i].Severity > worst.Severity) worst = traces[i];
            return worst.Floor;
        }

        /// <summary>Archetype -> the art family that owns the trace: polished / cloned / collusion.</summary>
        public static string ArchetypeFamily(Archetype a)
        {
            switch (a)
            {
                case Archetype.SyntheticPolished:  return "synthetic_polished";
                case Archetype.SyntheticCloned:    return "synthetic_cloned";
                case Archetype.SyntheticCollusion: return "synthetic_collusion";
                default:
                    return "human";
            }
        }

        private static SweepTrace WithCause(SweepTrace template, IList<ApplicantRecord> today)
        {
            var copy = new SweepTrace
            {
                Id = template.Id, Title = template.Title, Detail = template.Detail,
                Severity = template.Severity, Floor = template.Floor,
                CauseArchetype = template.CauseArchetype
            };

            // Name the actual person who came in, when we can: "the badge is a different face" lands
            // harder if the player remembers interviewing them an hour ago.
            if (today != null && !string.IsNullOrEmpty(copy.CauseArchetype))
            {
                for (int i = 0; i < today.Count; i++)
                {
                    var a = today[i];
                    if (a == null) continue;
                    // Archetype is an enum on the record; map it to the art family that left the trace.
                    var family = ArchetypeFamily((Archetype)a.archetypeRaw);
                    if (family.StartsWith(copy.CauseArchetype, StringComparison.Ordinal))
                    {
                        copy.Detail = copy.Detail + " (" + a.fullName + ")";
                        break;
                    }
                }
            }
            return copy;
        }
    }
}
