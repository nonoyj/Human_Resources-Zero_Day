// PageDump -- OPT-IN ONLY. Never compiled by CompileCheck.csproj or by Unity.
//
// WHY THIS FILE EXISTS (v130.32)
//     The player shipped two screenshots of the letter and the help page and said three things about them:
//     "contain, reject, and approve is still visible in the Letter tab", "unclickable text prev and next
//     while also having an actual button", and -- of help -- the pads are printed but nothing answers.
//
//     Every gate that existed at v130.31 asked the RULES: is there a HudObject at x,y, is its state live,
//     does it have an action. Every one of those gates passed on the exact build he photographed. The rules
//     were right; the screen was wrong. So the next question cannot be asked of the rules any more. It has
//     to be asked of PIXELS THE GAME ITSELF PAINTS.
//
//     This harness paints pages through the game's own painters, in the game's own order --
//     `GameHudObjects.PaintPage` (content, then PageSurface.Compose -> ObjectPlate.DrawObjects) -- into a
//     480x270 buffer, and writes it out. A gate then reads the buffer and asks the questions the player
//     asked: is a stamp pad's plate visible where the desk would have drawn it? is a 2x pad's rect bigger
//     than the 12 px row the rules placed it on? does the printed copy row promise a control that is not
//     where the words are?
//
// Build:  dotnet build tools/UnityStubs/PageDump.csproj -c Release -o /tmp/pd
// Run:    /tmp/pd/PageDump help docs/renders/v130.32-help-p1.png
//         /tmp/pd/PageDump help2 docs/renders/v130.32-help-p2.png
//         /tmp/pd/PageDump help3 docs/renders/v130.32-help-p3.png
//         /tmp/pd/PageDump letter docs/renders/v130.32-letter-p1.png
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HRZeroDay.Core.Data;
using HRZeroDay.Core.Rules;
using HRZeroDay.Game;
using HRZeroDay.Game.Desk;
using HRZeroDay.Game.Interaction;
using UnityEngine;

public static class PageDump
{
    public static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "help";
        string outPath = args.Length > 1 ? args[1] : "/tmp/page.png";
        string root = args.Length > 2 ? args[2] : "unity/Assets/Resources";

