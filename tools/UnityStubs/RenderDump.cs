// RenderDump -- OPT-IN ONLY. Never compiled by CompileCheck.csproj or by Unity.
//
// MenuView.BuildRoom() blits seven kit sprites into a 480x270 buffer. If Unity cannot read those textures
// (Read/Write disabled, or an importer that hands back a null texture) every Blit silently returns false
// and the composed room is transparent -- the menu then shows only its own text over the desk scene, which
// is exactly what the player photographed in v119.3. The screenshots cannot tell "the sprites are missing"
// from "the sprites are there but wrong", so this harness renders the room offscreen and prints the answer.
//
// Build:  dotnet build tools/UnityStubs/RenderDump.csproj -c Release -o /tmp/rd
// Run:    /tmp/rd/RenderDump  -> writes /tmp/render/menu_room.png
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using HRZeroDay.Game;
using HRZeroDay.Game.Interaction;
using HRZeroDay.Game.Desk;
using HRZeroDay.Core.Rules;

public static class RenderDump
{
    public static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : "unity/Assets/Resources";
        string outPath = args.Length > 1 ? args[1] : "/tmp/render/menu_room.png";
        var mpLoader = Resources.Loader;
        Resources.Loader = path => LoadPng(Path.Combine(root, path + ".png"));
        try
        {
            // ---- THE HUD AS OBJECTS (v126). A layout nobody has looked at is a layout nobody can defend:
            // the plates, tabs and pads are 12..24 px, so "does it fit" is not a question arithmetic can
            // answer. This renders the real HudRules model through the real ObjectPlate on the real palette,
            // which is the same pixels Unity will upload -- and it catches the two failures that matter:
            // an object in the applicant's face, and a plate whose palette key is missing (magenta).
            if (args.Length > 2 && args[2].StartsWith("hud"))
                return DumpHud(args[2], outPath);

            var view = new MenuView();
            var fld = typeof(MenuView).GetField("_glyphs", BindingFlags.Instance | BindingFlags.NonPublic);
            fld.SetValue(view, HRZeroDay.Game.MonitorScreenView.Load(
                "fonts/monitor_font_5x7", HRZeroDay.Game.MonitorScreenView.PaletteReadOnly));
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            // "nolamp": build the room with the warm practical switched OFF, so the dump can be DIFFED
            // against the normal one. That difference IS the lamp's light, and it is the only way to check
            // that the light lands on the desk rather than on the wall without opening Unity.
            if (args.Length > 2 && args[2] == "nolamp")
                typeof(MenuView).GetField("_lampOn", flags).SetValue(view, false);
            var m = typeof(MenuView).GetMethod("BuildRoom", flags);
            if (m == null) { Console.WriteLine("no BuildRoom"); return 2; }
            m.Invoke(view, null);
            var room = typeof(MenuView).GetField("_room", flags).GetValue(view) as Color32[];
            if (room == null) { Console.WriteLine("no room buffer"); return 3; }

            // the boot reveal is time-based and the stub's clock is frozen at 0; skip it, or every row is
            // still "not typed yet" and the dump shows a menu with no options in it
            typeof(MenuView).GetField("_bootReveal", flags).SetValue(view, 1f);
            if (args.Length > 2 && args[2] == "keyboard") { view.TypeOnDesk(); view.TypeOnDesk(); typeof(MenuView).GetField("_typeReveal", flags).SetValue(view, 1f); }
            if (args.Length > 2 && args[2] == "lamphover") { view.SetPointer(MenuLayout.LampX + 28, MenuLayout.LampY + 70, 5); }
            if (args.Length > 2 && args[2] == "fade") { view.TypeOnDesk(); view.TypeOnDesk(); typeof(MenuView).GetField("_typeReveal", flags).SetValue(view, 0.45f); typeof(MenuView).GetField("_typeLeft", flags).SetValue(view, 0f); }

            // Paint() needs a real Texture2D + sprite renderer, which the stub does not build. So run the
            // same passes Paint() runs, in the same order, on a copy -- this is the frame the player sees.
            var frame = (Color32[])room.Clone();
            foreach (var name in new[] { "StackScreens", "Dust", "Props", "Text" })
            {
                var step = typeof(MenuView).GetMethod(name, flags);
                if (step == null) { Console.WriteLine("no " + name); continue; }
                step.Invoke(view, step.GetParameters().Length == 0 ? null : new object[] { frame });
            }
            Write(frame, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }
        finally { Resources.Loader = mpLoader; }
    }

