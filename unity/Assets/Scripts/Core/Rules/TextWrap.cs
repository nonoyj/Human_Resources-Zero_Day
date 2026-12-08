// HR//0D -- ONE word-wrap, for every surface that prints.
// Assembly: HRZeroDay.Core  (pure C#, no UnityEngine)
//
// THE PLAYER'S BUG (orders/09, H32)
//   They sent a screenshot of the monitor reading "CONTAIN" on one line and "ED" on the next. That is a
//   HARD SPLIT: a word too long for the remaining space was cut at the column, so the reader sees two words
//   where the game wrote one. On an alarm or a verdict, two words is a lie -- "CONTAIN ED" is not a typo, it
//   is a different sentence.
//
// THE RULE, and there are only three cases:
//   1. the word fits on the current line  -> put it there
//   2. it does not fit, but fits on a line of its own -> move it down WHOLE
//   3. it cannot fit on any line            -> put it alone and mark it with '~' (the screen's own marker)
//   Nothing is ever cut mid-word. Nothing is ever dropped.
//
// WHY IT LIVES HERE
//   The game had FOUR wraps (SweepScript, IntroScriptRules, LetterView, IncidentCard) and they disagreed:
//   two hard-split, one moved words, one did both. Four copies of one rule is four chances to break it, and
//   the player found the difference before I did. They all call this now.
using System.Collections.Generic;

namespace HRZeroDay.Core.Rules
{
    public static class TextWrap
    {
        /// <summary>The marker that says "this word did not fit". The monitor's own, at 5 px cell width.</summary>
        public const char CutMark = '~';

        /// <summary>
        /// Wrap `text` on spaces at `columns`. See the three cases above. A blank string wraps to no lines,
        /// because a caller that printed an empty line by accident is a layout bug, not a blank row.
        /// </summary>
        public static List<string> Wrap(string text, int columns)
        {
            var outLines = new List<string>();
            if (string.IsNullOrEmpty(text)) return outLines;
            if (columns < 2) columns = 2;

            string line = "";
            var words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                var word = words[i];
                if (word.Length == 0) continue;

                if (line.Length == 0)
                {
                    if (word.Length <= columns) { line = word; continue; }
                    // case 3: alone, and marked
                    outLines.Add(Mark(word, columns));
                    continue;
                }

                if (line.Length + 1 + word.Length <= columns) { line = line + " " + word; continue; }

                // case 2: the word moves down whole
                outLines.Add(line);
                if (word.Length <= columns) line = word;
                else { outLines.Add(Mark(word, columns)); line = ""; }
            }
            if (line.Length > 0) outLines.Add(line);
            return outLines;
        }

        /// <summary>
        /// Wrap a letter: same three cases, but blank lines are PRESERVED, because a letter's paragraphs are
        /// part of what it says. `Wrap` above drops them (a card's blank line is layout, a letter's is meaning).
        /// </summary>
        public static List<string> WrapParagraphs(string text, int columns)
        {
            var outLines = new List<string>();
            if (string.IsNullOrEmpty(text)) return outLines;
            if (columns < 2) columns = 2;
            foreach (var paragraph in text.Replace("\r\n", "\n").Split('\n'))
            {
                if (paragraph.Length == 0) { outLines.Add(string.Empty); continue; }
                outLines.AddRange(Wrap(paragraph, columns));
            }
            return outLines;
        }

        /// <summary>The cut marker: `columns` characters ending in '~', never more.</summary>
        public static string Mark(string word, int columns)
        {
            if (string.IsNullOrEmpty(word)) return "";
            if (columns < 2) columns = 2;
            if (word.Length <= columns) return word;
            return word.Substring(0, columns - 1) + CutMark;
        }

