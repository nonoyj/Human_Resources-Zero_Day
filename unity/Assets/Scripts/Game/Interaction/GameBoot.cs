// HR//0D -- Play mode always starts a game, even from an empty scene.
// Assembly: HRZeroDay.Game
//
// A fresh clone has no .unity scene. Requiring the operator to run an editor menu before they can
// press Play is the single biggest reason "the game does not work in Unity". This hook builds the
// exact same desk the editor menu builds, but only when no DeskBootstrap is already in the loaded
// scene. Build Desk Scene still works: in that case this hook does nothing.
using System;
using UnityEngine;

namespace HRZeroDay.Game.Interaction
{
    public static class GameBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartGame()
        {
            // v130.41: every Play writes its own facts to Library/HRZeroDay-runtime.txt. The player reports with
            // a screenshot of three console lines; this file is what turns that into a diagnosis. It is a read
            // of state the game already has, wrapped so that it can never be the reason Play fails.
            var existing = UnityEngine.Object.FindFirstObjectByType<DeskBootstrap>();
            EnterPlayMode.Record(existing != null ? "play.from-saved-scene" : "play.from-empty-scene",
                EnterPlayMode.DescribeInput());
            if (existing != null) return;
#if !UNITY_EDITOR
            // A phone has no Editor console, so a message there is a message to nobody. The desk itself
            // already says what to do (HUD line 3), which is where the player will look.
#else

            try
            {
                var layout = DeskLayout.Load();
                var cam = EnsureCamera();
                // ONE DESK, ALWAYS. The player's v130 screenshot showed THREE applicants side by side: a
                // stale DeskRoot (a saved scene, or a Play session that did not reload the domain) was still
                // standing next to the new one. The cleanup lives in DeskSceneBuilder.Build, so the editor
                // menu and Play mode cannot disagree about it -- see the note there.
                DeskRuntimeScene.ConfigureCamera(cam, layout.canvas);
                DeskRuntimeScene.BuildGameplay(layout, null);
                Debug.Log("[HR//0D] desk built: " +
                          "click the applicant to inspect, L letter, A approve, S reject, SPACE next.");
            }
            catch (Exception ex)
            {
                // An actionable error beats a black Game view. The art pipeline is the usual cause.
                // v130.1: the old text here said "Run HR//0D > Setup Project" -- which has never once been
                // the fix, and cost the player 40 minutes at a time (orders/09 G3). What an actionable error
                // actually needs is: what failed, where, and what to send me.
                EnterPlayMode.Record("play.boot-failed", "exception    " + ex.GetType().Name + ": " + ex.Message +
                    "\n" + (ex.StackTrace ?? string.Empty).Split('\n')[0]);
                Debug.LogError("[HR//0D] could not start the game: " + ex.Message +
                               "\n  at " + (ex.StackTrace ?? string.Empty).Split('\n')[0] +
                               "\n\nSend me gate-v130.log. If this says a sprite or a frame is missing, run " +
                               "HR//0D > Fix Applicant Frames, then HR//0D > Open Game (play).");
            }
#endif
        }

        /// <summary>
        /// THE CAMERA THE INPUT READS, AND THE ONE THE PICTURE IS DRAWN WITH (v130.40, BUG-152).
        ///
        /// Every pointer path in the game asks `Camera.main`. `Camera.main` is defined as "the enabled camera
        /// TAGGED MainCamera", and v130.39 (and every version before it) created its camera with
        /// `new GameObject("Main Camera"); AddComponent<Camera>()` and LEFT THE TAG AT `Untagged`, with a
        /// comment claiming input "looks for Camera.main by component". It does not: it looks for the TAG.
        /// So `Camera.main` was null, the screen-to-canvas conversion returned -1, and nothing on the screen
        /// could be hovered or pressed. The desk still DREW, because the camera itself was real.
        ///
        /// The tag is set here and in the editor menu's scene builder. The fallback lookup stays, because a
        /// project whose Tag Manager is unavailable must still play -- and a camera found by component is
        /// still better than a black screen nobody can click.
        /// </summary>
        private static Camera EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null) cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
            }
            // A CAMERA IS NOT A LISTENER. Without one Unity spams "There are no audio listeners in the
            // scene" every frame and the whole audio rig is inaudible -- and the listener is a camera
            // child by convention, so it belongs here, not in GameAudio.
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            WarnOnceAboutInputApi();
            return cam;
        }

        private static bool _inputApiWarned;

        /// <summary>
        /// ONE LINE, ONCE, ABOUT THE INPUT BACKEND.
        ///
        /// The game reads the NEW Input System only (`Mouse.current`, `Keyboard.current`). If the project is
        /// set to the old Input Manager, every one of those is null and the game is unclickable while the
        /// Console says nothing at all -- which is a worse version of BUG-152. This does not change the
        /// setting (a game may not silently rewrite a project); it says which backend is live so the next
        /// report can be read in one glance.
        /// </summary>
        private static void WarnOnceAboutInputApi()
        {
            try
            {
                if (UnityEngine.InputSystem.Mouse.current != null) return;
                if (_inputApiWarned) return;
                _inputApiWarned = true;
                Debug.LogWarning("[HR//0D] the Input System reports no mouse. The game only reads the NEW " +
                                 "Input System, so nothing can be clicked until Project Settings > Player > " +
                                 "Active Input Handling is 'Input System Package (New)' or 'Both'. It is " +
                                 "currently: " + InputApiSummary());
            }
            catch (Exception) { /* a diagnostic may never stop the game booting */ }
        }

        private static string InputApiSummary()
        {
            try
            {
                if (UnityEngine.InputSystem.Keyboard.current != null) return "new Input System (keyboard seen)";
                return "unknown / not the new Input System";
            }
            catch (Exception) { return "unknown"; }
        }
    }
}