    /// <summary>
    /// "hud" -- the idle desk. "hudletter" -- the letter open, three flags set, the pointer on APPROVE.
    /// Both are painted onto the menu room, because a HUD is judged against what it sits on.
    /// </summary>
    private static int DumpHud(string mode, string outPath)
    {
        var palette = HRZeroDay.Game.MonitorScreenView.PaletteReadOnly;
        var glyphs = HRZeroDay.Game.MonitorScreenView.Load("fonts/monitor_font_5x7", palette);
        if (palette == null || palette.Count == 0) { Console.WriteLine("no palette"); return 4; }
        if (glyphs == null) { Console.WriteLine("no glyphs"); return 5; }
        if (mode == "hudtutorial")
        {
            var tutorialFrame = RoomBuffer(glyphs);
            if (tutorialFrame == null) tutorialFrame = new Color32[480 * 270];
            int tutorialPixels = TutorialView.DrawFrame(tutorialFrame, 480, 270, 3,
                TutorialRules.ChoiceFirst, palette, glyphs);
            Console.WriteLine("guided-practice sample, painted px: " + tutorialPixels +
                              "; step 4 host mismatch with REPORT selected; no live actions routed");
            Write(tutorialFrame, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }

        var m = new HudModel
        {
            Day = 2, DayCount = 5, Subject = 2, SubjectCount = 4,
            Name = "MIRA VOSS", Role = "OPEN ROLE",
            Trust = 62, Security = 62, Hired = 1, HireLimit = 3,
            LetterAvailable = true, InboxAvailable = true, InboxPlateLabel = "INBOX 1/3"
        };
        if (mode == "huddecisionreceipt")
        {
            const string heading = "DECISION RECORDED";
            const string receipt = "STAMP LOGGED. THE NEXT FILE AWAITS.";
            var lines = IncidentCard.DebriefLines(heading, receipt);
            var colours = new System.Collections.Generic.List<string>();
            int headingLines = TextWrap.Wrap(heading, IncidentCard.DebriefCols).Count;
            for (int i = 0; i < lines.Count; i++) colours.Add(i < headingLines ? "warn" : "text");
            int w, h;
            IncidentCard.DebriefPanelSize(heading, receipt, out w, out h);
            var panel = TextPanel.Paint(w, h, lines, colours, glyphs,
                TextPanel.Ink(palette, "panel", new Color32(19, 25, 38, 255)),
                TextPanel.Ink(palette, "line", new Color32(43, 58, 77, 255)));
            var rect = IncidentCard.DebriefPanelRect(heading, receipt);
            var decisionBuffer = new Color32[480 * 270];
            var backdrop = TextPanel.Ink(palette, "void", new Color32(11, 14, 19, 255));
            for (int i = 0; i < decisionBuffer.Length; i++) decisionBuffer[i] = backdrop;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    decisionBuffer[((int)rect.yMin + y) * 480 + (int)rect.xMin + x] = panel[y * w + x];
            Console.WriteLine("decision receipt panel " + w + "x" + h + " at " + rect +
                              "; lines: " + string.Join(" / ", lines));
            Write(decisionBuffer, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }
        if (mode == "hudnightreceipt")
        {
            var rPlan = IncidentRules.Plan(IncidentKind.Ransomware);
            var rm = new HudModel
            {
                Day = 4, DayCount = 5, IncidentOpen = true, IncidentSettled = true, IncidentSecondsLeft = 0,
                IncidentReceipt = "THE BACKUPS HELD. THE SHARED DRIVE CAME BACK THIS MORNING. NOTHING WAS PAID."
            };
            var rbuf = new Color32[480 * 270];
            var rroom = RoomBuffer(glyphs);
            if (rroom != null) Array.Copy(rroom, rbuf, Math.Min(rroom.Length, rbuf.Length));
            int rp = HRZeroDay.Game.Desk.IncidentCard.DrawFrame(rbuf, 480, 270, rm, rPlan, palette, glyphs);
            Console.WriteLine("receipt frame, painted px: " + rp);
            Write(rbuf, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }
        if (mode == "hudnight" || mode == "hudnightmanual")
        {
            // ---- THE NIGHT'S CARD, over the room (v130.23, BUG-102).
            // The player's screenshot of night 4 showed every answer row printed twice and smeared, which the
            // gates could not see because they only asserted rects. This renders the frame he photographed:
            // the room, the HUD's own objects, and IncidentCard.Draw on top -- the same order GameHudObjects
            // paints in. If the card is unreadable again, it is unreadable HERE first.
            m = new HudModel
            {
                Day = 4, DayCount = 5, Subject = 3, SubjectCount = 5,
                Name = "", Role = "",
                Trust = 58, Security = 55, Hired = 2, HireLimit = 3,
                LetterAvailable = false,
                IncidentOpen = true, IncidentSecondsLeft = 75, HintOpen = mode == "hudnightmanual",
                IncidentAnswer1 = "RESTORE OFFLINE", IncidentAnswer2 = "ISOLATE THE HOST",
                IncidentAnswer3 = "PAY THE DEMAND"
            };
            var nightPlan = IncidentRules.Plan(IncidentKind.Ransomware);
            // the room behind it
            var nightView = new MenuView();
            typeof(MenuView).GetField("_glyphs", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(nightView, glyphs);
            var nflags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(MenuView).GetMethod("BuildRoom", nflags).Invoke(nightView, null);
            var nightRoom = typeof(MenuView).GetField("_room", nflags).GetValue(nightView) as Color32[];
            var nbuf = new Color32[480 * 270];
            if (nightRoom != null) Array.Copy(nightRoom, nbuf, Math.Min(nightRoom.Length, nbuf.Length));

            var nightObjs = HudRules.Objects(m);
            // the ONE function the game paints with -- not a copy of the order
            int nightPainted = HRZeroDay.Game.Desk.IncidentCard.DrawFrame(nbuf, 480, 270, m, nightPlan,
                                                                         palette, glyphs);
            Console.WriteLine("night objects: " + nightObjs.Count + ", painted px: " + nightPainted);
            foreach (var o in nightObjs)
                Console.WriteLine("  " + o.Id + " " + o.X + "," + o.Y + " " + o.W + "x" + o.H +
                                  " scale " + o.Scale + " [" + o.Label + "] " + o.State);
            Write(nbuf, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }
        // ---- THE POINTER'S TWO STATES (v130.25, BUG-105). A hover must be visible, a hold must be louder, and
        // neither may act. These render the exact model a live pad draws from, so the player's "hover animation"
        // can be judged before it ships.
        if (mode == "hudalertsidle")
        {
            m = new HudModel
            {
                Day = 4, DayCount = 5, Subject = 3, SubjectCount = 5,
                Name = "MIRA VOSS", Role = "OPEN ROLE", Trust = 44, Security = 62, Hired = 2, HireLimit = 3,
                LetterAvailable = true, AlertsOpen = true,
                SecurityPanel = SecurityPanel.Build(44, 1, 2,
                    new System.Collections.Generic.List<SecurityAlert> { SecurityRules.Alert(AlertKind.SyntheticHired, 4, null) }),
            };
        }
        if (mode == "hudalerts")
        {
            // the player's screen, as a render: the ALERTS panel open, with two alerts raised
            var alerts = new System.Collections.Generic.List<SecurityAlert>
            {
                SecurityRules.Alert(AlertKind.SyntheticHired, 4, null),
                SecurityRules.Alert(AlertKind.DoubleMismatch, 4, null)
            };
            m = new HudModel
            {
                Day = 4, DayCount = 5, Subject = 3, SubjectCount = 5,
                Name = "MIRA VOSS", Role = "OPEN ROLE", Trust = 44, Security = 62, Hired = 2, HireLimit = 3,
                LetterAvailable = true, AlertsOpen = true,
                SecurityPanel = SecurityPanel.Build(44, 1, 2, alerts),
                Hovered = HudId.Alerts
            };
        }
        if (mode == "hudalertsheld")
        {
            var alerts2 = new System.Collections.Generic.List<SecurityAlert>
            { SecurityRules.Alert(AlertKind.SyntheticHired, 4, null) };
            m = new HudModel
            {
                Day = 4, DayCount = 5, Subject = 3, SubjectCount = 5,
                Name = "MIRA VOSS", Role = "OPEN ROLE", Trust = 44, Security = 62, Hired = 2, HireLimit = 3,
                LetterAvailable = true, AlertsOpen = true,
                SecurityPanel = SecurityPanel.Build(44, 1, 2, alerts2),
                Hovered = HudId.Alerts, Pressed = HudId.Alerts, HeldSeconds = 0.7f
            };
        }
        if (mode == "hudlimit") { m.Hired = 3; m.Day = 4; m.Subject = 3; }
        if (mode == "hudcontainpress")
        {
            m.EvidenceOpen = true;
            m.Hovered = HudId.Contain;
            m.Pressed = HudId.Contain;
            m.HeldSeconds = 0.06f;
        }
        if (mode == "hudcontinuepress")
        {
            m.ShowingDebrief = true;
            m.Hovered = HudId.Continue;
            m.Pressed = HudId.Continue;
            m.HeldSeconds = 0.06f;
        }
        // the night's rows under the same gestures (v130.25): a hovered row and a HELD row, painted by the one
        // card painter, so the player can judge that screen's animation too
        if (mode == "hudnighthover" || mode == "hudnightheld" || mode == "hudnightpress")
        {
            m = new HudModel
            {
                Day = 4, DayCount = 5, Subject = 3, SubjectCount = 5, Trust = 58, Security = 55, Hired = 2, HireLimit = 3,
                IncidentOpen = true, IncidentSecondsLeft = 75,
                IncidentAnswer1 = "RESTORE OFFLINE", IncidentAnswer2 = "ISOLATE THE HOST",
                IncidentAnswer3 = "PAY THE DEMAND",
                Hovered = HudId.Answer2
            };
            if (mode == "hudnightheld") { m.Pressed = HudId.Answer2; m.HeldSeconds = 0.7f; }
            if (mode == "hudnightpress") { m.Pressed = HudId.Answer2; m.HeldSeconds = 0.06f; }
            var hplan = IncidentRules.Plan(IncidentKind.Ransomware);
            var hbuf = new Color32[480 * 270];
            var hroom = RoomBuffer(glyphs);
            if (hroom != null) Array.Copy(hroom, hbuf, Math.Min(hroom.Length, hbuf.Length));
            int hp = HRZeroDay.Game.Desk.IncidentCard.DrawFrame(hbuf, 480, 270, m, hplan, palette, glyphs);
            Console.WriteLine("night pointer frame, painted px: " + hp);
            Write(hbuf, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }
        if (mode == "hudapproved" || mode == "huddebriefapproved")
        {
            m.StampImpressionVisible = true;
            m.StampImpressionApproved = true;
            m.ShowingDebrief = mode == "huddebriefapproved";
        }
        if (mode == "hudrejected" || mode == "huddebriefrejected")
        {
            m.StampImpressionVisible = true;
            m.StampImpressionApproved = false;
            m.ShowingDebrief = mode == "huddebriefrejected";
        }
        if (mode == "hudnextclean")
        {
            m.Subject = 2;
            m.StampedToday = false;
            m.StampImpressionVisible = false;
        }
        if (mode == "hudletterclick" || mode == "hudalertsclick" || mode == "hudhelpclick" ||
            mode == "hudinboxclick" || mode == "hudclipboardclick")
        {
            HudId pressed = mode == "hudletterclick" ? HudId.Letter :
                mode == "hudalertsclick" ? HudId.Alerts : mode == "hudhelpclick" ? HudId.Help :
                mode == "hudclipboardclick" ? HudId.Clipboard : HudId.Inbox;
            if (pressed == HudId.Clipboard) m.ClipboardApplicant = new object();
            m.Pressed = pressed;
            m.Hovered = pressed;
            m.HeldSeconds = 0.06f;
        }
        if (mode == "hudhover") { m.Hovered = HudId.Approve; }
        if (mode == "hudarmed") { m.Hovered = HudId.Approve; m.Pressed = HudId.Approve; m.HeldSeconds = 0.60f; }
        if (mode == "hudrejectheld") { m.Hovered = HudId.Reject; m.Pressed = HudId.Reject; m.HeldSeconds = 0.60f; }
        if (mode == "hudopenhover") { m.Hovered = HudId.Letter; }
        if (mode == "hudopenpressed") { m.Hovered = HudId.Letter; m.Pressed = HudId.Letter; m.HeldSeconds = 0.60f; }
        if (mode == "huddab") { m.Hovered = HudId.Reject; m.Pressed = HudId.Reject; m.HeldSeconds = 0.12f; }
        if (mode == "hudletter" || mode.StartsWith("hudletterpress"))
        {
            m.LetterOpen = true;
            m.LetterPageIndex = 0;
            m.LetterPageCount = 2;
            m.Flagged = new[] { true, false, true, false, true };
            var letterView = new LetterView();
            letterView.SetSessionForTest(new LetterSession
            {
                pages = new List<LetterPage>
                {
                    new LetterPage { title = "COVER LETTER  MIRA VOSS", page = 1, pageCount = 2,
                        body = new List<string> { "I HAVE READ THE ROLE.", "MY EXPERIENCE FITS.", "I WELCOME A DISCUSSION." },
                        signature = "REGARDS, MIRA", flagPrompt = "> FLAG WHAT IS WRONG" }
                }
            });
            m.LetterPage = letterView;
        }
        if (mode.StartsWith("hudletterpress"))
        {
            int phase = Math.Max(0, Math.Min(2, int.Parse(mode.Substring("hudletterpress".Length))));
            m.Pressed = HudId.NextPage;
            m.Hovered = HudId.NextPage;
            m.HeldSeconds = phase * 0.06f;
        }
        if (mode == "hudhelp")
        {
            m.HelpVisible = true;
            m.HelpPageIndex = 0;
            m.HelpPageCount = HelpCopy.PageCount;
        }
        if (mode == "hudstaff")
        {
            m.StaffOpen = true;
            m.StaffHasEmployees = true;
            m.StaffCount = 2;
            m.StaffCanFire = true;
            m.StaffIndex = 0;
            m.StaffName = "MIRA VOSS";
            m.StaffRole = "DATA ENGINEER";
            m.StaffReceipt = string.Empty;
        }
        if (mode == "hudInbox")
        {
            m.InboxOpen = true;
            m.InboxAvailable = true;
            m.InboxPlateLabel = "INBOX";
            var day = new InboxDay { Day = 3 };
            day.Items.Add(new InboxItem
            {
                id = "regional-recruitment", kind = "real", from = "HR IT SUPPORT",
                fromAddress = "recruitment-company-hr.example", subject = "QUOTA TRACKER - WEEK 47",
                body = "Your review queue will pause at 17:00 unless you verify desk access through the temporary reference below. No password or payment is requested.",
                linkUrl = "https://nist-review.invalid/v",
                expectedDomain = "www.nist.gov",
                requiresResponse = true,
                malicious = true
            });
            day.Answered.Add(InboxVerdict.None);
            m.InboxDay = day;
            m.InboxAnswered = false;
            m.InboxLinkAvailable = true;
            m.InboxSheet = 0;
        }
        var objs = HudRules.Objects(m);
        var buf = new Color32[480 * 270];

        // the room behind it, so the player's eye has something to judge the contrast against
        var view = new MenuView();
        var fld = typeof(MenuView).GetField("_glyphs", BindingFlags.Instance | BindingFlags.NonPublic);
        fld.SetValue(view, glyphs);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(MenuView).GetMethod("BuildRoom", flags).Invoke(view, null);
        var room = typeof(MenuView).GetField("_room", flags).GetValue(view) as Color32[];
        if (room != null) Array.Copy(room, buf, Math.Min(room.Length, buf.Length));
        if (mode.StartsWith("hudpagepress"))
        {
            // Three exact painter frames of a Letter NEXT control under a held pointer.
            // The suffix 0, 1, 2 selects 0%, 50%, and 100% of the 120 ms press travel.
            int phase = mode.Length > "hudpagepress".Length
                ? Math.Max(0, Math.Min(2, int.Parse(mode.Substring("hudpagepress".Length)))) : 0;
            var control = new HudObject
            {
                Id = HudId.NextPage, X = 390, Y = 232, W = 74, H = 26,
                Label = "NEXT", State = HudState.Armed
            };
            ObjectPlate.Draw(buf, 480, 270, control, palette, glyphs,
                held: true, pressProgress: phase * 0.5f);
            Write(buf, 480, 270, outPath);
            Console.WriteLine("Letter NEXT press frame " + phase + "/2; unchanged bounds 390,232 74x26");
            return 0;
        }
        if (mode == "hudInbox")
        {
            // The monitor's local glass rectangle (20,9,175,116) at anchor (256,84) maps to canvas
            // top-left (276,61) under the repository's y-up anchor convention.
            var mail = m.InboxDay as InboxDay;
            var glass = new Color32[175 * 116];
            int mailPixels = InboxGlass.Draw(glass, 175, 116, mail, palette, glyphs,
                                              ObjectPlate.Key(palette, "void"));
            for (int y = 0; y < 116; y++)
                for (int x = 0; x < 175; x++)
                    buf[(61 + y) * 480 + 276 + x] = glass[y * 175 + x];
            Console.WriteLine("mail glass painted px: " + mailPixels);
        }

        int painted = mode == "hudletter" || mode.StartsWith("hudletterpress") || mode == "hudhelp" || mode == "hudstaff"
            ? GameHudObjects.PaintPage(buf, 480, 270, m, objs, palette, glyphs)
            : HRZeroDay.Game.Desk.ObjectPlate.DrawHud(buf, 480, 270, m, objs, palette, glyphs);

        Console.WriteLine("objects: " + objs.Count + ", painted px: " + painted);
        foreach (var o in objs)
            Console.WriteLine("  " + o.Id + " " + o.X + "," + o.Y + " " + o.W + "x" + o.H + " [" + o.Label + "] " + o.State);
        Write(buf, 480, 270, outPath);
        Console.WriteLine("wrote " + outPath);
        return 0;
    }

    /// <summary>The menu's room, composed by its own builder -- the background every HUD dump is judged on.</summary>
    private static Color32[] RoomBuffer(HRZeroDay.Game.IGlyphSource glyphs)
    {
        var view = new MenuView();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(MenuView).GetField("_glyphs", flags).SetValue(view, glyphs);
        typeof(MenuView).GetMethod("BuildRoom", flags).Invoke(view, null);
        var room = typeof(MenuView).GetField("_room", flags).GetValue(view) as Color32[];
        if (room == null) return null;
        var copy = new Color32[480 * 270];
        Array.Copy(room, copy, Math.Min(room.Length, copy.Length));
        return copy;
    }

    private static Texture2D LoadPng(string file)
    {
        if (!File.Exists(file)) { Console.WriteLine("  missing " + file); return null; }
        var img = SixLabors.ImageSharp.Image.Load<SixLabors.ImageSharp.PixelFormats.Rgba32>(file);
        var tex = new Texture2D(img.Width, img.Height, TextureFormat.RGBA32, false) { isReadable = true };
        var px = new Color32[img.Width * img.Height];
        for (int y = 0; y < img.Height; y++)
            for (int x = 0; x < img.Width; x++)
            {
                var p = img[x, y];
                px[(img.Height - 1 - y) * img.Width + x] = new Color32(p.R, p.G, p.B, p.A);   // bottom-up
            }
        tex.SetPixels32(px);
        return tex;
    }

    private static void Write(Color32[] px, int w, int h, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var img = new SixLabors.ImageSharp.Image<SixLabors.ImageSharp.PixelFormats.Rgba32>(w, h);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = px[y * w + x];
                img[x, y] = new SixLabors.ImageSharp.PixelFormats.Rgba32(c.r, c.g, c.b, c.a);
            }
        using (var fs = File.Create(path)) img.Save(fs, new SixLabors.ImageSharp.Formats.Png.PngEncoder());
    }
}
