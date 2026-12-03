// HR//0D -- what the after-hours walk SAYS, laid out for a 480x270 page. Pure C#, no UnityEngine.
//
// Sweep.cs owns the rule (which traces exist and why). This file owns the reading experience:
// one trace per floor, the walk order, and the columns the text has to fit in. It is separate for the
// same reason LetterLayout is separate from LetterView -- the layout can be tested without Unity, and
// a page that silently drops a line is the kind of bug that only shows up on a phone.
//
// THE WALK (docs/16-after-hours-sweep.md section 3)
//   desk -> corridor -> lift. The player presses SPACE to walk on. There is no timer, no collision, no
//   free movement: the sweep is a READ, not a platformer, and the 45 second WalkSeconds budget is
//   deliberately not shown anywhere.
//
// The style break is art, not text: flat 2-tone room, neon key caps along the bottom. The type is the
// same 5x7 atlas the paperwork uses, because the player is still in the same building.
using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;

namespace HRZeroDay.Core.Rules
{
    /// <summary>One floor of the walk: a background key, a caption, and the traces found there.</summary>
    public sealed class SweepPage
    {
        public string Floor;                     // desk | corridor | lift
        public string BackgroundKey;             // Resources/Art/Kit/sweep/sweep_<floor>_480x270
        public string Heading;                   // the one line at the top of the page
        public List<string> Lines = new List<string>();   // wrapped body: the traces
        public bool IsLast;                      // the lift page ends the walk
        /// <summary>A08 (v130.67): the traces this page PRINTS, in order, so a page can be asked whether it
        /// still holds an unanswered permission request. A view that has to re-derive this from `Lines` is a
        /// view that will one day disagree with the rule (BUG-232's class).</summary>
        public List<SweepTrace> Traces = new List<SweepTrace>();
    }

    public static class SweepScript
    {
        // ---------------------------------------------------------------- page metrics (art px)
        // 480x270 page, 5x7 glyphs, letterGap 2, lineGap 3 -> 68 columns x 27 rows.
        // The sweep only uses the top: a caption bar reads badly at the very bottom of a 270 px
        // page on a phone, and the bottom 22 px are the neon key caps.
        public const int PageW = 480;
        public const int PageH = 270;
        // The bottom strip is the ONLY UI on the walk page. It is painted from the same 5x7 atlas as the
        // copy above it, from Core's own strings, so the keys and the letters cannot disagree.
        //   strip  = the page's bottom StripTop .. 269. Two lines: the prompt, then the player's own line
        //            of control hints. The neon cap art used to live here and was never readable -- it is
        //            retired (see docs/90 BUG-055); the strip replaces it in the same 32 px.
        //   band   = prompt line only: a caption that is present on every page, above the fold.
        //   hints  = the player's line, once per walk, at the very bottom where their eyes return.
        public const int StripH = 32;
        public const int StripTop = PageH - StripH;             // 238, y DOWN from the page top
        public const int KeyBandTop = StripTop;                 // 238 -- the prompt's band starts here
        public const int KeyBandH = 15;                         // one 7 px line + 2*4 px padding
        public const int HintTop = KeyBandTop + KeyBandH;       // 253 -- the player's hint line
        public const int HintBottom = PageH - 10;               // 260 -- glyph bottom, 9 px of breathing room
        public const int StripPadX = 6;
        public const int StripPadY = 4;
        // The caption band: a solid 'void' bar behind the words. First draft drew the text straight onto
        // the room art and it was unreadable wherever the background had detail -- the walk's text is the
        // only thing on this page that must never be hard to read, so it gets its own stock.
        public const int BandX = 8;
        public const int BandTop = 14;
        public const int BandW = 464;
        public const int PadX = 8;
        public const int PadY = 6;
        public const int TextX = BandX + PadX;                 // 16
        public const int TextTop = BandTop + PadY;             // 20, y DOWN from page top
        public const int TextW = BandW - 2 * PadX;             // 448 px -> 64 columns
        // The row pitch of the font: glyph HEIGHT + lineGap. This mirrored MonitorGlyph (the glyph
        // WIDTH, 5) for a year of rounds, so every band was sized at 8 px per row while the raster laid
        // the rows out at 10. Consequence: the last two lines of any caption were painted BELOW the band
        // -- text straight onto the room art, which is the "unreadable, streaky caption" in the player's
        // screenshots. PageTransformTests now asserts this equals MonitorScreen.GlyphH + LineGap.
        public const int RowStep = MonitorGlyphH + MonitorLineGap;   // 7 + 3 = 10

