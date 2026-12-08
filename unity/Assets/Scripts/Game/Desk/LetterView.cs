// HR//0D -- LetterView: the full-screen paperwork. This is where the player actually READS.
// Assembly: HRZeroDay.Game  (UnityEngine)
// Owner: Agent (written) / Dev A (owns it afterwards). Started 2026-11-26.
//
// WHY A SEPARATE VIEW (user decision 2026-11-26, option c)
//   The 142x88 CRT glass is 20 columns x 9 rows. That is enough for a card, not for prose. The brief
//   says the screen hosts the email/letter -- so the letter gets a full 480x270 page that slides over
//   the desk, and the CRT keeps the card: day, trust, who is sitting in front of you, "> READ LETTER".
//
// WHAT THE PLAYER DOES HERE
//   Read the letter. Spot what is wrong with it. Either FLAG it (money demand, pressure, wrong
//   reference, template language) or RETURN to the desk and stamp the applicant. Flagging does not
//   decide the hire -- it records EVIDENCE, which is what the debrief is built from.
//
// LINE BUDGET (this is the whole design constraint)
//   480x270, 5x7 font, letterGap 2, lineGap 3 -> 68 columns x 27 rows.
//   Title 1 + rule 1 + body 16 + signature 2 + flag prompt 3 = 23 rows. Fits with air to spare.

using System;
using System.Collections.Generic;
using HRZeroDay.Core.Data;
using UnityEngine;

namespace HRZeroDay.Game
{
    public static class LetterLayout
    {
        /// <summary>
        /// THE PAGE IS PRINTED AT A READABLE LEVEL (v130.27, BUG-109).
        ///
        /// The CRT escapes the "tiny text" problem by rasterising 5x7 glyphs into a 175x116 glass and letting
        /// the camera scale that sprite up. The letter's page is 456x246 -- full screen -- so the texture is
        /// drawn 1:1 and a 5 px glyph stays 5 px. A page of prose at 5 px is a wash of ink; the player's
        /// words for it were "fills the screen with white with no way out". The page now draws each atlas
        /// pixel as a 2x2 block, and every number below is DERIVED from that, so the columns and rows can
        /// never drift from the pen.
        /// </summary>
        public const int TextScale = 2;
        /// <summary>Painted width of one character cell: (5 + 2) * 2 = 14 px.</summary>
        public const int CellStep = (MonitorScreen.GlyphW + MonitorScreen.LetterGap) * TextScale;
        /// <summary>Painted height of one line: (7 + 3) * 2 = 20 px.</summary>
        public const int LineStep = TextPanel.LineAdvance * TextScale;

        // THE PAPER, and what the painter can actually put on it. These are asked of the painter at the
        // painter's own scale (TextPanel.ColumnsThatFit / RowsThatFit) instead of being written down here,
        // because every previous drift in this file came from a hand-counted number outliving the pen:
        //   * 63 columns became a 68-column rule that truncated to '-----~';
        //   * a 0 px inset clipped the title's first glyph against the paper edge;
        //   * a 12-row budget at 2x claimed a row the painter silently dropped (BUG-109).
        // The count is 31 cells of 14 px across 440 px of text, and 11 lines of 20 px down 230 px of text.
        public const int PaperW = 456;
        public const int PaperH = 246;
        public const int Inset = 8;
        /// <summary>
        /// ---- THE PROSE STARTS AFTER THE SPINE (v130.32, BUG-128).
        ///
        /// The flag tabs are the letter's own controls and they live in a margin down the paper's left edge
        /// (HudRules.FlagX 14..26). At v130.31 that margin did not exist: the tabs sat at x 6..18 while the
        /// prose started at x 20, so every tab's right edge touched the first letter of the line and the first
        /// tab's left edge hung 6 px off the paper. The player's screenshot reads "EAR [NAME]." -- the "1"
        /// tab is standing on the "D".
        ///
        /// A page that carries controls reserves a gutter for them. THE PROSE'S LEFT EDGE IS NOW 55: the
        /// tabs are 24 px wide at x 14 (HudRules.FlagX..FlagW), so the gutter is 14..38, then 17 px of clear
        /// air before the pen. 55 is not a taste: it is the smallest pen origin on the 14 px cell grid that
        /// clears the tabs by more than one cell, because the painter can only start on a cell boundary
        /// (20 + 14 = 34, which leaves the tab's last column touching the first letter -- measured, and the
        /// reason the first render of this fix still read "1DEAR"; 20 + 2*14 = 48, and that reads).
        /// The pen draws at canvas x = 12 (paper) + 8 (inset) = 20 in the page's own buffer, so it is nudged
        /// right by PROSE_LEFT - 20. The column budget is re-derived from the painter's own geometry.
        /// </summary>
        public const int PROSE_LEFT = 55;
        /// <summary>
        /// Characters across the prose between PROSE_LEFT and the paper's right margin: 28.
        ///
        /// The arithmetic is the paper's, not a taste: PROSE_LEFT 55 + 28 cells of 14 px = 447, and the paper's
        /// inside edge is 454 -- 7 px of right margin. At 29 cells the line ends at 461 and the painter DROPS the
        /// last character (measured: "REQUIREMENTS AND I MEET EVERY" is 28 of the 29 the page had room to wrap).
        /// A column the painter refuses is a column of prose lost on every line, which is BUG-109's class.
        /// </summary>
        public const int Cols = 28;
        /// <summary>Characters the painter would allow at this scale -- the gate compares Cols against it.</summary>
        public static readonly int ColsThatFit = TextPanel.ColumnsThatFit(PaperW, TextScale);
        /// <summary>Full lines the paper holds at TextScale (11), by the painter's own geometry.</summary>
        public static readonly int RowsThatFit = TextPanel.RowsThatFit(PaperH, TextScale);
        /// <summary>
        /// THE ROW BUDGET IS ONE SUM (v130.27). At 2x the page holds 11 rows, and they are spent as:
        ///   title 1 + rule 1 + body 5 + gap 1 + sign-off 1 + prompt 1 + way out 1 = 11.
        /// The gap is not padding -- a letter whose sender line is welded to the last sentence reads like a
        /// form, and the first 2x preview showed exactly that. The letter gate asserts this sum, because the
        /// earlier version kept BodyRows as a separate guess and the sign-off silently overwrote a prose
        /// line when the two disagreed. Change the body and the total together or the gate stops you.
        /// </summary>
        public const int BodyRows = 5;
        public const int TotalRows = 11;

