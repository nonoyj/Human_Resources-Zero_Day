// HR//0D -- Personnel ledger page (A24, v169). Copy is organized as a working dossier, not a debug dump.
using System.Collections.Generic;
using HRZeroDay.Core.Rules;

namespace HRZeroDay.Game.Desk
{
    public static class StaffPage
    {
        public static List<string> Lines(HudModel model)
        {
            var lines = new List<string>();
            int count = model == null ? 0 : model.StaffCount;
            AddWrapped(lines, "PERSONNEL LEDGER");
            lines.Add(string.Empty);
            AddWrapped(lines, "ACTIVE STAFF: " + count);
            if (count == 0)
            {
                lines.Add(string.Empty);
                AddWrapped(lines, "NO EMPLOYEE FILES ON THE ROSTER.");
                AddWrapped(lines, "APPROVE AN APPLICANT TO OPEN A FILE.");
                return lines;
            }

            AddWrapped(lines, "EMPLOYEE FILE " + (model.StaffIndex + 1) + " / " + count);
            AddWrapped(lines, "NAME: " + (model.StaffName ?? "EMPLOYEE"));
            AddWrapped(lines, "ROLE: " + (model.StaffRole ?? "ROLE NOT LISTED"));
            lines.Add(string.Empty);
            AddWrapped(lines, "FIRE COST: " + model.StaffTrustCost + " TRUST");
            if (!string.IsNullOrEmpty(model.StaffReceipt)) AddWrapped(lines, model.StaffReceipt);
            else if (model.StaffCanFire) AddWrapped(lines, "DISMISSAL AVAILABLE TODAY.");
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
