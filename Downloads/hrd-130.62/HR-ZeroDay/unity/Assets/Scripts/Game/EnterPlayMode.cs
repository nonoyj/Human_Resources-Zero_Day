// HR//0D -- WRITE DOWN WHAT ACTUALLY HAPPENED IN THE PLAYER, EVERY TIME THE GAME STARTS.
// Assembly: HRZeroDay.Game
//
// WHY THIS FILE EXISTS (v130.42's standing rule: "a screen that draws proves the renderer works and nothing
// else")
//
// The player presses Play the moment a bundle lands and sends a screenshot. From a screenshot I can read the
// console's last three lines and whether a sprite is visible -- and nothing about WHY. Two rounds have now
// gone into guessing at cause from a picture: BUG-152 (the camera had no tag, so the pointer was dead while
// the desk drew perfectly) and the 25 compile errors that arrived with no error text at all.
//
// So the game writes its own facts to a file he can attach:
//
//     <project>/Library/HRZeroDay-runtime.txt      ("Open Runtime Log" in the HR//0D menu opens it)
//
// It is written on the first frame, and rewritten whenever the game state changes, so the file always
// describes the last thing he did rather than the first. It records only facts the game already knows: the
// camera, the input handler the editor is running, whether art loaded, how many layers and hotspots were
// built. Nothing here can change what the game does -- every call is a read, inside a try/catch, and a
// failure to write the log is logged once and then ignored forever.
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HRZeroDay.Game
{
    public static class EnterPlayMode
    {
        private const string FileName = "HRZeroDay-runtime.txt";
        private static bool _warned;
        private static string _last;

        /// <summary>
        /// Appends one section to this run's log. `section` is the headline, `body` the facts.
        /// Safe to call from anywhere: a throw here can never stop the game.
        /// </summary>
        public static void Record(string section, string body)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("=== " + section + "  @ frame " + Time.frameCount + "  " + DateTime.Now.ToString("HH:mm:ss"));
                sb.AppendLine("unity        " + Application.unityVersion);
                sb.AppendLine("camera(s)    " + SummariseCameras());
                sb.AppendLine("input        " + DescribeInput());
                if (!string.IsNullOrEmpty(body)) sb.AppendLine(body.TrimEnd());
                sb.AppendLine();
                TryWrite(sb.ToString());
                // One console line per section, and only when the text changes -- the rule from BUG-154 is that
                // a log line inside a paint or an Update is a bug report lost, not that logging is forbidden.
                if (sb.ToString() != _last)
                {
                    _last = sb.ToString();
                    HrLog.WhenChanged("play." + section, section, "recorded in " + LogPath);
                }
            }
            catch (Exception) { /* the log must never be the reason Play fails */ }
        }

        public static string LogPath
        {
            get
            {
                try
                {
                    return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", FileName);
                }
                catch (Exception) { return FileName; }
            }
        }

        /// <summary>What the game believes about the pointer's two hard requirements: a tagged camera and an input handler.</summary>
        public static string DescribeInput()
        {
            var sb = new StringBuilder();
            try
            {
                var cam = Camera.main;
                sb.Append(cam == null ? "Camera.main = NULL (the pointer cannot convert a screen point)"
                                      : "Camera.main = " + cam.name + " tag=" + cam.tag);
                sb.Append(" | ");
                sb.Append(UnityEngine.InputSystem.Mouse.current == null
                              ? "Mouse.current = NULL (is 'Active Input Handling' set to Input System Package?)"
                              : "Mouse.current = present");
                sb.Append(" | ");
                sb.Append(UnityEngine.InputSystem.Keyboard.current == null
                              ? "Keyboard.current = NULL"
                              : "Keyboard.current = present");
            }
            catch (Exception ex) { sb.Append("input probe failed: " + ex.GetType().Name); }
            return sb.ToString();
        }

        private static string SummariseCameras()
        {
            try
            {
                var cams = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
                if (cams == null || cams.Length == 0) return "none in the scene";
                var sb = new StringBuilder();
                for (int i = 0; i < cams.Length; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(cams[i].name + " tag=" + cams[i].tag + " ortho=" + cams[i].orthographic
                              + " size=" + cams[i].orthographicSize + " enabled=" + cams[i].enabled);
                }
                return sb.ToString();
            }
            catch (Exception ex) { return "camera probe failed: " + ex.GetType().Name; }
        }

        private static void TryWrite(string text)
        {
            try
            {
                var path = LogPath;
                var dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(path, text);
            }
            catch (Exception ex)
            {
                if (_warned) return;
                _warned = true;
                HrLog.WarnOnce("play.nowrite", "could not write " + LogPath + " (" + ex.GetType().Name +
                                               "). The game is unaffected; the log is only for reporting.");
            }
        }
    }
}
