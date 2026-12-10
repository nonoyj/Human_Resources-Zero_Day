// HR//0D -- THE INCIDENT SYSTEM, as tests.
// Assembly: test only
//
// docs/22 is the spec and IncidentRules is the rule; this file is the proof. The player's ask (verbatim):
//   "events where the AI tries to compromise the companies data and the player has to take proper response
//    in order to mitigate it, the user is guided by the game on what to do and will give him puzzles to solve."
//
// The claims, each named for what it defends:
//   every incident has exactly one right answer      -> an_incident_offers_exactly_one_right_answer
//   the right answer stops all of it                 -> the_right_answer_stops_all_of_it
//   the half answer contains but does not stop       -> a_half_answer_lets_a_third_through
//   the tempting answers are the wrong ones          -> the_tempting_answers_are_the_wrong_ones
//   ignoring the alarm is the worst thing you can do -> an_ignored_alarm_is_worse_than_a_wrong_answer
//   the night is earned, not dealt at random         -> no_incident_before_the_third_night
//   every kind teaches something the game prints      -> every_kind_teaches_and_every_line_is_paintable
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    internal static class IncidentTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return ExactlyOneRightAnswer();
            yield return TheRightAnswerStopsAllOfIt();
            yield return AHalfAnswerLetsAThirdThrough();
            yield return TheTemptingAnswersAreTheWrongOnes();
            yield return AnIgnoredAlarmIsWorse();
            yield return NoIncidentBeforeTheThirdNight();
            yield return EveryKindTeaches();
            yield return SeededAnswerPositionRotationPreservesRules();
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        private static readonly IncidentKind[] Kinds =
        {
            IncidentKind.Ransomware, IncidentKind.PasswordSpray, IncidentKind.Phishing,
            IncidentKind.UsbDrop, IncidentKind.MfaFatigue, IncidentKind.DataExfil
        };

        private static string SeededAnswerPositionRotationPreservesRules()
        {
            var seenRightSlots = new HashSet<int>();
            for (int seed = 1; seed <= 120; seed++)
            foreach (var kind in Kinds)
            {
                const int day = 4;
                var baseline = IncidentRules.Plan(kind);
                var rotated = IncidentRules.Plan(kind, false, seed, day);
                var repeated = IncidentRules.Plan(kind, false, seed, day);
                True(string.Join(",", rotated.Options) == string.Join(",", repeated.Options),
                     kind + " answer order changed on same-seed/day replay");
                True(new HashSet<IncidentResponse>(baseline.Options).SetEquals(rotated.Options),
                     kind + " seeded variant changed the three response choices");
                True(rotated.Right >= 0 && rotated.Right < 3 && rotated.Half >= 0 && rotated.Half < 3 &&
                     rotated.Wrong >= 0 && rotated.Wrong < 3 && rotated.Right != rotated.Half &&
                     rotated.Right != rotated.Wrong && rotated.Half != rotated.Wrong,
                     kind + " did not map each semantic outcome to one distinct displayed slot");
                seenRightSlots.Add(rotated.Right);
                for (int slot = 0; slot < 3; slot++)
                {
                    var response = rotated.Options[slot];
                    var actual = IncidentRules.Answer(rotated, response, response.ToString());
                    var expected = IncidentRules.Answer(baseline, response, response.ToString());
                    True(actual.Correct == expected.Correct && actual.DamageSuffered == expected.DamageSuffered &&
                         actual.DamagePrevented == expected.DamagePrevented && actual.TrustDelta == expected.TrustDelta &&
                         actual.CorruptionGained == expected.CorruptionGained && actual.DebriefLine == expected.DebriefLine,
                         kind + " / " + response + " changed its existing result or price after rotation");
                }
            }
            True(seenRightSlots.SetEquals(new[] { 0, 1, 2 }), "correct answer did not rotate across all three positions");

            string bootstrap = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Interaction/DeskBootstrap.cs");
            string hud = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameHudObjects.cs");
            True(bootstrap.Contains("IncidentRules.Plan(kind, skillTriggeredDataExfil,") &&
                 bootstrap.Contains("_incidentPlan.Options[slot - 1]"),
                 "live night does not build its seeded plan and answer the selected displayed slot");
            True(hud.Contains("IncidentCard.ResponseLabel(_game.IncidentPlan.Options[0])") &&
                 hud.Contains("IncidentCard.ResponseLabel(_game.IncidentPlan.Options[1])") &&
                 hud.Contains("IncidentCard.ResponseLabel(_game.IncidentPlan.Options[2])"),
                 "HUD labels are not painted from the actual rotated plan order");
            return "PASS  seeded answer positions rotate across all three slots; choices and all response prices/outcomes remain unchanged";
        }

        // ------------------------------------------------------------------ 1. three answers, one of them right
        /// <summary>
        /// A PUZZLE WITH ONE ANSWER IS A PUZZLE. A puzzle with two is a coin. The three options must be three
        /// DIFFERENT things, and exactly one of them must be the one that stops it -- asserted per kind, not
        /// counted, because "there is one right answer somewhere in the set" passes on a set of one.
        /// </summary>
        private static string ExactlyOneRightAnswer()
        {
            foreach (var k in Kinds)
            {
                var p = IncidentRules.Plan(k);
                True(p.Options[0] != p.Options[1] && p.Options[1] != p.Options[2] && p.Options[0] != p.Options[2],
                     k + " offers the same answer twice: " + p.Options[0] + ", " + p.Options[1] + ", " + p.Options[2]);
                int right = 0, half = 0, wrong = 0;
                foreach (var r in p.Options)
                {
                    var o = IncidentRules.Answer(p, r, r.ToString());
                    if (o.Correct) right++;
                    else if (o.DamageSuffered > 0 && o.DamageSuffered < o.MaxDamage) half++;
                    else wrong++;
                }
                True(right == 1, k + " has " + right + " answers that stop the whole thing");
                True(half == 1, k + " has " + half + " partial answers -- a good puzzle has exactly one way to be nearly right");
                True(wrong == 1, k + " has " + wrong + " answers that let it all through");
                True(p.MaxDamage >= 30 && p.MaxDamage <= 60,
                     k + " is worth " + p.MaxDamage + " damage, outside the 30..60 the scale is built on");
            }
            return "PASS  all six incidents offer three distinct answers: exactly one stops it, one contains it, one lets it through";
        }

        // ------------------------------------------------------------------ 2. the right answer
        /// <summary>
        /// THE RIGHT ANSWER STOPS ALL OF IT. Not most of it. A puzzle where the correct response still costs
        /// you teaches that correct is a matter of degree, which is the one thing a security drill must not
        /// teach. It pays trust and grants no corruption.
        /// </summary>
        private static string TheRightAnswerStopsAllOfIt()
        {
            var parts = new List<string>();
            foreach (var k in Kinds)
            {
                var p = IncidentRules.Plan(k);
                var o = IncidentRules.Answer(p, p.Options[0], "right");
                True(o.Correct, k + ": the first option is not the right one");
                True(o.DamageSuffered == 0, k + ": the right answer still suffered " + o.DamageSuffered + " damage");
                True(o.DamagePrevented == p.MaxDamage, k + ": the right answer stopped " + o.DamagePrevented + " of " + p.MaxDamage);
                True(o.TrustDelta == IncidentRules.TrustRight, k + ": the right answer paid " + o.TrustDelta);
                True(o.CorruptionGained == 0, k + ": the right answer still corrupted the building");
                parts.Add(k + " " + o.DamagePrevented);
            }
            return "PASS  the right answer stops 100% of every incident and pays +" + IncidentRules.TrustRight +
                   " (" + string.Join(", ", parts.ToArray()) + ")";
        }

        // ------------------------------------------------------------------ 3. the half answer
        /// <summary>
        /// THE HALF ANSWER IS THE ONE THAT FEELS LIKE A FIX: block the IP, jar the drive, restart the servers.
        /// It must contain enough that a player reaches for it, and leave enough that it is a lesson -- one
        /// third through, trust -1, and NO corruption, because the building did not get worse, it just did not
        /// get fixed. This is the whole difference between v130.16's evasion ramp and a coin flip.
        /// </summary>
        private static string AHalfAnswerLetsAThirdThrough()
        {
            foreach (var k in Kinds)
            {
                var p = IncidentRules.Plan(k);
                var o = IncidentRules.Answer(p, p.Options[1], "half");
                True(!o.Correct, k + ": the half answer was scored correct");
                int expected = p.MaxDamage / 3;
                True(o.DamageSuffered == expected,
                     k + ": the half answer suffered " + o.DamageSuffered + ", expected " + expected);
                True(o.DamagePrevented + o.DamageSuffered == p.MaxDamage,
                     k + ": prevented + suffered does not add up to the incident");
                True(o.TrustDelta == IncidentRules.TrustHalf, k + ": the half answer paid " + o.TrustDelta);
                True(o.CorruptionGained == 0, k + ": the half answer corrupted the building");
            }
            return "PASS  the half answer contains two thirds of every incident, leaves one third, and pays " +
                   IncidentRules.TrustHalf + " with no corruption";
        }

        // ------------------------------------------------------------------ 4. the wrong answers, named
        /// <summary>
        /// THE TEMPTING ANSWERS ARE THE WRONG ONES, AND THEY ARE THE POINT. Paying a ransom, plugging in the
        /// drive, approving the push, resetting every account: each one is what an exhausted person does at
        /// 02:14, and each one is the incident. If a later edit ever makes one of these "acceptable", the
        /// game stops teaching -- so they are asserted by name, not by slot.
        /// </summary>
        private static string TheTemptingAnswersAreTheWrongOnes()
        {
            var named = new[]
            {
                new[] { IncidentKind.Ransomware.ToString(), IncidentResponse.PayDemand.ToString() },
                new[] { IncidentKind.UsbDrop.ToString(), IncidentResponse.PlugItIn.ToString() },
                new[] { IncidentKind.MfaFatigue.ToString(), IncidentResponse.ApproveIt.ToString() },
                new[] { IncidentKind.PasswordSpray.ToString(), IncidentResponse.ResetEveryone.ToString() },
                new[] { IncidentKind.Phishing.ToString(), IncidentResponse.ReplyAndAsk.ToString() },
                new[] { IncidentKind.DataExfil.ToString(), IncidentResponse.RestartServers.ToString() }
            };
            foreach (var pair in named)
            {
                var k = (IncidentKind)Enum.Parse(typeof(IncidentKind), pair[0]);
                var r = (IncidentResponse)Enum.Parse(typeof(IncidentResponse), pair[1]);
                var p = IncidentRules.Plan(k);
                True(IncidentRules.SlotOf(p, r) == 2, pair[0] + " no longer offers " + pair[1] + " as the wrong answer");
                var o = IncidentRules.Answer(p, r, pair[1]);
                True(!o.Correct, pair[1] + " was scored correct on " + pair[0]);
                True(o.DamageSuffered == p.MaxDamage, pair[1] + " let only " + o.DamageSuffered + " of " + p.MaxDamage + " through");
                True(o.CorruptionGained == 1, pair[1] + " did not corrupt the building");
                True(o.TrustDelta == IncidentRules.TrustWrong, pair[1] + " paid " + o.TrustDelta);
            }
            return "PASS  pay, plug, approve, reset-all, reply and restart are each the wrong answer on their own night, at full damage and +1 corruption";
        }

        // ------------------------------------------------------------------ 5. ignoring
        /// <summary>
        /// AN ALARM THAT RUNS OUT IS NOT NEUTRAL. Ignoring it costs MORE than answering badly (-8 against -6),
        /// because a bad answer is a decision and silence is not. It grants corruption like a wrong answer does,
        /// so a player who lets the clock run cannot come out ahead.
        /// </summary>
        private static string AnIgnoredAlarmIsWorse()
        {
            foreach (var k in Kinds)
            {
                var p = IncidentRules.Plan(k);
                var ignored = IncidentRules.Answer(p, IncidentResponse.None, null);
                var wrong = IncidentRules.Answer(p, p.Options[2], "wrong");
                True(!ignored.Correct, k + ": doing nothing was scored correct");
                True(ignored.DamageSuffered == p.MaxDamage, k + ": ignoring it suffered only " + ignored.DamageSuffered);
                True(ignored.CorruptionGained == 1, k + ": ignoring it did not corrupt the building");
                True(ignored.TrustDelta < wrong.TrustDelta,
                     k + ": ignoring it (" + ignored.TrustDelta + ") is not worse than answering badly (" +
                     wrong.TrustDelta + ")");
                True(!string.IsNullOrEmpty(ignored.DebriefLine), k + ": an ignored alarm says nothing");
            }
            return "PASS  an alarm that runs out costs " + IncidentRules.TrustIgnored + " against a wrong answer's " +
                   IncidentRules.TrustWrong + ", takes full damage, and always corrupts the building";
        }

        // ------------------------------------------------------------------ 6. the night is earned
        /// <summary>
        /// NO INCIDENT BEFORE THE THIRD NIGHT, and a CLEAN run gets exactly one (night 4). This is the same
        /// pacing rule the sweep already obeys: a player cannot be punished by a system they have not met.
        /// A building with corruption on the floor gets more nights, because a corrupt floor is one where
        /// somebody is already inside.
        /// </summary>
        private static string NoIncidentBeforeTheThirdNight()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                True(IncidentRules.ForNight(1, seed, 0) == IncidentKind.None, "seed " + seed + ": a night 1 incident");
                True(IncidentRules.ForNight(2, seed, 0) == IncidentKind.None, "seed " + seed + ": a night 2 incident");
                True(IncidentRules.ForNight(1, seed, 3) == IncidentKind.None, "seed " + seed + ": night 1 after a corrupt day still had an incident");
            }
            // a clean five days: exactly one incident, on night 4
            int cleanNights = 0;
            for (int seed = 1; seed <= 50; seed++)
                for (int day = 1; day <= 5; day++)
                    if (IncidentRules.ForNight(day, seed, 0) != IncidentKind.None) cleanNights++;
            True(cleanNights == 50, "50 clean runs produced " + cleanNights + " incidents, expected 50 (one each)");

            // a corrupt building: every night from 3 has one
            int dirtyNights = 0;
            for (int day = 3; day <= 5; day++)
                if (IncidentRules.ForNight(day, 7, 2) != IncidentKind.None) dirtyNights++;
            True(dirtyNights == 3, "a corrupt run produced " + dirtyNights + " of 3 possible nights");
            return "PASS  nothing before night 3, exactly one incident in a clean five-day run, and a corrupt floor gets every night";
        }

        // ------------------------------------------------------------------ 7. the teaching
        /// <summary>
        /// EVERY KIND TEACHES, AND EVERY LINE CAN BE PAINTED. The atlas has no lowercase and no exotic
        /// punctuation; a debrief line that cannot be drawn is not a lesson. This walks every string the system
        /// can emit -- alarm, detail, debrief, teaching -- for every kind and every answer.
        /// </summary>
        private static string EveryKindTeaches()
        {
            int lines = 0;
            foreach (var k in Kinds)
            {
                var p = IncidentRules.Plan(k);
                True(!string.IsNullOrEmpty(p.Alarm) && p.Alarm.Length <= 32, k + ": the alarm is missing or too long");
                True(!string.IsNullOrEmpty(p.Detail) && p.Detail.Length <= 72, k + ": the detail is missing or too long");
                string t = IncidentRules.TeachingOf(k);
                True(!string.IsNullOrEmpty(t), k + " teaches nothing");
                Paintable(p.Alarm, k + " alarm"); lines++;
                Paintable(p.Detail, k + " detail"); lines++;
                Paintable(t, k + " teaching"); lines++;
                foreach (var r in p.Options)
                {
                    var o = IncidentRules.Answer(p, r, r.ToString());
                    Paintable(o.DebriefLine, k + " debrief/" + r); lines++;
                }
                var ignored = IncidentRules.Answer(p, IncidentResponse.None, null);
                Paintable(ignored.DebriefLine, k + " debrief/ignored"); lines++;
            }
            return "PASS  every incident carries an alarm, a detail, a debrief and a teaching line, and all " + lines +
                   " lines are paintable with the 5x7 atlas";
        }

        /// <summary>Capitals, digits and plain punctuation only -- the monitor's atlas has nothing else.</summary>
        private static void Paintable(string s, string what)
        {
            True(!string.IsNullOrEmpty(s), what + " is empty");
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool ok = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ||
                          c == ' ' || c == '.' || c == ',' || c == '-' || c == '/' || c == ':' ||
                          c == '\'' || c == '(' || c == ')' || c == '#' || c == '*' || c == '>' || c == '%';
                True(ok, what + " has an unpaintable character '" + c + "' in: " + s);
            }
        }
    }
}
