using System;
using UnityEngine;

namespace Pinball
{
    /// <summary>
    /// Touch controls for phones and tablets: hold either half of the screen for that side's flippers,
    /// plus a few buttons. Start the desktop game with -touch to try the layout with a mouse.
    /// All rectangles are on the Hud's canvas.
    /// </summary>
    public static class TouchInput
    {
        public static readonly bool Active =
            Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-touch") >= 0;

        public static float Scale => Mathf.Min(Screen.height / 1080f, Screen.width / 1600f);
        public static float Width => Screen.width / Scale;
        public static float Height => Screen.height / Scale;
        static float Mid => Width / 2f;

        public static Rect Launch => new Rect(Width - 340, Height - 290, 290, 230);
        public static Rect Pause => new Rect(Width - 260, 40, 210, 120);

        // pause menu
        public static Rect Resume => new Rect(Mid - 250, 300, 500, 100);
        public static Rect Music => new Rect(Mid - 250, 420, 500, 100);
        public static Rect Sound => new Rect(Mid - 250, 540, 500, 100);
        public static Rect Lights => new Rect(Mid - 250, 660, 500, 100);
        public static Rect Quit => new Rect(Mid - 250, 780, 500, 100);

        // game over
        public static Rect LetterDown => new Rect(Mid - 300, 690, 140, 120);
        public static Rect LetterUp => new Rect(Mid - 145, 690, 140, 120);
        public static Rect Back => new Rect(Mid + 10, 690, 140, 120);
        public static Rect Next => new Rect(Mid + 165, 690, 140, 120);
        public static Rect PlayAgain => new Rect(Mid - 220, 875, 440, 90);

        public static bool LeftHeld => AnyFinger(p => p.x < Mid && !Pause.Contains(p));
        public static bool RightHeld => AnyFinger(p => p.x >= Mid && !Pause.Contains(p) && !Launch.Contains(p));
        public static bool LaunchHeld => AnyFinger(p => Launch.Contains(p));

        /// <summary>Whether the button was touched this frame.</summary>
        public static bool Tapped(Rect button)
        {
            if (!Active) return false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began && button.Contains(ToCanvas(touch.position))) return true;
            }
            return !Application.isMobilePlatform && Input.GetMouseButtonDown(0) && button.Contains(ToCanvas(Input.mousePosition));
        }

        static bool AnyFinger(Func<Vector2, bool> test)
        {
            if (!Active) return false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled && test(ToCanvas(touch.position)))
                    return true;
            }
            return !Application.isMobilePlatform && Input.GetMouseButton(0) && test(ToCanvas(Input.mousePosition));
        }

        static Vector2 ToCanvas(Vector2 screen) { return new Vector2(screen.x, Screen.height - screen.y) / Scale; }
    }
}
