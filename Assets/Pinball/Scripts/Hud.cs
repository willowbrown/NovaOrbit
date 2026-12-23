using UnityEngine;

namespace Pinball
{
    /// <summary>Score panel on the left, controls on the right, messages over the table.</summary>
    public class Hud : MonoBehaviour
    {
        GUIStyle title, label, value, centre, small, row, rowRight;

        void BuildStyles()
        {
            title = Style(46, new Color(1f, 0.75f, 0.2f), TextAnchor.UpperLeft);
            label = Style(24, new Color(0.55f, 0.8f, 1f), TextAnchor.UpperLeft);
            value = Style(52, Color.white, TextAnchor.UpperLeft);
            centre = Style(40, Color.white, TextAnchor.MiddleCenter);
            small = Style(24, new Color(0.75f, 0.75f, 0.85f), TextAnchor.UpperRight);
            row = Style(36, Color.white, TextAnchor.MiddleLeft);
            rowRight = Style(36, Color.white, TextAnchor.MiddleRight);
        }

        static GUIStyle Style(int size, Color color, TextAnchor anchor)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = FontStyle.Bold, alignment = anchor, wordWrap = false };
            s.normal.textColor = color;
            return s;
        }

        void OnGUI()
        {
            if (title == null) BuildStyles();
            var game = GameManager.Instance;

            float scale = Mathf.Min(Screen.height / 1080f, Screen.width / 1600f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale, h = Screen.height / scale;

            GUI.Label(new Rect(40, 30, 500, 60), "NOVA ORBIT", title);
            Stat(130, "SCORE", game.Score.ToString("N0"));
            Stat(240, "BALLS", game.BallsLeft.ToString());
            Stat(350, "MULTIPLIER", "x" + game.Multiplier);
            Stat(460, "HIGH SCORE", Mathf.Max(game.HighScore, game.Score).ToString("N0"));
            if (game.BallSave > 0f) GUI.Label(new Rect(40, 580, 400, 40), "BALL SAVE " + Mathf.CeilToInt(game.BallSave), label);
            if (game.Multiball) GUI.Label(new Rect(40, 620, 400, 40), "MULTIBALL  2x POINTS", label);

            var mission = game.Missions.Current;
            GUI.Label(new Rect(40, 690, 420, 40), "MISSION " + game.Missions.Number, label);
            GUI.Label(new Rect(40, 724, 420, 40), mission.name, label);
            GUI.Label(new Rect(40, 758, 420, 40), mission.task + "  " + game.Missions.Progress + "/" + mission.needed, label);
            GUI.Label(new Rect(40, 792, 420, 40), "Award " + game.Missions.Award.ToString("N0"), label);

            if (TouchInput.Active) TouchButtons(game);
            else GUI.Label(new Rect(w - 440, 40, 400, 420),
                "LEFT FLIPPER   Z / \u2190\nRIGHT FLIPPER   / / \u2192\nLAUNCH   hold SPACE\nMUSIC   M\nSOUND EFFECTS   N\nCALM LIGHTS   L\nPAUSE   P\nQUIT   Esc", small);

            if (game.Charge > 0f)
            {
                GUI.Label(new Rect(w - 340, h - 110, 300, 30), "PLUNGER", small);
                GUI.color = new Color(0.2f, 0.2f, 0.25f);
                GUI.DrawTexture(new Rect(w - 340, h - 70, 300, 24), Texture2D.whiteTexture);
                GUI.color = Color.Lerp(Color.yellow, Color.red, game.Charge);
                GUI.DrawTexture(new Rect(w - 340, h - 70, 300 * game.Charge, 24), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (game.Paused && TouchInput.Active) PauseMenu(game);
            else if (game.Paused) Banner(w, h, "PAUSED");
            else if (game.State == GameState.Over) GameOverScreen(w, h, game);
            else if (!string.IsNullOrEmpty(game.Message)) GUI.Label(new Rect(0, h * 0.54f, w, 60), game.Message, centre);
        }

        void GameOverScreen(float w, float h, GameManager game)
        {
            float mid = w / 2f;
            var entry = game.Entry;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(mid - 330, 180, 660, 760), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (entry != null)
            {
                Line(mid, 250, "NEW HIGH SCORE!");
                Line(mid, 320, game.Score.ToString("N0"));
                Line(mid, 420, "ENTER YOUR INITIALS");
                for (int i = 0; i < entry.chars.Length; i++)
                {
                    float x = mid - 150 + i * 110;
                    bool here = i == entry.Slot;
                    GUI.color = here ? new Color(1f, 0.75f, 0.2f) : new Color(0.3f, 0.3f, 0.4f);
                    GUI.DrawTexture(new Rect(x, 580, 80, 8), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    bool hidden = here && Mathf.Repeat(Time.unscaledTime, 0.8f) > 0.6f;
                    if (!hidden) GUI.Label(new Rect(x, 500, 80, 80), entry.chars[i].ToString(), centre);
                }
                if (TouchInput.Active)
                {
                    Button(TouchInput.LetterDown, "\u25C0");
                    Button(TouchInput.LetterUp, "\u25B6");
                    Button(TouchInput.Back, "BACK");
                    Button(TouchInput.Next, "OK");
                    return;
                }
                Line(mid, 660, "Arrows or Shift: change letter");
                Line(mid, 720, "Space or Enter: next");
                Line(mid, 780, "Or just type. Backspace: back");
                return;
            }

            Line(mid, 220, "HIGH SCORES");
            var rows = game.Scores.entries;
            for (int i = 0; i < HighScores.Size; i++)
            {
                float y = 290 + i * 52;
                GUI.contentColor = i == game.NewRow ? new Color(1f, 0.75f, 0.2f) : Color.white;
                GUI.Label(new Rect(mid - 260, y, 90, 50), (i + 1) + ".", row);
                GUI.Label(new Rect(mid - 150, y, 160, 50), i < rows.Count ? rows[i].initials : "---", row);
                GUI.Label(new Rect(mid + 20, y, 240, 50), i < rows.Count ? rows[i].score.ToString("N0") : "0", rowRight);
            }
            GUI.contentColor = Color.white;
            Line(mid, 840, "Your score " + game.Score.ToString("N0"));
            if (TouchInput.Active) Button(TouchInput.PlayAgain, "PLAY AGAIN");
            else Line(mid, 890, "Press ENTER to play again");
        }

        void Line(float mid, float y, string text)
        {
            GUI.Label(new Rect(mid - 330, y, 660, 60), text, centre);
        }

        void TouchButtons(GameManager game)
        {
            GUI.Label(new Rect(TouchInput.Width - 440, TouchInput.Height - 360, 400, 40), game.State == GameState.Over ? "" : "Touch a side to flip", small);
            if (game.State == GameState.Over || game.Paused) return;
            Button(TouchInput.Pause, "PAUSE");
            Button(TouchInput.Launch, "LAUNCH");
        }

        void PauseMenu(GameManager game)
        {
            Button(TouchInput.Resume, "RESUME");
            Button(TouchInput.Music, game.Sounds.MusicOn ? "MUSIC: ON" : "MUSIC: OFF");
            Button(TouchInput.Sound, game.Sounds.SoundOn ? "SOUND: ON" : "SOUND: OFF");
            Button(TouchInput.Lights, game.Lights.Calm ? "LIGHTS: CALM" : "LIGHTS: FLASHING");
            Button(TouchInput.Quit, "QUIT");
        }

        void Button(Rect area, string text)
        {
            GUI.color = new Color(0.12f, 0.1f, 0.3f, 0.85f);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.35f, 0.65f);
            GUI.DrawTexture(new Rect(area.x, area.yMax - 6, area.width, 6), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(area, text, centre);
        }

        void Stat(float y, string name, string text)
        {
            GUI.Label(new Rect(40, y, 400, 30), name, label);
            GUI.Label(new Rect(40, y + 28, 500, 70), text, value);
        }

        void Banner(float w, float h, string text)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(w / 2 - 320, h / 2 - 130, 640, 260), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(0, h / 2 - 130, w, 260), text, centre);
        }
    }
}