        /// <summary>
        /// Height of the band drawn behind `rows` lines of text. The pitch is the font's; the padding is
        /// what closes the box. The old `-3` fudge meant a one-line page produced a 19 px band around a
        /// 7 px glyph -- a tall empty bar with the copy floating in the bottom of it, which is what the
        /// player photographed on the walk. There is no fudge: padding above and below, nothing else.
        /// </summary>
        public static int BandHeight(int rows)
        {
            if (rows <= 0) return 0;
            return rows * RowStep + 2 * PadY;
        }

        /// <summary>
        /// Height of the caption texture: one allocation, the worst case, so the band never has to be
        /// resized mid-walk. <see cref="MaxRows"/> is what fits between BandTop and the prompt band at the
        /// real 10 px row pitch: 14 + 20*10 + 2*6 - 3 = 223, and the prompt starts at 233.
        /// </summary>
        public static int BandH { get { return BandHeight(MaxRows); } }

        /// <summary>
        /// HOW MANY LINES A PAGE MAY CARRY (v130.73: 20 -> 5).
        ///
        /// At 480x270 the band was free to take 20 rows because the room behind it was a postcard. With the room
        /// at 960x540 the band is the only thing left that can eat the view, and he chose the tight option
        /// deliberately: *"5-line band, story cut to fit"*. Five rows is 320 characters -- enough for two traces
        /// with a detail line each, which is what a floor's page actually carries. Anything longer is now wrapped
        /// and TRUNCATED at the band, and `TextLayoutTests` fails if a real page overflows instead of letting it
        /// paint over the room.
        /// </summary>
        public const int MaxRows = 5;

        public static int Cols
        {
            get { return (TextW + MonitorGap) / (MonitorGlyph + MonitorGap); }
        }

        // Mirror of MonitorScreen's metrics. Duplicated as constants on purpose: Core must not depend
        // on the Game assembly (the Game assembly depends on Core). The test project asserts these
        // two agree, so a change to the font metrics cannot silently break the walk's wrap.
        private const int MonitorGlyph = 5;      // glyph width (columns)
        private const int MonitorGlyphH = 7;     // glyph height (rows) -- the row pitch is built from THIS
        private const int MonitorGap = 2;        // letterGap
        private const int MonitorLineGap = 3;

        /// <summary>
        /// Order the floors are walked in WHEN THE BUILDING IS FULL. The walk no longer uses this directly: the
        /// count comes from `Sweep.Floors(corruption)` (A08, v130.67) because he asked for *"the number of floors
        /// reflect how far the AIs have gotten"*. This array stays as the ceiling -- the longest walk possible
        /// -- and `Build` cuts it. A gate asserts the two agree on length, so a floor added to one and not the
        /// other fails the suite instead of vanishing from a page.
        /// </summary>
        public static readonly string[] FloorOrder = { "desk", "corridor", "database", "server", "lift" };

        /// <summary>Builds every page of the walk for a finished day. Never empty.</summary>
        public static List<SweepPage> Build(IList<SweepTrace> traces) { return Build(traces, null, -1); }

        /// <summary>
        /// Builds every page of the walk, on the floors this run has actually reached.
        ///
        /// `floors` is `Sweep.Floors(corruption)` -- the building the AIs have got into. Null means the full
        /// five, which is what the tests and the editor preview use. The page list is never longer than the
        /// building and never shorter than one page.
        /// </summary>
        public static List<SweepPage> Build(IList<SweepTrace> traces, IList<string> floors) { return Build(traces, floors, -1); }

