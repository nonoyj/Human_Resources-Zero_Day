// HR//0D -- the single desktop Escape route for the live-shift pause menu.
// Assembly: HRZeroDay.Game
//
// Deliberately separate from GameInputRouter: that router's gameplay and HUD input stays touch-first,
// while this one bounded shortcut gives the requested keyboard access to pause and return from it.
using UnityEngine;
using UnityEngine.InputSystem;

namespace HRZeroDay.Game.Interaction
{
    public sealed class PauseMenuEscapeInput : MonoBehaviour
    {
        public DeskBootstrap bootstrap;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame || bootstrap == null) return;

            if (bootstrap.InterviewOpen)
            {
                bootstrap.CloseInterview();
                return;
            }

            if (bootstrap.ShowingMenu)
            {
                if (bootstrap.Menu != null && bootstrap.Menu.IsPauseMode)
                    bootstrap.MenuBack();
                return;
            }

            if (bootstrap.CanOpenPauseMenu)
                bootstrap.OpenPauseMenu();
        }
    }
}