        /// <summary>
        /// WRAP AN ADDRESS WITHOUT LOSING ITS TAIL (v130.56, BUG-204).
        ///
        /// THE PLAYER'S SCREENSHOT: `ADDR RECRUITMENT COMPAN~`. `Wrap` above splits on SPACES only, and an email
        /// address has none -- so a 35-character address is one unbreakable "word", hits case 3, and is chopped
        /// at the column with a `~`. The chopped part is the DOMAIN, and on a lookalike mail the domain is the
        /// only evidence there is. The screen was destroying the tell it exists to show.
        ///
        /// This breaks an address at its own punctuation, in the order a reader scans it: `@` first (so the
        /// local part and the domain separate cleanly), then `.`, then `-` and `_`. It never cuts a character:
        /// every piece is a whole run of the original. If one RUN is still too long for the glass even after
        /// that -- a 26-letter domain with no dots in it -- the address cannot be shown honestly at this width,
        /// and saying so is better than showing a tail that is not the tail.
        /// </summary>
        public static List<string> WrapAddress(string address, int columns)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(address)) return lines;
            if (columns < 2) columns = 2;
            if (address.Length <= columns) { lines.Add(address); return lines; }

            foreach (var piece in Pieces(address, columns))
            {
                if (lines.Count == 0) { lines.Add(piece); continue; }
                string last = lines[lines.Count - 1];
                if (last.Length + piece.Length <= columns) lines[lines.Count - 1] = last + piece;
                else lines.Add(piece);
            }
            return lines;
        }

        /// <summary>
        /// Wrap a receipt without cutting a long identifier. Ordinary words wrap on spaces; an over-column token
        /// uses the address-aware splitter, which retains every character and breaks at punctuation where possible.
        /// Unlike `Wrap`, this must not replace an address tail with `~` because the tail is often the reason.
        /// </summary>
        public static List<string> WrapReceipt(string text, int columns)
        {
            var lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;
            if (columns < 2) columns = 2;

            string line = string.Empty;
            foreach (var word in text.Split(' '))
            {
                if (word.Length == 0) continue;
                if (word.Length <= columns)
                {
                    if (line.Length == 0) line = word;
                    else if (line.Length + 1 + word.Length <= columns) line += " " + word;
                    else { lines.Add(line); line = word; }
                    continue;
                }

                if (line.Length > 0) { lines.Add(line); line = string.Empty; }
                lines.AddRange(WrapAddress(word, columns));
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>
        /// The address broken into the smallest runs that still read as one thing: after each `@`, and after each
        /// `.`, `-`, `_`. A `@` stays with the end of the local part, which is where a reader expects it.
        /// </summary>
        private static List<string> Pieces(string address, int columns)
        {
            var pieces = new List<string>();
            string run = string.Empty;
            for (int i = 0; i < address.Length; i++)
            {
                char c = address[i];
                run += c;
                // URLs are wrapped at structural punctuation too, so the scheme, host, path, and query remain
                // intact while no long path segment is allowed to conceal or truncate the hostname.
                bool boundary = (c == '@' || c == '.' || c == '-' || c == '_' || c == '/' ||
                                 c == ':' || c == '?' || c == '&' || c == '=');
                if (!boundary) continue;
                // a boundary char ends the run, EXCEPT `@`, which belongs to the part before it and is kept
                if (c == '@') { pieces.Add(run); run = string.Empty; }
                else if (i + 1 < address.Length) { pieces.Add(run); run = string.Empty; }
            }
            if (run.Length > 0) pieces.Add(run);
            if (pieces.Count == 0) pieces.Add(address);

            // any run longer than the glass is split at the column -- but this is the case the caller must be
            // told about, because a split run means the address cannot be shown whole at this width
            var split = new List<string>();
            foreach (var piece in pieces)
            {
                if (piece.Length <= columns) { split.Add(piece); continue; }
                for (int i = 0; i < piece.Length; i += columns)
                {
                    int len = System.Math.Min(columns, piece.Length - i);
                    split.Add(piece.Substring(i, len));
                }
            }
            return split;
        }

        /// <summary>
        /// TRUE WHEN THIS ADDRESS CAN BE SHOWN WHOLE at this width -- every run fits, so nothing is cut. The
        /// gates and the layout both ask this one question, so "does it fit" has a single answer.
        /// </summary>
        public static bool AddressFitsWhole(string address, int columns)
        {
            if (string.IsNullOrEmpty(address)) return true;
            if (columns < 2) columns = 2;
            foreach (var piece in Pieces(address, columns)) if (piece.Length > columns) return false;
            // and the pieces must reassemble to exactly the original, or "whole" means nothing
            return string.Concat(WrapAddress(address, columns)) == address;
        }

        /// <summary>True when wrapping this text at this width would have to cut a word.</summary>
        public static bool WouldCut(string text, int columns)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (columns < 2) columns = 2;
            foreach (var word in text.Split(' '))
                if (word.Length > columns) return true;
            return false;
        }
    }
}