        /// <summary>
        /// The full builder. `corruption` is the run's damage level, and it is passed rather than INFERRED from
        /// the trace count: my first version guessed "the building is damaged if there is more than one trace",
        /// and one hire is exactly one trace, so a one-hire walk silently lost its records page. A caller knows
        /// the number; a builder that reconstructs it from a list is a builder with an opinion.
        ///
        /// -1 means "not told" -- the editor preview and the older tests -- and is treated as damaged when there
        /// is any trace beyond the quiet one.
        /// </summary>
        public static List<SweepPage> Build(IList<SweepTrace> traces, IList<string> floors, int corruption)
        {
            var pages = new List<SweepPage>();
            if (traces == null || traces.Count == 0) traces = Sweep.AfterShift(0, null);
            // "NOT TOLD" MUST STAY TELLABLE (v130.68). These two lines used to overwrite a null floor list with
            // the full `FloorOrder`, and the skip rule below then asked `floors != null` -- which could never be
            // false, because it had just been replaced. So an EMPTY floor printed whether or not the caller had
            // ever named the building, and a walk could tour floors it was never given. The fallback is kept as
            // its own list so the skip rule can still tell the two cases apart.
            bool toldTheBuilding = floors != null && floors.Count > 0;
            if (!toldTheBuilding) floors = FloorOrder;

            // group traces by floor, keeping author order, then walk the floors in order
            for (int f = 0; f < floors.Count; f++)
            {
                string floor = floors[f];
                var here = new List<SweepTrace>();
                for (int i = 0; i < traces.Count; i++)
                    if (traces[i] != null && traces[i].Floor == floor) here.Add(traces[i]);

                // A floor with nothing on it is skipped -- except:
                //   * the floor the walk STARTS on (f == 0): a silent office starts at your own desk;
                //   * THE DATABASE ROOM (v130.67), which always has something to say: the records are the
                //     company's data and the shift touched them. Its page is built from `Sweep.AlteredRecords`
                //     by the caller, and a building that reaches this floor and printed no page for it was the
                //     gate's first finding -- the room existed in `Sweep.Floors` and nowhere on screen.
                //   * any floor carrying an unanswered permission request, because a request is a question
                //     the player must see in order to answer it.
                bool hasRequest = false;
                for (int i = 0; i < here.Count; i++)
                    if (here[i] != null && here[i].Request != null) { hasRequest = true; break; }
                // A FLOOR IN THE BUILDING PRINTS (v130.68). This used to drop any floor above the desk with
                // nothing on it, and the two floors A08 added are exactly the ones that can be empty: the
                // records room when no record was altered, the server room until a request lands there at level
                // 3. His own screenshot showed the cost -- a level-2 day printed "[WALK 3/3] RECORDS", the
                // building stopped at the records floor, and the server room the machines had reached was never
                // on screen. When the caller HAS the building (`floors` is not null) every floor it names gets
                // its page: walking onto a floor and finding nothing wrong with it is a finding, not a gap.
                //
                // Without a floor list (the editor preview) the old inference stands, because there is nothing
                // to be faithful to -- but a clean night is still one quiet page at your own desk, and still
                // never tours a records room that nothing was done to.
                bool wrecked = corruption >= 0 ? corruption > 0 : traces.Count > 1;
                bool damaged = floor == "database" && wrecked;
                if (here.Count == 0 && f > 0 && !toldTheBuilding && !damaged && !hasRequest) continue;

                var page = new SweepPage
                {
                    Floor = floor,
                    BackgroundKey = "sweep/sweep_" + floor + "_480x270",
                    Heading = HeadingFor(floor)
                };
                // A08: the floor's own traces, so the view can ask which of them are still unanswered
                for (int i = 0; i < here.Count; i++) page.Traces.Add(here[i]);
                if (here.Count == 0)
                    page.Lines.AddRange(Wrap(traces[0].Title, Cols));
                for (int i = 0; i < here.Count; i++)
                {
                    page.Lines.AddRange(Wrap(here[i].Title, Cols));
                    if (!string.IsNullOrEmpty(here[i].Detail))
                        page.Lines.AddRange(Wrap(here[i].Detail, Cols));
                    page.Lines.Add(string.Empty);           // air between traces, one row
                }
                while (page.Lines.Count > 0 && string.IsNullOrEmpty(page.Lines[page.Lines.Count - 1]))
                    page.Lines.RemoveAt(page.Lines.Count - 1);
                pages.Add(page);
            }

            if (pages.Count > 0) pages[pages.Count - 1].IsLast = true;
            return pages;
        }

        /// <summary>
        /// The caption for a floor. Deliberately flat: the fright is what the lines say, not how the
        /// heading shouts. "LOCKED IN" on the last page is the only thing the walk ever asserts.
        /// </summary>
        public static string HeadingFor(string floor)
        {
            switch (floor)
            {
                case "corridor": return "CORRIDOR - 00:14";
                // A08 (v130.67): the two floors he named, and the database one says what it holds, because a
                // room full of records that does not say RECORDS is just another corridor.
                case "database": return "RECORDS - THE DATABASE";
                case "server":   return "SERVER ROOM - 00:31";
                case "lift":     return "LIFT - LOCKED IN";
                default:         return "YOUR DESK - 00:06";
            }
        }

