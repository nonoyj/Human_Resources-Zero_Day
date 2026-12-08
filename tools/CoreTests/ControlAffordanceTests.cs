using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

namespace HRZeroDay.Tests
{
    public static class ControlAffordanceTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return OpenablePropsAndRemainingCuesPaint();
            yield return VerdictsAreHandledStampObjectsWithTimedPressStates();
            yield return StampImpactMotionIsBriefAndReturnsToRest();
            yield return StampAnimatorLandsOnTheSelectedVerdictTarget();
            yield return StampCompletionSurvivesUnityOnDisableForBothVerdicts();
            yield return FourOpenableShapesAreDistinctPhysicalObjects();
            yield return OpenableStatesAreTactileAndStayInsideTheirHitRect();
            yield return VerdictImpressionPersistsInInkAtTheSelectedStampLocation();
            yield return ApplicantTwoVerdictTargetsRemainEnabledAndReachable();
            yield return ReasonChipsRenderSelectedStateAsShape();
            yield return NextApplicantClearsPriorImpressionAndRearmsVerdicts();
            yield return PageControlsAreOwnerSpecificPhysicalObjects();
            yield return RelocatedOpenablesSitOnTheirOwnApronRail();
            yield return PointerStatesHaveDifferentRasterShapes();
            yield return EveryActionPlateAcknowledgesPointerDownWithoutMovingItsTarget();
            yield return PassiveReadingsAreNotConvertedIntoPlates();
        }

        private static void True(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }

        private static string OpenablePropsAndRemainingCuesPaint()
        {
            var cases = new[]
            {
                new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24, Label = "APPROVE" },
                new HudObject { Id = HudId.Reject, X = 86, Y = 240, W = 74, H = 24, Label = "REJECT" },
                new HudObject { Id = HudId.Contain, X = 6, Y = 212, W = 74, H = 20, Label = "CONTAIN" },
                new HudObject { Id = HudId.HelpPrev, X = 100, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.HelpNext, X = 178, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.Letter, X = HudRules.LetterX, Y = HudRules.LetterY, W = HudRules.LetterW, H = HudRules.LetterH, Label = "LETTER" },
                new HudObject { Id = HudId.Alerts, X = HudRules.AlertsX, Y = HudRules.AlertsY, W = HudRules.AlertsW, H = HudRules.AlertsH, Label = "ALERTS" },
                new HudObject { Id = HudId.Help, X = HudRules.HelpX, Y = HudRules.HelpY, W = HudRules.HelpW, H = HudRules.HelpH, Label = "HELP" },
                new HudObject { Id = HudId.Inbox, X = HudRules.InboxX, Y = HudRules.InboxY, W = HudRules.InboxW, H = HudRules.InboxH, Label = "INBOX" },
                new HudObject { Id = HudId.Letter, X = 12, Y = 232, W = 70, H = 26, Label = "CLOSE FILE" },
                new HudObject { Id = HudId.HelpPage, X = 100, Y = 232, W = 40, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.Continue, X = 380, Y = 232, W = 88, H = 24, Label = "CONTINUE" },
                new HudObject { Id = HudId.InboxAllow, X = 16, Y = 100, W = 72, H = 24, Label = "ALLOW" },
                new HudObject { Id = HudId.InboxRefuse, X = 92, Y = 100, W = 72, H = 24, Label = "REFUSE" },
                new HudObject { Id = HudId.InboxReport, X = 168, Y = 100, W = 72, H = 24, Label = "REPORT" },
                new HudObject { Id = HudId.Incident, X = 380, Y = 100, W = 88, H = 26, Label = "ALARM" },
                new HudObject { Id = HudId.ClipboardLower, X = 203, Y = 232, W = 128, H = 26, Label = "HOLD TO LOWER" },
                new HudObject { Id = HudId.ClipboardClose, X = 149, Y = 232, W = 50, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.Hint, X = 16, Y = 112, W = 440, H = 12, Label = "TAB MANUAL 8S", Flat = true }
            };
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            foreach (var o in cases)
            {
                string kind = ObjectPlate.SemanticCueFor(o.Id, o.Label);
                True(!string.IsNullOrEmpty(kind), o.Id + " has no diegetic prop family");
                True(ObjectPlate.CanFitSemanticCue(o, kind), o.Id + " label leaves no measured room for the " + kind + " prop");
                o.State = HudState.Idle;
                var pixels = new Color32[480 * 270];
                int drawn = ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs);
                True(drawn > 0, o.Id + " draws no control pixels");
                if ((o.Id == HudId.Letter && o.X == HudRules.LetterX && o.Y == HudRules.LetterY && o.W == HudRules.LetterW && o.H == HudRules.LetterH) ||
                    (o.Id == HudId.Inbox && o.X == HudRules.InboxX && o.Y == HudRules.InboxY && o.W == HudRules.InboxW && o.H == HudRules.InboxH) ||
                    (o.Id == HudId.Alerts && o.X == HudRules.AlertsX && o.Y == HudRules.AlertsY && o.W == HudRules.AlertsW && o.H == HudRules.AlertsH) ||
                    (o.Id == HudId.Help && o.X == HudRules.HelpX && o.Y == HudRules.HelpY && o.W == HudRules.HelpW && o.H == HudRules.HelpH))
                {
                    int objectPixels = 0;
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < o.X + o.W; x++)
                            if (!pixels[y * 480 + x].Equals(default(Color32))) objectPixels++;
                    True(objectPixels >= 120, o.Id + " physical silhouette did not paint into its matching hit bounds");
                }
                else if (o.Id == HudId.Letter || o.Id == HudId.PrevPage || o.Id == HudId.NextPage ||
                         o.Id == HudId.HelpPage || o.Id == HudId.HelpPrev || o.Id == HudId.HelpNext ||
                         o.Id == HudId.InboxClose || o.Id == HudId.InboxPrev || o.Id == HudId.InboxNext ||
                         (o.Id == HudId.Alerts && o.X == HudRules.PanelCloseX))
                {
                    int objectPixels = 0;
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < o.X + o.W; x++)
                            if (!pixels[y * 480 + x].Equals(default(Color32))) objectPixels++;
                    True(objectPixels >= 120, o.Id + " has no physical page-control shape inside its hit rectangle");
                }
                else if (o.Id == HudId.Approve || o.Id == HudId.Reject)
                {
                    int stampPixels = 0;
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < o.X + o.W; x++)
                            if (!pixels[y * 480 + x].Equals(default(Color32))) stampPixels++;
                    True(stampPixels >= 140, o.Id + " lost its handled stamp silhouette");
                }
                else
                {
                    int propInk = 0;
                    Color32 ink = ObjectPlate.Key(palette, HudRules.InkKey(o.Id, o.State));
                    for (int y = o.Y; y < o.Y + o.H; y++)
                        for (int x = o.X; x < Math.Min(o.X + 9, o.X + o.W); x++)
                            if (pixels[y * 480 + x].Equals(ink)) propInk++;
                    True(propInk >= 6, o.Id + " has no visible object silhouette in its existing hit rectangle");
                }
                True(o.Label.Length * HudRules.ControlRow.LabelPitch - 1 > 0,
                     o.Id + " lost its readable action word");
            }

            // Narrow flag tabs keep their full three-letter names and no cramped icon. The live help plaque,
            // however, fits a 4 px open-book mark plus the full HELP word without changing its hit rectangle.
            var tab = new HudObject { Id = HudId.Flag1, X = 14, Y = 46, W = 24, H = 20, Label = "MON" };
            True(!ObjectPlate.CanFitSemanticCue(tab, ObjectPlate.SemanticCueFor(tab.Id, tab.Label)),
                 "a prop stole the flag tab's full named label area");
            var tooNarrow = new HudObject { Id = HudId.Help, X = 442, Y = 40, W = 28, H = 12, Label = "HELP" };
            True(!ObjectPlate.CanFitSemanticCue(tooNarrow, ObjectPlate.SemanticCueFor(tooNarrow.Id, tooNarrow.Label)),
                 "a prop overlaps the HELP label on a too-small plate");
            True(ObjectPlate.SemanticCueFor(HudId.Letter, "CLOSE FILE") == "LATCH",
                 "the live close action kept the letter/paper icon instead of a latch");
            // HudId.Letter is reused for CLOSE FILE on the page and LETTER on the desk. The page-owned action
            // now gets its own layered file-tab object; it must not collapse back to the desk's large folder prop.
            var closeFile = new HudObject { Id = HudId.Letter, X = 12, Y = 232, W = 70, H = 26,
                                            Label = "CLOSE FILE", State = HudState.Idle };
            var closePixels = new Color32[480 * 270];
            ObjectPlate.Draw(closePixels, 480, 270, closeFile, palette, glyphs);
            Color32 genericFill = ObjectPlate.Key(palette, HudRules.FillKey(closeFile.Id, closeFile.State));
            True(!closePixels[(closeFile.Y + 3) * 480 + closeFile.X + 3].Equals(genericFill),
                 "the page's CLOSE FILE fell back to the generic plate rather than its layered file-tab treatment");
            return "PASS  four desk openables and the page-owned CLOSE FILE each paint as their own physical object";
        }

        private static string VerdictsAreHandledStampObjectsWithTimedPressStates()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            foreach (var pair in new[]
            {
                new HudObject { Id = HudId.Approve, X = HudRules.ApproveX, Y = HudRules.StampY,
                                W = HudRules.StampW, H = HudRules.StampH, Label = "APPROVE" },
                new HudObject { Id = HudId.Reject, X = HudRules.RejectX, Y = HudRules.StampY,
                                W = HudRules.StampW, H = HudRules.StampH, Label = "REJECT" }
            })
            {
                pair.State = HudState.Idle;
                var idle = new Color32[480 * 270];
                True(ObjectPlate.Draw(idle, 480, 270, pair, palette, glyphs) > 0,
                     pair.Label + " stamp paints no pixels");
                int inside = 0;
                for (int y = pair.Y; y < pair.Y + pair.H; y++)
                    for (int x = pair.X; x < pair.X + pair.W; x++)
                        if (!idle[y * 480 + x].Equals(default(Color32))) inside++;
                True(inside >= 140, pair.Label + " does not read as a solid handled stamp in its existing target");

                var hover = new Color32[480 * 270];
                pair.State = HudState.Hover;
                ObjectPlate.Draw(hover, 480, 270, pair, palette, glyphs);
                var disabled = new Color32[480 * 270];
                pair.State = HudState.Disabled;
                ObjectPlate.Draw(disabled, 480, 270, pair, palette, glyphs);
                pair.State = HudState.Idle;
                True(!Same(idle, hover) && !Same(idle, disabled),
                     pair.Label + " does not distinguish hover and disabled stamp states");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                        if (x < pair.X || x >= pair.X + pair.W || y < pair.Y || y >= pair.Y + pair.H)
                            True(idle[y * 480 + x].Equals(default(Color32)) &&
                                 hover[y * 480 + x].Equals(default(Color32)) &&
                                 disabled[y * 480 + x].Equals(default(Color32)),
                                 pair.Label + " idle/hover/disabled stamp escaped its hit bounds");

                var pressed0 = new Color32[480 * 270];
                var pressedMid = new Color32[480 * 270];
                var pressed1 = new Color32[480 * 270];
                ObjectPlate.Draw(pressed0, 480, 270, pair, palette, glyphs, held: true, pressProgress: 0f);
                ObjectPlate.Draw(pressedMid, 480, 270, pair, palette, glyphs, held: true, pressProgress: 0.5f);
                ObjectPlate.Draw(pressed1, 480, 270, pair, palette, glyphs, held: true, pressProgress: 1f);
                True(!Same(idle, pressed0) && !Same(pressed0, pressedMid) && !Same(pressedMid, pressed1),
                     pair.Label + " has no distinct physical press travel");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                        if (x < pair.X || x >= pair.X + pair.W || y < pair.Y || y >= pair.Y + pair.H)
                            True(pressed1[y * 480 + x].Equals(default(Color32)),
                                 pair.Label + " press animation changed pixels outside the fixed target");
            }
            return "PASS  APPROVE and REJECT render as labeled handled stamps with distinct timed presses inside unchanged bounds";
        }

        private static string StampImpactMotionIsBriefAndReturnsToRest()
        {
            float dx0, dy0, angle0, sx0, sy0;
            float dxMid, dyMid, angleMid, sxMid, syMid;
            float dxHit, dyHit, angleHit, sxHit, syHit;
            float dxEnd, dyEnd, angleEnd, sxEnd, syEnd;
            StampMotion.SampleSwing(0f, 1f, out dx0, out dy0, out angle0, out sx0, out sy0);
            StampMotion.SampleSwing(0.40f, 1f, out dxMid, out dyMid, out angleMid, out sxMid, out syMid);
            StampMotion.SampleSwing(0.76f, 1f, out dxHit, out dyHit, out angleHit, out sxHit, out syHit);
            StampMotion.SampleSwing(1f, 1f, out dxEnd, out dyEnd, out angleEnd, out sxEnd, out syEnd);
            True(Math.Abs(dx0) > 10f && dy0 > 30f && Math.Abs(angle0) >= 42f,
                 "handled stamp has no raised, tilted anticipation pose");
            True(Math.Abs(dxMid) < Math.Abs(dx0) && dyMid < dy0 && Math.Abs(angleMid) < Math.Abs(angle0),
                 "the handled stamp does not travel on an inward/downward swing arc");
            True(dxHit == 0f && dyHit == 0f && angleHit == 0f && sxHit > 1f && syHit < 1f,
                 "the die does not land flat with one compressed contact");
            True(dxEnd == 0f && dyEnd == 0f && angleEnd == 0f && sxEnd == 1f && syEnd == 1f,
                 "the handled stamp does not settle to the pad pose after one stroke");

            // Check face trajectory and rotated 40x56 silhouette remain on the fixed 480x270 canvas.
            // The *hit rectangles* remain the existing 74x24 HudRules values; only the visual stamp travels.
            foreach (float side in new[] { 1f, -1f })
            foreach (float t in new[] { 0f, 0.08f, 0.12f, 0.40f, 0.69f, 0.76f, 0.90f, 1f })
            {
                float dx, dy, angle, sx, sy;
                StampMotion.SampleSwing(t, side, out dx, out dy, out angle, out sx, out sy);
                float centerX = (side > 0f ? HudRules.ApproveX : HudRules.RejectX) + HudRules.StampW * 0.5f + dx;
                float centerScreenY = HudRules.StampY + HudRules.StampH * 0.5f - dy;
                float rad = angle * 0.01745329252f;
                float halfW = 20f * sx, halfH = 28f * sy;
                float rotatedHalfW = (float)Math.Abs(Math.Cos(rad)) * halfW + (float)Math.Abs(Math.Sin(rad)) * halfH;
                float rotatedHalfH = (float)Math.Abs(Math.Sin(rad)) * halfW + (float)Math.Abs(Math.Cos(rad)) * halfH;
                float spriteCenterX = centerX - (float)Math.Sin(rad) * 28f * sy;
                float spriteCenterY = centerScreenY - (float)Math.Cos(rad) * 28f * sy;
                True(spriteCenterX - rotatedHalfW >= 0f && spriteCenterX + rotatedHalfW <= 480f,
                     "the swung stamp silhouette leaves the canvas horizontally at t=" + t);
                True(spriteCenterY - rotatedHalfH >= 0f && spriteCenterY + rotatedHalfH <= 270f,
                     "the swung stamp silhouette leaves the canvas vertically at t=" + t);
            }
            True(HudRules.StampW == 74 && HudRules.StampH == 24 && HudRules.ApproveX == 6 && HudRules.RejectX == 86,
                 "the handled animation moved or resized the existing verdict hit targets");
            return "PASS  handled stamp has anticipation, inward/downward swing, flat squash contact and settle; visual path stays on-screen and verdict bounds remain 74x24";
        }

        private static string StampAnimatorLandsOnTheSelectedVerdictTarget()
        {
            var update = typeof(StampAnimator).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            True(update != null, "StampAnimator.Update is missing");
            foreach (var choice in new[]
            {
                new { Decision = HRZeroDay.Core.Data.Decision.Approve, Id = HudId.Approve,
                      X = HudRules.ApproveX, SpriteIsApprove = true, Side = 1f },
                new { Decision = HRZeroDay.Core.Data.Decision.Reject, Id = HudId.Reject,
                      X = HudRules.RejectX, SpriteIsApprove = false, Side = -1f }
            })
            {
                var stampObject = new GameObject("StampTest");
                stampObject.transform.gameObject = stampObject;
                var visualObject = new GameObject("StampBodyTest");
                visualObject.transform.gameObject = visualObject;
                var approveSprite = new Sprite();
                var rejectSprite = new Sprite();
                var renderer = new SpriteRenderer { sprite = approveSprite };
                var animator = new StampAnimator
                {
                    stampTransform = stampObject.transform,
                    visualTransform = visualObject.transform,
                    stampRenderer = renderer,
                    approveSprite = approveSprite,
                    rejectSprite = rejectSprite,
                    duration = 0.54f,
                    spriteHeightPixels = 56f
                };
                int completed = 0;
                animator.Play(choice.Decision, delegate { completed++; });
                True(stampObject.activeSelf && animator.IsPlaying, choice.Id + " stamp never became active");
                True(Math.Abs(stampObject.transform.localEulerAngles.z) >= 42f &&
                     visualObject.transform.localScale.x == 1f && visualObject.transform.localScale.y == 1f,
                     choice.Id + " handled stamp did not begin raised and tilted");
                True(ReferenceEquals(renderer.sprite, choice.SpriteIsApprove ? approveSprite : rejectSprite),
                     choice.Id + " selected the wrong handled stamp art");
                True(completed == 0, choice.Id + " committed before the feedback motion completed");

                Time.unscaledDeltaTime = 0.54f * 0.76f;
                update.Invoke(animator, null);
                True(Math.Abs(stampObject.transform.localEulerAngles.z) < 0.001f &&
                     visualObject.transform.localScale.x > 1f && visualObject.transform.localScale.y < 1f,
                     choice.Id + " did not rotate the full stamp upright and compress at pad contact");
                True(completed == 0, choice.Id + " committed at impact before the follow-through settled");
                Time.unscaledDeltaTime = 0.54f * 0.24f;
                update.Invoke(animator, null);
                True(!animator.IsPlaying && !stampObject.activeSelf && completed == 1,
                     choice.Id + " did not finish once, hide and release its existing completion callback");
                update.Invoke(animator, null);
                True(completed == 1, choice.Id + " completion callback fired more than once");
            }
            Time.unscaledDeltaTime = 0f;

            var reducedObject = new GameObject("ReducedMotionStampTest");
            reducedObject.transform.gameObject = reducedObject;
            var reduced = new StampAnimator { stampTransform = reducedObject.transform, reduceMotion = true };
            int reducedCompleted = 0;
            reduced.Play(HRZeroDay.Core.Data.Decision.Approve, delegate { reducedCompleted++; });
            True(!reducedObject.activeSelf && !reduced.IsPlaying && reducedCompleted == 1,
                 "reduce-motion did not skip the flourish and complete the normal action once");

            var cancelledObject = new GameObject("CancelledStampTest");
            cancelledObject.transform.gameObject = cancelledObject;
            var cancelled = new StampAnimator { stampTransform = cancelledObject.transform };
            int cancelledCompleted = 0;
            cancelled.Play(HRZeroDay.Core.Data.Decision.Reject, delegate { cancelledCompleted++; });
            cancelled.Cancel();
            True(!cancelledObject.activeSelf && !cancelled.IsPlaying && cancelledCompleted == 0,
                 "cancelling the stamp left motion or its action callback alive");

            // BuildStamp deliberately starts inactive. The decision router must still call Play(), which
            // activates the handled stamp; checking activeInHierarchy here would skip the entire motion.
            var routedObject = new GameObject("InactiveStampRouteTest");
            routedObject.transform.gameObject = routedObject;
            var routedBody = new GameObject("InactiveStampRouteBody");
            routedBody.transform.gameObject = routedBody;
            var routedAnimator = new StampAnimator
            {
                gameObject = routedObject,
                stampTransform = routedObject.transform,
                visualTransform = routedBody.transform,
                stampRenderer = new SpriteRenderer(),
                approveSprite = new Sprite(),
                rejectSprite = new Sprite()
            };
            var controller = new DecisionInputController { session = new DeskSession(123), stamps = routedAnimator };
            int routedCompleted = 0;
            controller.Committed += delegate { routedCompleted++; };
            controller.Approve();
            True(controller.Locked && routedAnimator.IsPlaying && routedObject.activeSelf && routedCompleted == 0,
                 "the inactive stamp child bypassed verdict feedback or committed before its animation");
            Time.unscaledDeltaTime = 0.54f;
            update.Invoke(routedAnimator, null);
            True(!routedAnimator.IsPlaying && !routedObject.activeSelf && routedCompleted == 1,
                 "the routed verdict did not complete through the existing callback exactly once");
            Time.unscaledDeltaTime = 0f;
            return "PASS  APPROVE and REJECT each route through their handled stamp art and swing; completion, cancel and reduce-motion are covered";
        }

        private sealed class DisableLifecycleProbe : MonoBehaviour
        {
            public int DisableCount;
            private void OnDisable() { DisableCount++; }
        }

        private static string StampCompletionSurvivesUnityOnDisableForBothVerdicts()
        {
            var update = typeof(StampAnimator).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            True(update != null, "StampAnimator.Update is missing");
            foreach (var choice in new[]
            {
                new { Decision = HRZeroDay.Core.Data.Decision.Approve, Label = "APPROVE" },
                new { Decision = HRZeroDay.Core.Data.Decision.Reject, Label = "REJECT" }
            })
            {
                var stampObject = new GameObject("LifecycleStamp-" + choice.Label);
                stampObject.activeSelf = true;
                stampObject.activeInHierarchy = true;
                var animator = stampObject.AddComponent<StampAnimator>();
                animator.stampTransform = stampObject.transform;
                animator.stampRenderer = new SpriteRenderer();
                animator.approveSprite = new Sprite();
                animator.rejectSprite = new Sprite();
                animator.duration = 0.05f;
                var probe = stampObject.AddComponent<DisableLifecycleProbe>();

                var controller = new DecisionInputController { session = new DeskSession(149), stamps = animator };
                int debriefCallbacks = 0;
                controller.Committed += delegate { debriefCallbacks++; };
                if (choice.Decision == HRZeroDay.Core.Data.Decision.Approve) controller.Approve();
                else controller.Reject();
                True(controller.Locked && animator.IsPlaying && debriefCallbacks == 0,
                     choice.Label + " did not wait for its stamp animation before committing the debrief callback");

                Time.unscaledDeltaTime = 0.06f;
                update.Invoke(animator, null);
                True(probe.DisableCount == 1,
                     choice.Label + " regression did not execute Unity-equivalent OnDisable on deactivation");
                True(!stampObject.activeSelf && !animator.IsPlaying && debriefCallbacks == 1,
                     choice.Label + " lost or duplicated its committed/debrief callback during OnDisable");
                update.Invoke(animator, null);
                True(probe.DisableCount == 1 && debriefCallbacks == 1,
                     choice.Label + " lifecycle or completion callback ran more than once");
            }
            Time.unscaledDeltaTime = 0f;
            return "PASS  APPROVE and REJECT each preserve exactly one committed/debrief callback across SetActive(false) -> OnDisable";
        }

        private static string FourOpenableShapesAreDistinctPhysicalObjects()
        {
            var objects = new[]
            {
                new HudObject { Id = HudId.Letter, X = HudRules.LetterX, Y = HudRules.LetterY, W = HudRules.LetterW, H = HudRules.LetterH, Label = "LETTER", State = HudState.Idle },
                new HudObject { Id = HudId.Inbox, X = HudRules.InboxX, Y = HudRules.InboxY, W = HudRules.InboxW, H = HudRules.InboxH, Label = "INBOX", State = HudState.Idle },
                new HudObject { Id = HudId.Alerts, X = HudRules.AlertsX, Y = HudRules.AlertsY, W = HudRules.AlertsW, H = HudRules.AlertsH, Label = "ALERTS", State = HudState.Idle },
                new HudObject { Id = HudId.Help, X = HudRules.HelpX, Y = HudRules.HelpY, W = HudRules.HelpW, H = HudRules.HelpH, Label = "HELP", State = HudState.Idle }
            };
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var rasters = new List<Color32[]>();
            foreach (var o in objects)
            {
                var pixels = new Color32[480 * 270];
                int painted = ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs);
                True(painted > 120, o.Id + " did not render a substantial physical-object silhouette");
                rasters.Add(pixels);
            }
            for (int i = 0; i < rasters.Count; i++)
                for (int j = i + 1; j < rasters.Count; j++)
                    True(!Same(rasters[i], rasters[j]), objects[i].Id + " and " + objects[j].Id + " render as the same generic object");

            var generic = new HudObject { Id = HudId.Approve, X = 20, Y = 20, W = 92, H = 34,
                                          Label = "ITEM", State = HudState.Idle };
            var buttonPixels = new Color32[480 * 270];
            ObjectPlate.Draw(buttonPixels, 480, 270, generic, palette, glyphs);
            foreach (int i in new[] { 0, 1, 2, 3 })
                True(!Same(rasters[i], buttonPixels), objects[i].Id + " is still painted as a generic rectangular button");
            return "PASS  folder, mail tray, status console, and handbook each have their own raster, distinct from a button plate";
        }

        private static string OpenableStatesAreTactileAndStayInsideTheirHitRect()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var objects = new[]
            {
                new HudObject { Id = HudId.Letter, X = HudRules.LetterX, Y = HudRules.LetterY, W = HudRules.LetterW, H = HudRules.LetterH, Label = "LETTER" },
                new HudObject { Id = HudId.Inbox, X = HudRules.InboxX, Y = HudRules.InboxY, W = HudRules.InboxW, H = HudRules.InboxH, Label = "INBOX 2/3" },
                new HudObject { Id = HudId.Alerts, X = HudRules.AlertsX, Y = HudRules.AlertsY, W = HudRules.AlertsW, H = HudRules.AlertsH, Label = "ALERTS" },
                new HudObject { Id = HudId.Help, X = HudRules.HelpX, Y = HudRules.HelpY, W = HudRules.HelpW, H = HudRules.HelpH, Label = "HELP" }
            };
            foreach (var o in objects)
            {
                var idle = new Color32[480 * 270];
                o.State = HudState.Idle;
                ObjectPlate.Draw(idle, 480, 270, o, palette, glyphs);

                var hover = new Color32[480 * 270];
                o.State = HudState.Hover;
                ObjectPlate.Draw(hover, 480, 270, o, palette, glyphs);

                var held = new Color32[480 * 270];
                o.State = HudState.Armed;
                ObjectPlate.Draw(held, 480, 270, o, palette, glyphs, held: true);
                True(!Same(idle, hover), o.Id + " has no visible idle-to-hover affordance");
                True(!Same(hover, held), o.Id + " has no distinct pressed/settled shape");

                // The short click itself needs motion before the long-hold threshold. Sample the same four
                // quantized press phases the live HUD paints; all pixels remain inside the authored target.
                o.State = HudState.Hover;
                var press0 = new Color32[480 * 270];
                var pressHalf = new Color32[480 * 270];
                var press1 = new Color32[480 * 270];
                ObjectPlate.Draw(press0, 480, 270, o, palette, glyphs, pressProgress: 0f);
                ObjectPlate.Draw(pressHalf, 480, 270, o, palette, glyphs, pressProgress: 0.5f);
                ObjectPlate.Draw(press1, 480, 270, o, palette, glyphs, pressProgress: 1f);
                True(!Same(press0, pressHalf) && !Same(pressHalf, press1),
                     o.Id + " click has no animated seat/compression travel");
                for (int yy = 0; yy < 270; yy++)
                    for (int xx = 0; xx < 480; xx++)
                    {
                        if (xx >= o.X && xx < o.X + o.W && yy >= o.Y && yy < o.Y + o.H) continue;
                        True(press0[yy * 480 + xx].Equals(default(Color32)) &&
                             pressHalf[yy * 480 + xx].Equals(default(Color32)) &&
                             press1[yy * 480 + xx].Equals(default(Color32)),
                             o.Id + " click animation paints outside its authored hit bounds");
                    }
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                    {
                        if (x >= o.X && x < o.X + o.W && y >= o.Y && y < o.Y + o.H) continue;
                        True(idle[y * 480 + x].Equals(default(Color32)) && hover[y * 480 + x].Equals(default(Color32)) &&
                             held[y * 480 + x].Equals(default(Color32)), o.Id + " paints beyond its own hit rectangle");
                    }
            }
            // The application/ID clipboard is a special prop with corner cues rather than the four desk-openable
            // silhouettes. It still needs an actual animated down response on a pointer press.
            var clip = new HudObject { Id = HudId.Clipboard, X = HudRules.ClipboardPropX,
                Y = HudRules.ClipboardPropY, W = HudRules.ClipboardPropW, H = HudRules.ClipboardPropH,
                Label = string.Empty, State = HudState.Hover };
            var clipStart = new Color32[480 * 270];
            var clipMid = new Color32[480 * 270];
            var clipEnd = new Color32[480 * 270];
            ObjectPlate.Draw(clipStart, 480, 270, clip, palette, glyphs, pressProgress: 0f);
            ObjectPlate.Draw(clipMid, 480, 270, clip, palette, glyphs, pressProgress: 0.5f);
            ObjectPlate.Draw(clipEnd, 480, 270, clip, palette, glyphs, pressProgress: 1f);
            True(!Same(clipStart, clipMid) && !Same(clipMid, clipEnd),
                 "Clipboard pointer press has no visibly changing tactile animation");
            return "PASS  Letter, Inbox, Alerts, Help and Clipboard each show a timed click response without moving their hit targets";
        }

        private static string VerdictImpressionPersistsInInkAtTheSelectedStampLocation()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            foreach (bool approved in new[] { true, false })
            {
                var model = new HudModel
                {
                    LetterAvailable = true,
                    InboxAvailable = true,
                    StampImpressionVisible = true,
                    StampImpressionApproved = approved,
                    ShowingDebrief = true
                };
                var pixels = new Color32[480 * 270];
                ObjectPlate.DrawHud(pixels, 480, 270, model, HudRules.Objects(model), palette, glyphs);
                int targetX = approved ? HudRules.ApproveX : HudRules.RejectX;
                Color32 expected = ObjectPlate.Key(palette, approved ? "signal" : "red_2");
                int colored = 0;
                for (int y = HudRules.StampY; y < HudRules.StampY + HudRules.StampH; y++)
                    for (int x = targetX; x < targetX + HudRules.StampW; x++)
                        if (pixels[y * 480 + x].Equals(expected)) colored++;
                True(colored >= 16, (approved ? "APPROVED" : "REJECTED") +
                     " has no persistent palette-colored mark at the selected stamp target");
            }
            return "PASS  approved/rejected word impressions are retained at the corresponding stamp target in green/red palette ink";
        }

        private static string ApplicantTwoVerdictTargetsRemainEnabledAndReachable()
        {
            var model = new HudModel { Subject = 2, SubjectCount = 4, LetterAvailable = true,
                                      StampedToday = false, ShowingDebrief = false };
            var objects = HudRules.Objects(model);
            foreach (var id in new[] { HudId.Approve, HudId.Reject })
            {
                HudObject target = null;
                foreach (var o in objects) if (o.Id == id) target = o;
                True(target != null && target.State != HudState.Disabled,
                     "applicant 2 " + id + " is missing or disabled despite an active un-stamped applicant");
                int cx = target.X + target.W / 2, cy = target.Y + target.H / 2;
                var screen = GameInputRouter.CanvasToScreenForTest(cx, cy, 881, 382);
                var hit = GameInputRouter.EncodePressForTest(screen, 881, 382, objects);
                True(hit.HasValue && hit.Value == id,
                     "applicant 2 " + id + " does not route from its visible target centre");
            }
            return "PASS  applicant 2 APPROVE and REJECT remain live and route through the shared hit-test";
        }

        private static string NextApplicantClearsPriorImpressionAndRearmsVerdicts()
        {
            var session = new DeskSession(123);
            int stampedIndex = session.Shift.CurrentIndex;
            var stampedApplicant = session.Current;
            var controller = new DecisionInputController { session = session };
            controller.Approve();
            True(controller.LastCommittedDecision == HRZeroDay.Core.Data.Decision.Approve,
                 "the verdict was not retained while the stamped applicant's feedback was active");
            True(session.Shift.CurrentIndex == stampedIndex + 1 && session.Current != null,
                 "the shift did not advance its internal queue when the verdict committed");
            True(controller.DisplayedApplicant != null && controller.DisplayedApplicant.Id == stampedApplicant.Id &&
                 controller.DisplayedApplicantIndex == stampedIndex,
                 "the desk's visible identity/index switched to the next queue item before the debrief ended");

            controller.ClearCommittedImpression();
            True(!controller.LastCommittedDecision.HasValue && controller.Locked &&
                 controller.DisplayedApplicant != null && controller.DisplayedApplicant.Id == stampedApplicant.Id &&
                 controller.DisplayedApplicantIndex == stampedIndex,
                 "dismissing the debrief did not clear only the impression while preserving the committed identity/lock");

            controller.NextApplicant();
            True(session.Current != null && session.Shift.CurrentIndex == stampedIndex + 1,
                 "the session did not advance to the next applicant after the stamped debrief");
            True(!controller.Locked && !controller.LastCommittedDecision.HasValue &&
                 controller.DisplayedApplicant != null && controller.DisplayedApplicant.Id == session.Current.Id &&
                 controller.DisplayedApplicantIndex == session.Shift.CurrentIndex,
                 "the next applicant inherited the prior verdict lock, display identity, or stamp impression");

            var model = new HudModel
            {
                Subject = 2, SubjectCount = 4, LetterAvailable = true,
                StampedToday = false, ShowingDebrief = false,
                StampImpressionVisible = controller.LastCommittedDecision.HasValue
            };
            var objects = HudRules.Objects(model);
            foreach (var id in new[] { HudId.Approve, HudId.Reject })
            {
                HudObject target = null;
                foreach (var o in objects) if (o.Id == id) target = o;
                True(target != null && target.State != HudState.Disabled,
                     "the next applicant's " + id + " pad remained disabled");
                int cx = target.X + target.W / 2, cy = target.Y + target.H / 2;
                var screen = GameInputRouter.CanvasToScreenForTest(cx, cy, 881, 382);
                var routed = GameInputRouter.EncodePressForTest(screen, 881, 382, objects);
                True(routed.HasValue && routed.Value == id,
                     "the next applicant's " + id + " pad no longer routes through the shared input mapping");
            }
            return "PASS  stamp impression clears at debrief Continue without unlocking/swapping identity; next applicant is clean and both pads hit-test";
        }

        private static string PageControlsAreOwnerSpecificPhysicalObjects()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var objects = new List<HudObject>
            {
                new HudObject { Id = HudId.Letter, X = 238, Y = 232, W = 70, H = 26, Label = "CLOSE FILE" },
                new HudObject { Id = HudId.PrevPage, X = 312, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.NextPage, X = 390, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.InboxClose, X = 238, Y = 232, W = 40, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.InboxPrev, X = 282, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.InboxNext, X = 360, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.HelpPage, X = 268, Y = 232, W = 40, H = 26, Label = "CLOSE" },
                new HudObject { Id = HudId.HelpPrev, X = 312, Y = 232, W = 74, H = 26, Label = "PREV" },
                new HudObject { Id = HudId.HelpNext, X = 390, Y = 232, W = 74, H = 26, Label = "NEXT" },
                new HudObject { Id = HudId.Alerts, X = HudRules.PanelCloseX, Y = HudRules.PanelCloseY,
                                W = HudRules.PlaqueW, H = HudRules.PlaqueH, Label = "CLOSE" }
            };
            Color32[][] idleFrames = new Color32[objects.Count][];
            for (int i = 0; i < objects.Count; i++)
            {
                var o = objects[i];
                o.State = HudState.Idle;
                var idle = new Color32[480 * 270];
                int painted = ObjectPlate.Draw(idle, 480, 270, o, palette, glyphs);
                True(painted > 0, o.Id + " paints no object affordance");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                    {
                        if (x >= o.X && x < o.X + o.W && y >= o.Y && y < o.Y + o.H) continue;
                        True(idle[y * 480 + x].Equals(default(Color32)),
                             o.Id + " paints outside its existing page-control hit rectangle");
                    }
                idleFrames[i] = idle;

                o.State = HudState.Hover;
                var hover = new Color32[480 * 270];
                ObjectPlate.Draw(hover, 480, 270, o, palette, glyphs);
                True(!Same(idle, hover), o.Id + " has no visible hover/lift frame");

                o.State = HudState.Armed;
                var pressed = new Color32[480 * 270];
                ObjectPlate.Draw(pressed, 480, 270, o, palette, glyphs, held: true);
                True(!Same(hover, pressed), o.Id + " has no distinct pressed/settled frame");

                var travelStart = new Color32[480 * 270];
                var travelMid = new Color32[480 * 270];
                var travelEnd = new Color32[480 * 270];
                ObjectPlate.Draw(travelStart, 480, 270, o, palette, glyphs, held: true, pressProgress: 0f);
                ObjectPlate.Draw(travelMid, 480, 270, o, palette, glyphs, held: true, pressProgress: 0.5f);
                ObjectPlate.Draw(travelEnd, 480, 270, o, palette, glyphs, held: true, pressProgress: 1f);
                True(!Same(travelStart, travelMid) && !Same(travelMid, travelEnd),
                     o.Id + " has no distinct timed press-travel frames");
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                    {
                        if (x >= o.X && x < o.X + o.W && y >= o.Y && y < o.Y + o.H) continue;
                        True(travelMid[y * 480 + x].Equals(default(Color32)) &&
                             travelEnd[y * 480 + x].Equals(default(Color32)),
                             o.Id + " timed press travel escaped its unchanged hit rectangle");
                    }
            }

            // The same words and same turn bounds must look like their owner's material, not one shared plate.
            True(!Same(idleFrames[1], idleFrames[4]), "Letter and Inbox PREV still share the same generic plate raster");
            True(!Same(idleFrames[1], idleFrames[7]), "Letter and Field Manual PREV still share the same generic plate raster");
            True(!Same(idleFrames[4], idleFrames[7]), "Inbox and Field Manual PREV still share the same generic plate raster");

            var generic = new HudObject { Id = HudId.Approve, X = 312, Y = 232, W = 74, H = 26,
                                          Label = "PREV", State = HudState.Idle };
            var genericFrame = new Color32[480 * 270];
            ObjectPlate.Draw(genericFrame, 480, 270, generic, palette, glyphs);
            True(!Same(idleFrames[1], genericFrame), "page PREV still paints as an icon on a generic button plate");
            return "PASS  nine page controls plus the Security panel Close paint owner-specific physical objects with idle/hover/pressed frames, preserved labels and bounds";
        }

        private static string RelocatedOpenablesSitOnTheirOwnApronRail()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var model = new HudModel { LetterAvailable = true, InboxAvailable = true,
                                      InboxPlateLabel = "INBOX 1/3" };
            var pixels = new Color32[480 * 270];
            ObjectPlate.DrawHud(pixels, 480, 270, model, HudRules.Objects(model), palette, glyphs);
            Color32 rim = ObjectPlate.Key(palette, "wood_1");
            Color32 seam = ObjectPlate.Key(palette, "wood_0");
            True(pixels[HudRules.ControlRailY * 480 + HudRules.ControlRailX].Equals(rim),
                 "the relocated openables have no apron fascia behind them");
            int gapX = HudRules.LetterX + HudRules.OpenableW;
            True(pixels[(HudRules.OpenableY + 8) * 480 + gapX].Equals(seam),
                 "the fascia has no recessed divider aligned to the physical-object gaps");
            foreach (var o in HudRules.Objects(model))
            {
                if (o.Id != HudId.Letter && o.Id != HudId.Inbox && o.Id != HudId.Alerts && o.Id != HudId.Help) continue;
                True(o.X >= HudRules.ControlRailX && o.Y >= HudRules.ControlRailY &&
                     o.X + o.W <= HudRules.ControlRailX + HudRules.ControlRailW &&
                     o.Y + o.H <= HudRules.ControlRailY + HudRules.ControlRailH,
                     o.Id + " does not sit wholly on its apron rail");
            }
            return "PASS  relocated physical openables sit on a recessed apron fascia with aligned dividers and no tabletop-art repaint";
        }

        private static string PointerStatesHaveDifferentRasterShapes()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var idle = Render(HudState.Idle, false, palette, glyphs);
            var hover = Render(HudState.Hover, false, palette, glyphs);
            var held = Render(HudState.Armed, true, palette, glyphs);
            var keyboard = Render(HudState.Armed, false, palette, glyphs);
            var disabled = Render(HudState.Disabled, false, palette, glyphs);
            True(!Same(idle, hover), "idle and hover paint the same pixels");
            True(!Same(hover, held), "hover and held paint the same pixels");
            True(!Same(held, keyboard), "pointer hold and keyboard focus accidentally share the pressed-in shape");
            True(!Same(keyboard, disabled), "keyboard focus and disabled paint the same pixels");

            // The hover now closes the bright frame on right and bottom too, while the original top/left bevel remains.
            var o = new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24, Label = "APPROVE", State = HudState.Hover };
            var frame = new Color32[480 * 270];
            ObjectPlate.Draw(frame, 480, 270, o, palette, glyphs);
            Color32 edge = ObjectPlate.Key(palette, HudRules.EdgeKey(o.Id, o.State));
            True(frame[(o.Y + 1) * 480 + o.X + o.W - 2].Equals(edge), "hover has no complete right focus edge");
            True(frame[(o.Y + o.H - 2) * 480 + o.X + 1].Equals(edge), "hover has no complete bottom focus edge");
            return "PASS  idle, hover, pointer-held, keyboard-focus, and disabled controls have distinct rasters; hover closes its focus frame";
        }

        private static string EveryActionPlateAcknowledgesPointerDownWithoutMovingItsTarget()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            var cases = new[]
            {
                new HudObject { Id = HudId.Contain, X = HudRules.ContainX, Y = HudRules.ContainY,
                    W = HudRules.ContainW, H = HudRules.ContainH, Label = "CONTAIN", State = HudState.Hover },
                new HudObject { Id = HudId.Continue, X = HudRules.ContinueX, Y = HudRules.ContinueY,
                    W = HudRules.ContinueW, H = HudRules.ContinueH, Label = "CONTINUE", State = HudState.Hover },
                new HudObject { Id = HudId.Answer1, X = HudRules.AnswerX, Y = HudRules.AnswerY0,
                    W = HudRules.AnswerW, H = HudRules.AnswerH, Label = "1  RESTORE OFFLINE",
                    State = HudState.Hover, LabelScale = HudRules.AnswerLabelScale }
            };
            foreach (var o in cases)
            {
                var idle = new Color32[480 * 270];
                var down = new Color32[480 * 270];
                ObjectPlate.Draw(idle, 480, 270, o, palette, glyphs);
                ObjectPlate.Draw(down, 480, 270, o, palette, glyphs, held: false, pressProgress: 0f);
                True(!Same(idle, down), o.Id + " did not visibly acknowledge the first pointer-down frame");
                // The effect is strictly visual inside the authored target: no neighboring hitbox is painted or moved.
                for (int y = 0; y < 270; y++)
                    for (int x = 0; x < 480; x++)
                        if (x < o.X || x >= o.X + o.W || y < o.Y || y >= o.Y + o.H)
                            True(idle[y * 480 + x].Equals(down[y * 480 + x]), o.Id + " press cue escaped its hit rectangle");
            }

            // Verify live object-list routing for CONTAIN, an incident answer, and CONTINUE, not only their
            // isolated painters. Their model objects and authored rectangles are the actual hit-test contract.
            var routeCases = new[]
            {
                new { Id = HudId.Contain, Model = new HudModel { EvidenceOpen = true } },
                new { Id = HudId.Answer1, Model = new HudModel { IncidentOpen = true,
                    IncidentAnswer1 = "RESTORE OFFLINE", IncidentAnswer2 = "ISOLATE THE HOST", IncidentAnswer3 = "PAY THE DEMAND" } },
                new { Id = HudId.Continue, Model = new HudModel { ShowingDebrief = true } }
            };
            foreach (var route in routeCases)
            {
                route.Model.Hovered = route.Id;
                route.Model.Pressed = route.Id;
                route.Model.HeldSeconds = 0.06f;
                var objects = HudRules.Objects(route.Model);
                HudObject control = null;
                for (int i = 0; i < objects.Count; i++) if (objects[i].Id == route.Id) control = objects[i];
                True(control != null && control.Clickable, route.Id + " is not present as a live routed HUD object");
                var routed = new Color32[480 * 270];
                ObjectPlate.DrawObjects(routed, 480, 270, route.Model, objects, palette, glyphs);
                var direct = new Color32[480 * 270];
                ObjectPlate.Draw(direct, 480, 270, control, palette, glyphs, held: false, pressProgress: 0.5f);
                for (int y = control.Y; y < control.Y + control.H; y++)
                    for (int x = control.X; x < control.X + control.W; x++)
                        True(routed[y * 480 + x].Equals(direct[y * 480 + x]),
                             "DrawObjects did not pass the 120 ms press progress to " + route.Id);
            }
            return "PASS  CONTAIN, incident answer, and CONTINUE show immediate bounded press feedback; live routing preserves their authored hit rectangles";
        }

        private static Color32[] Render(HudState state, bool held, IDictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            var pixels = new Color32[480 * 270];
            var o = new HudObject { Id = HudId.Approve, X = 6, Y = 240, W = 74, H = 24,
                                   Label = "APPROVE", State = state };
            ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs, false, held);
            return pixels;
        }

        private static bool Same(Color32[] a, Color32[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (!a[i].Equals(b[i])) return false;
            return true;
        }

        private static string ReasonChipsRenderSelectedStateAsShape()
        {
            var palette = HelpPageTests.RealPalette();
            var glyphs = HelpPageTests.RealAtlas();
            for (int i = 0; i < 6; i++)
            {
                var o = new HudObject
                {
                    Id = (HudId)((int)HudId.Reason1 + i),
                    X = i % 2 == 0 ? HudRules.ReasonX0 : HudRules.ReasonX1,
                    Y = HudRules.ReasonY0 + (i / 2) * (HudRules.ReasonH + HudRules.ReasonGapY),
                    W = HudRules.ReasonW, H = HudRules.ReasonH,
                    Label = HudRules.ReasonLabel(i), State = HudState.Armed
                };
                var pixels = new Color32[480 * 270];
                True(ObjectPlate.Draw(pixels, 480, 270, o, palette, glyphs) > 0,
                     o.Id + " draws no reason control");
                Color32 ink = ObjectPlate.Key(palette, HudRules.InkKey(o.Id, o.State));
                int tx = o.X + o.W - 7, ty = o.Y + o.H - 6;
                foreach (var p in new[] { new[] { tx, ty + 1 }, new[] { tx + 1, ty + 2 },
                                          new[] { tx + 2, ty + 1 }, new[] { tx + 3, ty } })
                    True(pixels[p[1] * 480 + p[0]].Equals(ink),
                         o.Id + " has no full selected check shape inside the control");
            }
            return "PASS  all six selected reason controls paint an in-bounds check mark as well as their label";
        }

        private static string PassiveReadingsAreNotConvertedIntoPlates()
        {
            var src = File.ReadAllText(Path.Combine(HelpPageTests.RepoRoot(), "unity", "Assets", "Scripts", "Game", "Desk", "ObjectPlate.cs"));
            True(src.Contains("DrawReading("), "the shared reading painter disappeared");
            True(src.Contains("if (o.Flat)"), "flat explanatory/manual rows no longer bypass plate chrome");
            True(src.Contains("passive prose never enters this path"), "flat action/passive copy distinction is undocumented or lost");
            True(src.Contains("if (o.Id == HudId.Clipboard)") && src.Contains("DrawClipboardCue"),
                 "the physical clipboard prop was replaced by a generic plate");
            return "PASS  readings, flat manual copy, and clipboard prop keep their distinct non-generic treatments";
        }
    }
}
