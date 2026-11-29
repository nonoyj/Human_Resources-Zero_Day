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