        /// <summary>
        /// THE STRIP'S TOP ROW: WHERE YOU ARE, AND WHAT SPACE WOULD DO IF YOU PRESSED IT NOW (v130.72, BUG-251).
        ///
        /// It used to read `[WALK 1/4]   [SPACE] WALK ON`, and he pressed SPACE and reported "space still does not
        /// work" -- twice, across two rounds. He was right both times, and not because the key was unbound: SPACE
        /// does what is IN REACH (talk, watch, take the lift, go down, leave), and when nothing is in reach it
        /// correctly does nothing. The strip never said that. A key that is silent at the place you are standing
        /// is indistinguishable from a broken key, and the player is the last person who should have to work out
        /// which one it is.
        ///
        /// So the top row now names the verb BEFORE the press. `verb` comes from the rules
        /// (`WalkAnchor.Verb` -- TALK / WATCH / TAKE THE LIFT / GO DOWN / OUT THE FIRE DOOR); when nothing is in
        /// reach it says so in words instead of promising a page turn that no longer exists.
        /// </summary>
        public static string KeyLine(int index, int count, string verb)
        {
            string where = "[WALK " + (index + 1) + "/" + count + "]";
            if (!string.IsNullOrEmpty(verb)) return where + "   [SPACE] " + verb;
            return where + "   NOTHING IN REACH - WALK TO SOMETHING";
        }

        /// <summary>Kept for the layout gates that only need the row to exist at a size.</summary>
        public static string KeyLine(SweepPage page, int index, int count)
        {
            return KeyLine(index, count, page != null && page.IsLast ? "CLOCK OUT" : null);
        }

        /// <summary>
        /// THE BOARD, IN WORDS, ON THE STRIP (v130.72, BUG-252).
        ///
        /// He walked a floor and said "there's also no alerts". TAB opens the ALERTS panel at the desk and did
        /// nothing at all on the walk, because the walk swallows every key before the desk sees it -- deliberately,
        /// so a page turn cannot advance the day. The cost of that decision was a screen where the security state
        /// could not be read, on the one screen where the security state is the whole point of being there.
        ///
        /// The fix is the smallest one that keeps the walk's rule intact: TAB does not open a panel over the page
        /// (a second painter over a composed page is how two coordinate spaces get invented), it PRINTS the board
        /// on the strip, in the board's own words, and returns. The strip has two rows of 46 cells; this returns
        /// one line that is measured against that, not hoped into it.
        /// </summary>
        public static string BoardLine(string headline, int alerts)
        {
            string s = string.IsNullOrEmpty(headline) ? "SECURITY UNKNOWN" : headline.Trim();
            if (alerts > 0) s += "  " + alerts + (alerts == 1 ? " ALERT" : " ALERTS");
            const int Max = 46;
            if (s.Length > Max) s = s.Substring(0, Max);
            return s;
        }

        /// <summary>
        /// The player's line at the very bottom of every walk page. On the desk the HUD already says what
        /// the keys are; during the walk the HUD is silent, so this is the one place the keys are written
        /// down. It used to be neon caps holding an unreadable glyph, which is why the walk had to be
        /// guessed at (BUG-055).
        /// </summary>
        /// <summary>
        /// THE WALK'S KEY LEGEND -- AND THE CONTRACT IT MAKES WITH THE PLAYER (v130.71, BUG-246).
        ///
        /// This line is printed on the strip, so it is a promise: every key it names must work. It named three and
        /// **none of the three did what it said**: SPACE turned a page (which "walked" a slideshow), [S] printed
        /// nothing, and [X] printed a page cue without closing anything. He pressed all three and reported all
        /// three, in order, as broken: "Shift does not work, space does not work, x does not work."
        ///
        /// The line now names the keys the walk actually answers, in the walk's own words, and
        /// `WalkKeyTests` drives each one through the game's own router so the printed legend cannot outlive the
        /// code behind it.
        /// </summary>
        public static string HintLine()
        {
            // v130.72: [TAB] BOARD is on this line because he pressed TAB during the walk and got nothing --
            // the ALERTS board was unreachable from the one screen where the security state is the reason you
            // are walking. Every key printed here is driven by a branch in GameInputRouter and read back by
            // WalkTests.TheLegendNamesKeysThatExist.
            return "[A][D] WALK  [UP] ACT  [TAB] BOARD  [X] OUT";
        }

        /// <summary>
        /// The strip's text box in STRIP-LOCAL px, y DOWN from the strip's top edge. This is the one place
        /// that decides where the walk's two UI lines sit; SweepView turns it into the CRT raster's
        /// y-UP GlassRect and tools/comp/preview_sweep.py mirrors the same two numbers.
        ///
        /// Two 7 px glyph rows and one 3 px gap is 17 px inside a 32 px strip, so 7 px above and 8 below.
        /// </summary>
        public static KeyBox KeyBandBox()
        {
            return new KeyBox
            {
                X = StripPadX,
                Y = (StripH - (2 * MonitorGlyphH + MonitorLineGap)) / 2,      // 7
                W = PageW - 2 * StripPadX,
                H = 2 * MonitorGlyphH + MonitorLineGap                       // 17
            };
        }