        var palette = MonitorScreenView.PaletteReadOnly;
        var mpLoader = Resources.Loader;
        Resources.Loader = path => LoadPng(Path.Combine(root, path + ".png"));
        try
        {
            var glyphs = MonitorScreenView.Load("fonts/monitor_font_5x7", palette);
            if (palette == null || palette.Count == 0) { Console.WriteLine("no palette"); return 4; }
            if (glyphs == null) { Console.WriteLine("no glyphs"); return 5; }
            if (mode.StartsWith("clipboard", StringComparison.OrdinalIgnoreCase))
                return DumpClipboard(mode, outPath, palette, glyphs);
            if (mode.StartsWith("manual", StringComparison.OrdinalIgnoreCase))
                return DumpManual(mode, outPath, palette, glyphs);

            var m = new HudModel
            {
                Day = 2, DayCount = 5, Subject = 2, SubjectCount = 4,
                Name = "MIRA VOSS", Role = "OPEN ROLE",
                Trust = 62, Security = 62, Hired = 1, HireLimit = 3,
                LetterAvailable = true, FlagCount = 5, Flagged = new bool[5],
                FlagLabels = new List<string>
                {
                    "ASKING FOR MONEY / FEES", "PRESSURE / DEADLINE THREAT", "TEMPLATE / SOMEONE ELSE'S LETTER",
                    "REFERENCE DOES NOT MATCH THE RECORD", "NO SIGNATURE / NO CONTACT DETAILS"
                }
            };
            if (mode.StartsWith("help", StringComparison.OrdinalIgnoreCase))
            {
                m.HelpVisible = true;
                m.HelpPageCount = HelpCopy.PageCount;
                m.HelpPageIndex = 0;
                string suffix = mode.Substring("help".Length);
                int requestedPage;
                if (suffix.Length > 0)
                {
                    if (!int.TryParse(suffix, out requestedPage) || requestedPage < 1 || requestedPage > m.HelpPageCount)
                    {
                        Console.WriteLine("help mode must be help, or help2 through help" + m.HelpPageCount);
                        return 7;
                    }
                    m.HelpPageIndex = requestedPage - 1;
                }
            }
            else
            {
                m.LetterOpen = true;
                m.LetterPageIndex = 0;
                m.LetterPageCount = 3;
                m.LetterPage = LetterDocument();
            }

            var objs = HudRules.Objects(m);
            var buf = new Color32[480 * 270];

            // the desk behind it: a page is judged against what it sits on, and the bleed-through the player
            // reported is exactly a desk object meeting a page -- so the room has to be under it.
            var room = RoomBuffer(glyphs);
            if (room != null) Array.Copy(room, buf, Math.Min(room.Length, buf.Length));

            // THE GAME'S OWN ORDER. One call into the same function the live HUD calls.
            int painted = GameHudObjects.PaintPage(buf, 480, 270, m, objs, palette, glyphs);
            if (painted < 0) { Console.WriteLine("PaintPage declined (no page open?)"); return 6; }

            Console.WriteLine("mode " + mode + ", objects " + objs.Count + ", painted px " + painted);
            // ---- THE SHEET'S EDGE, MEASURED (v130.32, BUG-131). The desk must be visible around the page: the
            // sheet is LetterLayout/HelpPage's own rect, and the two columns outside it must still be the room.
            int opaqueInLeftColumn = 0;
            for (int y = 0; y < 270; y++)
                for (int x = 0; x < 8; x++)
                    if (buf[y * 480 + x].a != 0) opaqueInLeftColumn++;
            Console.WriteLine("opaque pixels in the 8 px column outside the sheet: " + opaqueInLeftColumn);
            DumpSheetEdges(buf);
            foreach (var o in objs)
                Console.WriteLine("  " + o.Id + " x" + o.X + " y" + o.Y + " " + o.W + "x" + o.H +
                                  " [" + o.Label + "] " + o.State);
            Write(buf, 480, 270, outPath);
            Console.WriteLine("wrote " + outPath);
            return 0;
        }
        finally { Resources.Loader = mpLoader; }
    }

    /// <summary>
    /// The sheet's four edges, as a MINIMUM, so a page painted edge-to-edge is caught in the render rather than
    /// in a screenshot from the player: a sheet leaves a desk around it.
    /// </summary>
    private static void DumpSheetEdges(Color32[] buf)
    {
        int minX = 480, minY = 270, maxX = -1, maxY = -1;
        for (int y = 0; y < 270; y++)
            for (int x = 0; x < 480; x++)
                if (buf[y * 480 + x].a != 0)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
        Console.WriteLine("painted extent: x " + minX + ".." + maxX + ", y " + minY + ".." + maxY);
    }

    /// <summary>
    /// A letter page as the desk builds one: real paginator, real flags, the scam on the player's screenshot.
    /// No scene, no atlas load -- LetterSession is plain data, which is the point of the seam.
    /// </summary>
    private static LetterView LetterDocument()
    {
        var flags = new List<FlagOption>
        {
            new FlagOption { id = "fees", label = "ASKING FOR MONEY / FEES" },
            new FlagOption { id = "urgency", label = "URGENCY / PRESSURE" },
            new FlagOption { id = "grammar", label = "POOR GRAMMAR OR SPELLING" },
            new FlagOption { id = "sender", label = "WRONG OR FAKE SENDER" },
            new FlagOption { id = "personal", label = "ASKS FOR PERSONAL DETAILS" }
        };
        var pages = LetterPaginator.Paginate(
            "COVER LETTER  MIRA VOSS",
            "DEAR [NAME].\nI HAVE REVIEWED YOUR REQUIREMENTS AND I MEET EVERY ONE. YOUR APPLICATION WAS " +
            "SELECTED IMMEDIATELY. TO ACTIVATE YOUR SLOT YOU MUST PAY A PROCESSING FEE OF 2500 TODAY.",
            null, "> FLAG WHAT IS WRONG", LetterLayout.BodyRows, 0, flags.Select(f => f.label).ToList(), 0);
        var session = new LetterSession { pages = pages, flags = flags };
        session.pages[0].flagList = flags.Select(f => f.label).ToList();
        var view = new LetterView();
        view.SetSessionForTest(session);
        return view;
    }

    private static int DumpManual(string mode, string outPath, IDictionary<string, Color32> palette,
                                  IGlyphSource glyphs)
    {
        int page = 0;
        if (mode.Length > "manual".Length &&
            !int.TryParse(mode.Substring("manual".Length), out page))
        {
            Console.WriteLine("manual mode must be manual0 through manual" + (ManualRules.PageCount - 1));
            return 7;
        }
        page = ManualRules.ClampPage(page);

        var view = new MenuView();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        typeof(MenuView).GetField("_glyphs", flags).SetValue(view, glyphs);
        typeof(MenuView).GetMethod("BuildRoom", flags).Invoke(view, null);
        typeof(MenuView).GetField("_tex", flags).SetValue(view,
            new Texture2D(MenuLayout.W, MenuLayout.H, TextureFormat.RGBA32, false));
        typeof(MenuView).GetField("_frame", flags).SetValue(view,
            new Color32[MenuLayout.W * MenuLayout.H]);
        typeof(MenuView).GetField("_screen", flags).SetValue(view, MenuScreen.Manual);
        typeof(MenuView).GetField("_manualPage", flags).SetValue(view, page);
        typeof(MenuView).GetField("_items", flags).SetValue(view, MenuScreenText.ManualRows(page));
        typeof(MenuView).GetField("_index", flags).SetValue(view, page > 0 ? 2 : 3);
        typeof(MenuView).GetField("_open", flags).SetValue(view, true);
        typeof(MenuView).GetField("_bootReveal", flags).SetValue(view, 1f);
        typeof(MenuView).GetMethod("Paint", flags).Invoke(view, null);
        var frame = typeof(MenuView).GetField("_frame", flags).GetValue(view) as Color32[];
        if (frame == null) { Console.WriteLine("menu paint produced no frame"); return 9; }
        // Unity's Texture2D buffer is bottom-up; PNG rows are top-down.
        var topDown = new Color32[frame.Length];
        for (int y = 0; y < MenuLayout.H; y++)
            Array.Copy(frame, y * MenuLayout.W, topDown, (MenuLayout.H - 1 - y) * MenuLayout.W, MenuLayout.W);
        Write(topDown, MenuLayout.W, MenuLayout.H, outPath);
        Console.WriteLine("wrote " + outPath + " (FIELD MANUAL page " + (page + 1) + "/" +
                          ManualRules.PageCount + ", menu rows=" + view.Count + ")");
        return 0;
    }

    private static int DumpClipboard(string mode, string outPath, IDictionary<string, Color32> palette,
                                     IGlyphSource glyphs)
    {
        var applicant = new ApplicantViewData
        {
            Id = "dump_001", FullName = "MARISOL REYES", IdNumber = "12345670", Age = 34,
            Role = "SOC ANALYST", University = "UNIVERSITY OF SAN CARLOS", GraduationYear = 2015,
            Employer = "NORTHWIND LOGISTICS", EmploymentStartYear = 2018,
            YearsExperience = 8, Referral = "PUBLIC POSTING", SpriteKey = "human_solid_a"
        };
        var model = new HudModel { ClipboardOpen = true, ClipboardApplicant = applicant };
        var controls = HudRules.Objects(model);
        bool pageFlip = mode.StartsWith("clipboard-flip-", StringComparison.OrdinalIgnoreCase);
        float swing = mode == "clipboard-down" ? 1f : (mode == "clipboard-mid" ? 0.5f : 0f);
        float turn = 0f;
        if (pageFlip)
        {
            int percent;
            if (!int.TryParse(mode.Substring("clipboard-flip-".Length), out percent) || percent < 0 || percent > 100)
            {
                Console.WriteLine("flip mode must be clipboard-flip-<0..100>");
                return 3;
            }
            turn = percent / 100f;
        }
        var overlay = new Color32[480 * 270];
        int painted = pageFlip
            ? ClipboardPage.Draw(overlay, 480, 270, palette, glyphs, applicant,
                                 "BROW: SHORT DARK ARCH.", 0f, 0, controls, 0, 1, turn)
            : ClipboardPage.Draw(overlay, 480, 270, palette, glyphs, applicant,
                                 "BROW: SHORT DARK ARCH.", swing, 0, controls);
        var frame = RoomBuffer(glyphs);
        if (frame == null) { Console.WriteLine("no room buffer"); return 6; }
        for (int i = 0; i < frame.Length; i++) if (overlay[i].a != 0) frame[i] = overlay[i];
        Write(frame, 480, 270, outPath);
        Console.WriteLine("wrote " + outPath + " (clipboard overlay pixels=" + painted +
                          (pageFlip ? ", page-turn=" + turn : ", swing=" + swing) + ")");
        return 0;
    }

    private static Color32[] RoomBuffer(IGlyphSource glyphs)
    {
        var view = new MenuView();
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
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
                px[(img.Height - 1 - y) * img.Width + x] = new Color32(p.R, p.G, p.B, p.A);
            }
        tex.SetPixels32(px);
        return tex;
    }

    private static void Write(Color32[] px, int w, int h, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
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
