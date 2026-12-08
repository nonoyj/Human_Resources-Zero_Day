using System;
using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Tests
{
    internal static class MonitorRoutingTests
    {
        public static IEnumerable<string> RunAll()
        {
            yield return Check("monitor_tap_never_opens_letter_or_breaks_modal_ownership", MonitorTapOwnership);
            yield return Check("router_routes_monitor_through_the_tested_owner_rule", RouterUsesOwnerRule);
        }

        private static void MonitorTapOwnership()
        {
            True(HudRules.ResolveMonitorTap(false, false, false) == MonitorTapAction.None,
                 "a non-glass tap became a monitor action");
            True(HudRules.ResolveMonitorTap(true, false, false) == MonitorTapAction.TogglePower,
                 "idle monitor tap stopped being its power switch");
            True(HudRules.ResolveMonitorTap(true, true, false) == MonitorTapAction.ReturnToApplicant,
                 "monitor tap on inbox did not return to applicant card");
            True(HudRules.ResolveMonitorTap(true, false, true) == MonitorTapAction.Swallow,
                 "monitor tap leaked through an owned modal");
            True(HudRules.ResolveMonitorTap(true, true, true) == MonitorTapAction.Swallow,
                 "modal ownership did not outrank an inconsistent cached inbox flag");
        }

        private static void RouterUsesOwnerRule()
        {
            string source = System.IO.File.ReadAllText("unity/Assets/Scripts/Game/Interaction/GameInputRouter.cs");
            True(source.Contains("HudRules.ResolveMonitorTap(insideMonitor, bootstrap.InboxOpen"),
                 "the runtime router no longer calls the tested monitor-owner rule");
            True(!source.Contains("if (litAndReadable) bootstrap.ToggleLetter()"),
                 "the retired implicit monitor-to-cover-letter route returned");
            True(source.Contains("if (monitorAction == MonitorTapAction.ReturnToApplicant) { bootstrap.CloseInbox(); return; }"),
                 "inbox glass action no longer switches back to applicant details");
        }

        private static string Check(string name, Action test)
        {
            try { test(); return "PASS  " + name; }
            catch (Exception ex) { return "FAIL  " + name + ": " + ex.Message; }
        }

        private static void True(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }
    }
}