        /// <summary>The paper in canvas px (the frame the HUD paints the sheet on). Nothing places a sprite on
        /// this rect any more -- it is the page's own geometry, and the gates measure against it.</summary>
        public static MonitorScreen.GlassRect PaperRect()
            => new MonitorScreen.GlassRect { x = 12, y = 12, w = 456, h = 246 };

        /// <summary>The inset text area inside the paper: the region the HUD-painted page prints into.</summary>
        public static MonitorScreen.GlassRect TextRect()
            => new MonitorScreen.GlassRect
            {
                x = 12 + Inset, y = 12 + Inset,
                w = 456 - 2 * Inset, h = 246 - 2 * Inset
            };

        public static int GlyphW => MonitorScreen.GlyphW;
        public static int GlyphH => MonitorScreen.GlyphH;
        public static int LetterGap => MonitorScreen.LetterGap;
        public static int LineGap => MonitorScreen.LineGap;

        /// <summary>
        /// Wrap on words, keeping the letter's blank lines. ONE RULE, ONE COPY (v130.18): the three cases live in
        /// Core/Rules/TextWrap.cs. This used to append '~' and carry the rest of an over-long token to the next
        /// line, which printed the tail as if it were a word -- the same hard split the player read on the
        /// monitor as "CONTAIN / ED" (orders/09, H32).
        /// </summary>
        public static List<string> Wrap(string text, int cols)
        {
            if (cols <= 0) cols = Cols;
            var output = new List<string>();
            foreach (var paragraph in (text ?? string.Empty).Replace("\r\n", "\n").Split('\n'))
            {
                if (paragraph.Length == 0) { output.Add(string.Empty); continue; }
                const string linkPrefix = "APPLICATION LINK: ";
                if (paragraph.StartsWith(linkPrefix, StringComparison.Ordinal))
                {
                    output.AddRange(HRZeroDay.Core.Rules.TextWrap.Wrap("APPLICATION LINK:", cols));
                    string address = paragraph.Substring(linkPrefix.Length);
                    output.AddRange(HRZeroDay.Core.Rules.TextWrap.WrapAddress(address, cols));
                }
                else output.AddRange(HRZeroDay.Core.Rules.TextWrap.Wrap(paragraph, cols));
            }
            return output;
        }

        /// <summary>
        /// THE FLAG'S SHORT NAME (v130.31, BUG-123). The player, sent the letter: "we have a 1 2 3 4 5 buttons on
        /// the left side which I'm wondering about". He was wondering because the page never told him: five black
        /// tabs with a numeral on them, sitting where the letter's own text runs, and not one word about what they
        /// flag. The options have had labels since v130.5 -- "ASKING FOR MONEY / FEES" and four more -- and the
        /// page printed none of them.
        ///
        /// THE RULE FROM v130.31 ON: a control that has a name prints it. Five tabs down the left spine cannot hold
        /// a whole label at 13 px, so the tab prints a short form and the page prints the full list on its own
        /// rows, under the prompt. That is where the player looks after reading the letter, and it is where the
        /// numbers stop being a mystery.
        /// </summary>
        public static string ShortFlag(string label, int max)
        {
            string up = (label ?? string.Empty).Trim().ToUpperInvariant();
            if (max <= 0 || up.Length <= max) return up;
            return up.Substring(0, max - 1) + "~";     // '~' is the game's own mark for a cut, never a wrap
        }
    }