        /// <summary>A rectangle in art px with y pointing DOWN. Core must not name a Game assembly type.</summary>
        public struct KeyBox { public int X, Y, W, H; }
        /// <summary>
        /// A caption row: which line, and the y of its glyph TOP, in the buffer it will be painted into.
        ///
        /// This exists because the walk page lays text out TOP-DOWN in page pixels, and every text bug in
        /// this game so far has come from a view and its preview disagreeing about that. Core computes the
        /// rows (it owns BandTextBox / KeyBandBox); the views only paint them.
        /// </summary>
        public struct TextRow
        {
            public string Text;
            public int X;
            public int Top;
            public string Colour;
        }

        /// <summary>
        /// The caption's rows, positioned inside a band that sits `bandTop` px down from the top of the
        /// page. Empty strings keep their row of pitch (BandHeight counts them), which is what makes the
        /// printed heading, the blank spacer and the two body lines land exactly on the band.
        /// </summary>
        public static List<TextRow> BandRows(IList<string> lines, IList<string> colours, int bandTop)
        {
            var rows = new List<TextRow>();
            if (lines == null) return rows;
            var box = BandTextBox(lines.Count);
            for (int i = 0; i < lines.Count; i++)
            {
                rows.Add(new TextRow
                {
                    Text = lines[i] ?? string.Empty,
                    X = BandX + box.X,
                    Top = bandTop + box.Y + i * RowStep,
                    Colour = colours != null && i < colours.Count ? colours[i] : "text"
                });
            }
            return rows;
        }

        /// <summary>
        /// The strip's two rows, positioned inside the page (not the strip): the prompt, then the player's
        /// key line. Same contract as <see cref="BandRows"/> -- top-down, in page pixels.
        /// </summary>
        public static List<TextRow> StripRows(string keyLine, string hintLine)
        {
            var box = KeyBandBox();
            return new List<TextRow>
            {
                new TextRow { Text = keyLine ?? string.Empty, X = box.X, Top = StripTop + box.Y, Colour = "signal" },
                new TextRow { Text = hintLine ?? string.Empty, X = box.X,
                              Top = StripTop + box.Y + RowStep, Colour = "textdim" }
            };
        }

        /// <summary>
        /// Where the caption's text block sits INSIDE the band, band-local, y DOWN from the band's top edge.
        /// The block is `rows` lines at the font's own 10 px pitch (last line needs no gap), centred in the
        /// band, so a two-line caption gets 7 px above and 8 below instead of sitting on the top pixel of
        /// the border. Before v97 the composer passed PadX/PadY and a height of bandH - 2*PadY straight to
        /// LinesToRects, which then laid the FIRST line at `glassTop - 7`: with a 40 px band that put the
        /// heading 3 px BELOW the top border and the last line half outside the band's bottom --
        /// the copy bled onto the room art and read as smear.
        /// </summary>
        public static KeyBox BandTextBox(int rows)
        {
            if (rows <= 0) return new KeyBox { X = BandX + PadX, Y = 0, W = TextW, H = 0 };
            int blockH = rows * RowStep - MonitorLineGap;              // 10 per row, no gap after the last
            int bandH = BandHeight(rows);
            return new KeyBox { X = PadX, Y = (bandH - blockH) / 2, W = TextW, H = blockH };
        }


        /// <summary>Wrap on words at `cols`. Same rule as LetterLayout.Wrap, which cannot be reused here
        /// because Core must not reference the Game assembly.</summary>
        public static List<string> Wrap(string text, int cols)
        {
            // ONE RULE, ONE COPY (v130.18). This used to hard-split a word longer than the line, which is how
            // the player came to read "CONTAIN / ED" on the monitor (orders/09, H32). TextWrap never cuts a
            // word: it moves it down whole, or marks it with '~' if no line can hold it.
            return TextWrap.Wrap(text, cols);
        }

        /// <summary>
        /// The one line the summary screen adds when the walk happened: a receipt, not a moral.
        /// Returns null on a clean day, because there is nothing to report.
        /// </summary>
        public static string SummaryLine(int corruption, IList<SweepTrace> traces)
        {
            if (!Sweep.HasSweep(corruption) || traces == null || traces.Count == 0) return null;
            int worst = 0;
            for (int i = 0; i < traces.Count; i++) if (traces[i].Severity > worst) worst = traces[i].Severity;
            string where = Sweep.FinalFloor(traces).ToUpperInvariant();
            return "THE WALK ENDED AT THE " + where + ". " + traces.Count +
                   (traces.Count == 1 ? " THING" : " THINGS") + " WERE NOT YOURS.";
        }
    }
}
