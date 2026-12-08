// HR//0D -- Personnel ledger page (A24, v168). Content is generated from the existing hired roster.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Desk
{
    public static class StaffPage
    {
        public static List<string> Lines(HudModel model)
        {
            var lines = new List<string>();
            AddWrapped(lines, "PERSONNEL LEDGER");
            lines.Add(string.Empty);
            AddWrapped(lines, "ACTIVE STAFF: " + (model == null ? 0 : model.StaffCount));
            lines.Add(string.Empty);
            if (model == null || model.StaffCount == 0)
            {
                AddWrapped(lines, "NO HIRED EMPLOYEES ON THE ROSTER.");
                AddWrapped(lines, "APPROVE AN APPLICANT TO ADD STAFF.");
                return lines;
            }
            AddWrapped(lines, "FILE " + (model.StaffIndex + 1) + "/" + model.StaffCount);
            AddWrapped(lines, "NAME: " + (model.StaffName ?? "EMPLOYEE"));
            AddWrapped(lines, "ROLE: " + (model.StaffRole ?? "ROLE NOT LISTED"));
            AddWrapped(lines, "TRUST COST TO FIRE: " + model.StaffTrustCost);
            if (!string.IsNullOrEmpty(model.StaffReceipt)) AddWrapped(lines, model.StaffReceipt);
            else if (model.StaffCanFire) AddWrapped(lines, "ONE DISMISSAL PER DAY.");
            else AddWrapped(lines, "TODAY'S DISMISSAL IS USED.");
            return lines;
        }

        private static void AddWrapped(List<string> lines, string text)
        {
            var wrapped = TextWrap.Wrap(text ?? string.Empty, HelpPage.Cols);
            if (wrapped.Count == 0) lines.Add(string.Empty);
            else lines.AddRange(wrapped);
        }

    }
}