    /// <summary>One page of text, already wrapped and paginated. Pure data -- no Unity.</summary>
    public sealed class LetterPage
    {
        public string title;
        public List<string> body = new List<string>();
        public string signature;
        public string flagPrompt;
        public int page, pageCount;
        /// <summary>The flag options, in tab order, and how many of them are ticked right now (v130.31).</summary>
        public List<string> flagList;
        public int flaggedCount;
        /// <summary>Which flag the player is on (-1 for none): the prompt row names it (v130.31, BUG-123).</summary>
        public int flagPromptIndex = -1;
        public bool HasNext { get { return page < pageCount; } }
        public bool HasPrev { get { return page > 1; } }

        /// <summary>The rule is drawn from the same budget the body wraps to, never a magic number.</summary>
        public static string Rule => new string('-', LetterLayout.Cols);

        /// <summary>
        /// THE TURN ROW'S WORDS (v130.31, BUG-122). One place, read by the painter and by any gate that wants to
        /// know what a page promises: CLOSE and the two turns, in the order the pads are laid out -- and the
        /// keys AFTER them, in brackets, because a key is a shortcut and never the control (standing order 42).
        /// </summary>


        /// <summary>
        /// THE RULE, WITH THE SHEET NUMBER AT ITS RIGHT END: "------------------- 1/3" on the 29-cell line. The
        /// number replaces the last cells of the dashes rather than any cell of the letterhead, so no title and no
        /// applicant's name is ever cut to fit a page number.
        /// </summary>
        public static string RuledWithCounter(int page, int pageCount)
        {
            if (pageCount <= 1) return Rule;
            string number = page.ToString() + "/" + pageCount.ToString();
            int dashes = LetterLayout.Cols - number.Length - 1;
            if (dashes < 0) dashes = 0;
            return new string('-', dashes) + " " + number;
        }

        /// <summary>
        /// RETIRED (v130.32). The row this built is not printed any more, and it is kept only so the v130.31 gate
        /// that reads it has something honest to read: it now returns the empty string, which is what the page
        /// prints. A page's controls name themselves.
        /// </summary>
        public string TurnRow(int page, int pageCount)
        {
            // ---- THE ROW ONLY NAMES WHAT IS ON THE ROW (v130.31, BUG-125).
            //
            // The first draft printed "CLOSE   PREV   NEXT" and drew only PREV and NEXT, because CLOSE had just
            // moved to the paper's top-left corner (BUG-124) -- so the copy promised a pad in a place the pad was
            // not. That is this round's own fault one layer down, and it is the reason the words here are built
            // from what the footer DRAWS: the two pads and the sheet counter, nothing else. The exit is announced
            // by the exit itself, in the corner where the player already looks for it.
            return string.Empty;
        }

        /// <summary>
        /// Total rows this page needs, so the caller can assert it fits before drawing.
        /// v130.27: this USED to be a hand-kept reflection of ToLines (1 + 1 + body + 2 + 3) and the two
        /// drifted the moment the row budget changed -- a gate that counts its own arithmetic instead of
        /// the painter's is a gate that agrees with itself. It now counts the rows ToLines actually returns.
        /// </summary>
        public int RequiredRows => ToLines().Count;

        public List<MonitorScreen.LineSpec> ToLines()
        {
            // ---- THE SHEET COUNTER RIDES THE RULE (v130.32, BUG-127).
            //
            // "1/3" used to sit in a copy row under the prose, next to the words PREV and NEXT, where it read as a
            // third button. It belongs on the sheet -- but NOT on the title row: right-aligning it there cost the
            // applicant's own name, which the first render of this fix truncated to "MARIA SANT" (a name is data,
            // and a page number may never eat data). So it takes the right-hand end of the dashed rule, which is
            // exactly what a rule's last cells are for: "------- 1/3". One line, nothing moved, nothing lost.
            var lines = new List<MonitorScreen.LineSpec>
            {
                new MonitorScreen.LineSpec(title ?? string.Empty, "warn"),
                new MonitorScreen.LineSpec(RuledWithCounter(page, pageCount), "line")
            };
            for (int i = 0; i < body.Count; i++)
                lines.Add(new MonitorScreen.LineSpec(body[i], "text"));

            // THE SIGN-OFF SITS UNDER THE PROSE, WHERE A SIGN-OFF BELONGS (v130.27, BUG-109). The first cut
            // of the 2x page appended it after six full body rows, which pushed it into the prompt's row --
            // the preview read "AT NINE IN / REGARDS," and the sender was gone, while every constant still
            // claimed to fit. It now takes the row after the last body line, and only when that row is free.
            if (!string.IsNullOrEmpty(signature))
            {
                if (lines.Count + 2 <= LetterLayout.TotalRows - 2)
                    lines.Add(new MonitorScreen.LineSpec(string.Empty, "text"));   // the gap above the sign-off
                lines.Add(new MonitorScreen.LineSpec(signature, "textdim"));
            }

            int wanted = LetterLayout.TotalRows - 2;                    // reserve the prompt and the way out
            while (lines.Count < wanted) lines.Add(new MonitorScreen.LineSpec(string.Empty, "text"));

            // the prompt row: the flag under the player's finger, or the question
            string prompt = flagPrompt ?? "> FLAG WHAT IS WRONG";
            if (flagList != null && flagPromptIndex >= 0 && flagPromptIndex < flagList.Count)
            {
                string name = LetterLayout.ShortFlag(flagList[flagPromptIndex], LetterLayout.Cols - 2);
                if (!string.IsNullOrEmpty(name)) prompt = (flagPromptIndex + 1).ToString() + " " + name;
            }
            lines.Add(new MonitorScreen.LineSpec(prompt, "warn"));

            // ---- AND WHAT THE NUMBERS MEAN (v130.31, BUG-123), WITHOUT SPENDING A ROW.
            //
            // Five rows of legend under the prompt do not fit: the page's budget is 11 rows and every one of them
            // is spoken for (title, rule, five of prose, gap, sign-off, prompt, way out). Squeezing the legend in
            // would have cost two lines of the letter on every sheet, and the letter is the game.
            //
            // So the prompt row does the work it is already in the right place for. It says "FLAG WHAT IS WRONG"
            // until the player touches a tab; then it names THAT flag in full -- "1 ASKING FOR MONEY / FEES" -- and
            // goes back when the finger lifts. That is one row, no budget, and it answers the question he actually
            // asked ("what are these 1 2 3 4 5 buttons"), at the moment he is asking it. A pointer hover does the
            // same thing on a desktop. `flagList` is the page's own list of flags, in tab order, set by the open
            // path; `flagPromptIndex` is which one the player is on, set by the HUD before it paints.

            // THE WAY OUT IS PART OF THE PAGE (v130.27, BUG-109). The player's own words: "no way out unless
            // clicking in the same place as the letter button". A page that covers the desk and does not say
            // how to leave it is a trap whatever its contrast is. Two exits are honoured (X, ESC) and the
            // LETTER plate toggles it; this line is the shortest true sentence about them.
            // ---- THE COPY ROW IS GONE (v130.32, BUG-127). IT IS THE PLAYER'S OWN REPORT.
            //
            // v130.31 "fixed" this row twice: first to name the pads instead of the keys, then to name only the
            // pads it drew. Both versions left a 2x line of type -- "CLOSE   PREV   NEXT   1/3" -- one row ABOVE
            // three 1x pads, 20 px of glyph over a 12 px plate. The player's words: "unclickable text prev and
            // next while also having an actual button". He was pressing the word, because the word was bigger
            // and it was where his eye already was, and the word is not a control.
            //
            // There is no third version of this row. A page's controls are painted objects on the control band
            // (ControlRow, y 232..258 now 26 px tall); a page does not ALSO print their names in type. The one
            // thing the row still carried that is not on a pad is the sheet counter, and that belongs in the
            // letterhead where a sheet's "1/3" belongs -- see the title line.
            return lines;
        }
    }

    /// <summary>Splits a letter into pages of at most BodyRows wrapped lines.</summary>
    public static class LetterPaginator
    {
        public static List<LetterPage> Paginate(string title, string body, string signature,
                                                string flagPrompt, int bodyRows = LetterLayout.BodyRows,
                                                int cols = 0,
                                                List<string> flagLabels = null, int flaggedCount = 0)
        {
            // cols = 0 means "as many as the paper holds", asked of the painter rather than defaulted to a
            // constant that could outlive it
            if (cols <= 0) cols = LetterLayout.Cols;
            var wrapped = LetterLayout.Wrap(body, cols);
            var pages = new List<LetterPage>();
            if (wrapped.Count == 0) wrapped.Add(string.Empty);

            // PAGES ARE BALANCED, NOT FILLED TO THE BRIM (v130.27). Filling each sheet to `bodyRows` and
            // letting the last one take what is left produced a final page holding a single line of prose --
            // "Thank you." alone on a sheet, which reads as a printing fault. The 2x page makes this worse
            // because the sheet holds five rows instead of sixteen. Even shares fix it: 54 lines still make
            // 11 pages, but they are 5,5,5,4,... instead of 5,5,5,1.
            int count = wrapped.Count;
            int sheets = Math.Max(1, (count + bodyRows - 1) / bodyRows);
            // never fewer than two lines on a sheet while another sheet has room to give
            while (sheets > 1 && count / sheets < 2 && (count + sheets - 1) / sheets <= bodyRows) sheets--;
            int baseLen = count / sheets;
            int extra = count % sheets;
            int at = 0;
            for (int sheet = 0; sheet < sheets; sheet++)
            {
                int take = baseLen + (sheet < extra ? 1 : 0);
                // THE SIGN-OFF BELONGS TO THE LAST PAGE (v130.27). A signature repeated at the foot of every
                // sheet is not how a letter reads, and each repeat costs a prose row on a page whose rows
                // are now scarce enough to matter.
                var page = new LetterPage
                {
                    title = title,
                    signature = sheet == sheets - 1 ? signature : null,
                    flagPrompt = flagPrompt
                };
                for (int j = at; j < at + take && j < count; j++) page.body.Add(wrapped[j]);
                at += take;
                pages.Add(page);
            }
            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].page = i + 1;
                pages[i].pageCount = pages.Count;
            }
            // EVERY SHEET CARRIES THE FLAG LIST (v130.31, BUG-123): the numbers are on the spine of every page, so
            // the words that explain them must be on every page too. A list printed only on sheet one explains
            // four of the five numbers the player is looking at.
            if (flagLabels != null)
                foreach (var p in pages) { p.flagList = flagLabels; p.flaggedCount = flaggedCount; }
            return pages;
        }
    }

    // (FlagOption / LetterFlags moved to HRZeroDay.Core.Data on 2026-11-26: a flag is a RULE.)

    /// <summary>What the flag panel is doing right now.</summary>
    public sealed class LetterSession
    {
        public ApplicantRecord applicant;
        public List<LetterPage> pages = new List<LetterPage>();
        public List<FlagOption> flags = new List<FlagOption>();
        public HashSet<string> flagged = new HashSet<string>();
        public int pageIndex;

        public LetterPage Current => pages.Count == 0 ? null : pages[Math.Min(pageIndex, pages.Count - 1)];
        public bool HasOpenFlags => flagged.Count > 0;

        /// <summary>Score of the flags against the hidden truth: +1 right, -1 wrong. Shown in debrief.</summary>
        public int Score
        {
            get
            {
                int s = 0;
                foreach (var f in flags)
                {
                    bool picked = flagged.Contains(f.id);
                    if (picked && f.isReal) s += 1;
                    else if (picked && !f.isReal) s -= 1;
                }
                return s;
            }
        }

        public void Toggle(string flagId)
        {
            if (flagged.Contains(flagId)) flagged.Remove(flagId);
            else flagged.Add(flagId);
        }

        public void Next() { if (pageIndex + 1 < pages.Count) pageIndex++; }
        public void Prev() { if (pageIndex > 0) pageIndex--; }
    }

    /// <summary>
    /// The MonoBehaviour. It deliberately knows nothing about layout beyond "fill this page".
    /// It owns no renderer at all (v130.30): the HUD paints the page into its own plate through `Paint`, so the
    /// whole game has exactly one font path AND one place a full-screen page can be drawn.
    /// </summary>
    public sealed class LetterView : MonoBehaviour
    {
        /// <summary>
        /// THE PAPER INKS, IN ONE PLACE (v130.6, BUG-046).
        ///
        /// The letter is cream paper in a dark room, so it needs the opposite inks from every other surface:
        /// dark text, dim warning. That recolouring used to be six inline assignments against the SHARED
        /// palette dictionary, which meant building the letter recoloured the whole game's text for the rest
        /// of the run (the player's "text became hard to see again", three rounds running).
        ///
        /// It is a pure function now: give it the shipped palette, get back a NEW dictionary for the paper.
        /// Nothing shared is touched, it can be tested without a scene, and the debrief's ink is provably not
        /// the letter's ink.
        /// </summary>
        public static Dictionary<string, Color32> PaperInks(Dictionary<string, Color32> shipped)
        {
            var palette = shipped == null
                ? new Dictionary<string, Color32>()
                : new Dictionary<string, Color32>(shipped);
            Color32 ink = palette.ContainsKey("ink") ? palette["ink"] : new Color32(42, 33, 24, 255);
            Color32 paperdim = palette.ContainsKey("paperdim") ? palette["paperdim"] : new Color32(138, 109, 59, 255);
            palette["text"] = ink;
            palette["textdim"] = ink;
            palette["warn"] = paperdim;
            palette["line"] = paperdim;
            palette["muted"] = paperdim;
            palette["signal"] = ink;
            return palette;
        }

        public const string RootName = "LetterView";
        private const string AtlasResource = "fonts/monitor_font_5x7";
        // Two assets, one path: Resources.Load<Texture2D>("fonts/x") resolves x.png and
        // Resources.Load<TextAsset>("fonts/x") resolves x.json. Adding ".json" to the path makes
        // Unity look for x.json.json and returns null -- caught in Play mode, not by syntax checks.

        public GameObject root;              // the panel that gets shown/hidden
        // v130.30: the page owns NO renderer, and no scene hands it one. The HUD's own plate paints the page
        // (see Paint), because that is the only path a full-screen page has ever rendered on the player's box.
        // `paper` and `textLayer` are gone with the scene code that built them -- a field a scene assigns and
        // nothing draws through is a renderer the next round would try to fix instead of delete.

        public LetterSession session { get; private set; }
        private IGlyphSource _glyphs;
        private Color32 _bg = new Color32(0xf2, 0xe8, 0xd5, 0xff);   // paper
        private MonitorScreen.GlassRect _page;
        private bool _ready;

        /// <summary>The labels of a flag set, in tab order -- one list, read by both open paths (v130.31).</summary>
        public static List<string> LabelsOf(List<FlagOption> flags)
        {
            var labels = new List<string>();
            if (flags != null) foreach (var f in flags) labels.Add(f == null ? string.Empty : f.label);
            return labels;
        }

        public bool Open(ApplicantRecord applicant, string letterBody, string signature)
        {
            if (!_ready && !Initialise()) return false;

            string title = applicant != null
                ? "COVER LETTER  " + (applicant.fullName ?? "").ToUpperInvariant()
                : "COVER LETTER";
            session = new LetterSession
            {
                applicant = applicant,
                pages = LetterPaginator.Paginate(title, letterBody, signature, null, cols: 0,
                                                 flagLabels: LabelsOf(LetterFlags.Build(applicant, letterBody + "\n" + signature)),
                                                 flaggedCount: 0),
                flags = LetterFlags.Build(applicant, letterBody + "\n" + signature)
            };
            if (root != null) root.SetActive(true);
            Repaint();
            return true;
        }

        /// <summary>
        /// Opens the letter the DeskSession already generated. This is the path the game uses: the
        /// flags (and their hidden isReal) are decided once by Paperwork.For, never re-derived here.
        /// The flagged set is shared with Paperwork so the HUD and the scoring see the same choices.
        /// </summary>
        /// <summary>
        /// THE TEST SEAM (v130.31). Opens a session directly, so a gate can paint a real page without a scene,
        /// an atlas load or a MonoBehaviour lifecycle. It sets the session and nothing else -- no repaint, no
        /// state, no side effect a running game could reach: `Open` and `OpenPaperwork` are the only paths the
        /// game itself takes, and this one is not reachable from any control.
        /// </summary>
        public void SetSessionForTest(LetterSession s) { session = s; }

        public bool OpenPaperwork(Paperwork paper)
        {
            if (paper == null) return false;
            if (!_ready && !Initialise()) return false;
            session = new LetterSession
            {
                applicant = paper.applicant,
                pages = LetterPaginator.Paginate(paper.title, paper.body, paper.signature,
                                                 "> FLAG WHAT IS WRONG", cols: 0,
                                                 flagLabels: LabelsOf(paper.flags),
                                                 flaggedCount: paper.flagged == null ? 0 : paper.flagged.Count),
                flags = paper.flags,
                flagged = paper.flagged
            };
            if (root != null) root.SetActive(true);
            Repaint();
            return true;
        }

        public void Close()
        {
            if (root != null) root.SetActive(false);
        }

        public void ToggleFlag(string id) { if (session != null) { session.Toggle(id); Repaint(); } }
        public void NextPage() { if (session != null) { session.Next(); Repaint(); } }
        public void PrevPage() { if (session != null) { session.Prev(); Repaint(); } }

        private bool Initialise()
        {
            var tex = Resources.Load<Texture2D>(AtlasResource);
            var metrics = Resources.Load<TextAsset>(AtlasResource);
            if (tex == null)
            {
                Debug.LogError("LetterView: Resources/" + AtlasResource + ".png missing. " +
                               "Run HR//0D > Publish Art To Resources, then Import Art Kit.");
                return false;
            }
            if (metrics == null)
            {
                Debug.LogError("LetterView: Resources/" + AtlasResource + ".json missing. " +
                               "Run HR//0D > Publish Art To Resources.");
                return false;
            }
            // ON PAPER the ink must be dark: the monitor palette's "text" is near-white (230,241,255)
            // for a dark tube, and on cream paper (242,232,213) it is invisible -- caught in Play mode
            // (white-on-cream letter). Mirror tools/comp/preview_letter.py PAPER_INKS here.
            // ---- THE LETTER GETS ITS OWN COPY (v130.6, BUG-046).
            //
            // This was `var palette = MonitorScreenView.PaletteCached;` -- THE shared dictionary, cached and
            // handed to every other view in the game. The six lines below then did what they were written to
            // do (paper wants dark ink) by MUTATING that shared copy. So the moment the letter was built --
            // which is at scene build, before the player ever opens it -- `text`, `textdim`, `warn`, `line`,
            // `muted` and `signal` became PAPER inks (near-black) for the whole game: the debrief's body, the
            // HUD, the read-out, the intro.
            //
            // That is the player's recurring report, three rounds running: "text became hard to see again".
            // It was never a contrast decision that regressed -- it was one view repainting another view's
            // palette through a shared reference. Measured on his own screenshot: the debrief body was drawn
            // in #14100c on a #131926 panel, a 0.03 luma gap.
            var palette = PaperInks(MonitorScreenView.PaletteReadOnly);
            _glyphs = MonitorScreenView.Load("fonts/monitor_font_5x7", palette);

            // THE TEXT AREA (v130.29). The page is painted by the HUD into the HUD's own buffer, so this
            // view no longer creates a texture, a sprite, or a renderer of its own -- those were the three
            // things that could fail silently between a correct buffer and a blank screen on the player's box.
            _page = LetterLayout.TextRect();

            _ready = true;
            return true;
        }

        /// <summary>
        /// THE PAGE CHANGED: nothing to push, because the HUD asks for the page every frame it is open.
        ///
        /// This used to composite a texture and hand it to a SpriteRenderer. It no longer can fail, and it no
        /// longer has to be called: `Paint` reads the session when the HUD paints (v130.29, BUG-111).
        /// </summary>
        private void Repaint()
        {
            if (session == null || session.Current == null) return;
            // the scale is a property of the page, not of the paint, so keep the one number the gates read
            _page = LetterLayout.TextRect();
        }

        /// <summary>
        /// The sheet the player gets when the letter cannot be printed (v130.28, BUG-111). No fonts, no
        /// lines, no glyph source: a paper fill, its rule, and a bold mark that says the page is broken. It
        /// is drawn from numbers alone so it cannot fail, which is the whole point of it existing.
        /// </summary>
        public static Color32[] FailurePage(int w, int h, Color32 fill, Color32 ink)
        {
            if (w <= 2 || h <= 2) return new Color32[Math.Max(1, w * h)];
            var buf = new Color32[w * h];
            for (int i = 0; i < buf.Length; i++) buf[i] = fill;
            for (int x = 0; x < w; x++) { buf[x] = ink; buf[(h - 1) * w + x] = ink; }
            for (int y = 0; y < h; y++) { buf[y * w] = ink; buf[y * w + w - 1] = ink; }

            // A CROSSED-OUT BAND across the upper third: three bars, unmistakable at any scale, and not a
            // shape anyone would read as "this page is simply still printing".
            int bandTop = h / 3, bandH = h / 12;
            if (bandH < 3) bandH = 3;
            int inset = w / 8;
            for (int b = 0; b < 3; b++)
            {
                int top = bandTop + b * (bandH * 2);
                for (int y = top; y < top + bandH && y < h - 2; y++)
                {
                    if (y < 1) continue;
                    for (int x = inset; x < w - inset; x++) buf[y * w + x] = ink;
                }
            }
            // and the mark they cross: a diagonal slash, so the band reads as "no" rather than "loading".
            // THE STROKE WIDTH IS DERIVED FROM THE SLOPE (v130.28). The sheet is wider than it is tall, so
            // the slash advances about four pixels for every row; a fixed +/-1 pen left a dotted line that
            // read as a printing artefact rather than a mark. The half-width is the step per row, so the
            // stroke is continuous at any paper size.
            int lo = h / 3, hi = h - h / 3;
            int span = Math.Max(1, hi - lo);
            int slope = (w - 2 * inset) / span;
            int reach = slope + 1;
            for (int y = lo; y < hi; y++)
            {
                int x = inset + (int)((long)(y - lo) * (w - 2 * inset) / span);
                for (int d = -reach; d <= reach; d++)
                {
                    int xx = x + d;
                    if (xx > 0 && xx < w - 1) buf[y * w + xx] = ink;
                }
            }
            return buf;
        }

        /// <summary>
        /// How many glyphs the page printed the last time it was painted (v130.28, BUG-111). Zero means the
        /// sheet is blank, which is a failure, not a state; the gate reads this number.
        /// </summary>
        public int GlyphsOnThePage { get; private set; }

        /// <summary>
        /// THE PAGE IS PAINTED BY THE HUD, NOT BY A SPRITE OF ITS OWN (v130.29, BUG-111 -- the third attempt,
        /// and the first one grounded in a measurement).
        ///
        /// Why this had to change. The player's blank page was measured twice, a version apart, and came back
        /// IDENTICAL: 381,150 cream pixels inside the dark frame, 0 ink, not even the 1 px rule the page has
        /// always drawn. A page whose text failed would still show its rule; a page that is uniformly cream is
        /// a renderer drawing an untextured fill. Meanwhile the HELP page -- which he sent me at the same time,
        /// reading perfectly -- is painted into the HUD's own texture, and it is the only full-screen page in
        /// this game that has ever been readable on his machine.
        ///
        /// So the letter stops owning a SpriteRenderer at all. `DeskBootstrap` hands the HUD a reference to the
        /// open page (`HudModel.LetterPage`) and the HUD paints it, in the same buffer, through the same
        /// SetPixels32 call, as every surface the player has confirmed works. One painter, one texture, one
        /// place a page can fail -- and that place already shows its failure instead of going blank.
        ///
        /// Returns the number of glyphs inked, or -1 when there is no page to paint.
        /// </summary>
        public int Paint(Color32[] buffer, int w, int h, Dictionary<string, Color32> palette, IGlyphSource glyphs)
        {
            if (buffer == null || palette == null || glyphs == null) return -1;
            if (session == null || session.Current == null) return -1;
            // (the paper pen is built below, from the paper inks -- see BUG-129)

            // the page's own inks, built from the shipped palette and never written back to it (BUG-046)
            var ink = PaperInks(palette);
            Color32 border;
            if (!ink.TryGetValue("paperdim", out border) && !ink.TryGetValue("ink", out border))
                border = new Color32(0x8a, 0x6d, 0x3b, 0xff);

            int inked;
            // ---- THE PROSE IS NUDGED OFF THE SPINE (v130.32, BUG-128).
            //
            // TextPanel's pen starts at TextLeft (8 px) in the page's own buffer, i.e. canvas x 20. The letter
            // carries a control gutter down its left edge, so the prose starts at canvas x 34 -- and the nudge
            // is DERIVED (PROSE_LEFT - that pen origin), not a pixel count written here, so the pen and this
            // cannot drift.
            var copy = new List<string>();
            var colours = new List<string>();
            int cells = 0;
            {
                int origin = LetterLayout.PaperRect().x + TextPanel.TextLeft;      // 20: where the pen starts
                int want = LetterLayout.PROSE_LEFT - origin;                       // 35 px of gutter
                cells = (want + LetterLayout.CellStep - 1) / LetterLayout.CellStep;  // rounded UP to a cell
            }
            foreach (string line in PageLines())
                copy.Add(cells > 0 ? new string(' ', cells) + line : line);
            colours.AddRange(PageColours());
            // ---- THE PEN IS THE PAPER'S PEN (v130.32, BUG-129). MEASURED, on the player's own screenshot.
            //
            // `glyphs` is the HUD's atlas, and a glyph source carries the palette it was loaded with -- the
            // CRT's. So every colour key this page prints ("text", "warn", "muted") resolved to the MONITOR's
            // ink: near-white, on cream paper. His screenshot is the proof: "EAR [NAME]. I HAVE REVIEWED YOUR
            // REQUIREMENTS" is pale blue on #f2e8d5, and the only things that read are the letterhead and the
            // prompt, which are dim-brown. `PaperInks()` has been computed one line above since v130.6 and was
            // used only for the frame -- the words never went through it.
            //
            // The render in art/kit/reference never showed this because the Python preview applies PAPER_INKS
            // itself; the game did not. That is the whole reason this round built PageDump: a preview that
            // prettifies what the painter does hides exactly this class of fault.
            // THE PEN IS BUILT HERE, EVERY PAINT, FROM THE PAPER INKS. Not `_glyphs` (that field is only set by
            // Initialise, which a test seam never calls) and not the `glyphs` argument (the HUD's CRT pen).
            IGlyphSource pen = MonitorScreenView.Load(AtlasResource, ink);
            if (pen == null) pen = _glyphs != null ? (IGlyphSource)_glyphs : glyphs;

            // ---- THE SHEET IS A SHEET, NOT THE WHOLE SCREEN (v130.32, BUG-131). MEASURED, on the player's
            // screenshot and on this round's own render: the page was painted into the FULL 480x270 buffer, so the
            // cream ran to every edge and the desk -- the room the rest of the game is set in -- was gone. Every
            // number in LetterLayout says otherwise: PaperRect() is 456x246 at (12,12), TextRect() insets it by 8,
            // and PROSE_LEFT's own arithmetic ("paper 12 + pen 8 = 20") only holds if the pen is drawing into the
            // PAPER. The paint drifted from the layout and nothing measured it; PageDump did, in one render.
            //
            // Now the sheet is painted at the sheet's own size and composited into the canvas at the sheet's own
            // rect. What that buys, beyond the picture: the control band (y 232..258) becomes the sheet's BOTTOM
            // MARGIN instead of the last 26 px of the screen, the desk is visible around the page, and the frame
            // TextPanel draws is the sheet's frame.
            var paperRect = LetterLayout.PaperRect();
            var page = TextPanel.Paint(paperRect.w, paperRect.h, copy, colours, pen, _bg, border,
                                       LetterLayout.TextScale, out inked);
            if (page == null || inked == 0)
            {
                Debug.LogError("LetterView: the page painted " + (page == null ? "no buffer" : "0 glyphs") +
                               " -- showing the failure ON the page instead of a blank sheet.");
                page = FailurePage(paperRect.w, paperRect.h, _bg, border);
                inked = -1;
            }
            GlyphsOnThePage = inked;
            // the painter is PNG-ordered and the HUD's buffer is too: the HUD flips once, for everyone.
            // Everything outside the sheet is left as the caller cleared it -- transparent, so the desk shows.
            for (int y = 0; y < paperRect.h; y++)
            {
                int dst = (paperRect.y + y) * w + paperRect.x;
                if (paperRect.y + y >= h) break;
                int count = Math.Min(paperRect.w, w - paperRect.x);
                Array.Copy(page, y * paperRect.w, buffer, dst, count);
            }
            return inked;
        }

        /// <summary>The page's lines, top row first. One list, so the painter and the gates read the same one.</summary>
        public List<string> PageLines()
        {
            var copy = new List<string>();
            if (session == null || session.Current == null) return copy;
            foreach (var l in session.Current.ToLines()) copy.Add(l.text);
            return copy;
        }

        /// <summary>The colour key for each of those lines, in the same order.</summary>
        public List<string> PageColours()
        {
            var colours = new List<string>();
            if (session == null || session.Current == null) return colours;
            foreach (var l in session.Current.ToLines()) colours.Add(l.colour);
            return colours;
        }

        /// <summary>true while a page is open. The HUD asks this before painting it.</summary>
        public bool HasPage { get { return session != null && session.Current != null; } }
    }
}
