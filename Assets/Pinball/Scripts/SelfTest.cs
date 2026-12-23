using System;
using System.IO;
using UnityEngine;

namespace Pinball
{
    /// <summary>
    /// Unattended play test. Run the built game with:  Pinball3D.exe -selftest C:\some\folder
    /// It plays by itself, saves screenshots and a report there, then quits.
    /// </summary>
    public class SelfTest : MonoBehaviour
    {
        const float Duration = 90f;

        public bool Left { get; private set; }
        public bool Right { get; private set; }
        public bool Plunge { get; private set; }

        [NonSerialized] public int bumperHits, slingHits, targetHits, rolloverHits, drains, multiballs, rampHits, missions;
        float nextRamp = 5f;
        bool rampShot;
        bool forcedEnd;
        float overTime;
        int maxBalls;
        float nextMultiball = 12f;

        GameManager game;
        string folder;
        int escapes, errors, shot, launches, games = 1, flipSaves;
        float clock, readyTime, leftHold, rightHold, topSpeed, audioPeak;
        int musicFrames, frames;
        readonly float[] heard = new float[1024];
        string firstError = "";
        readonly float[] shotTimes = { 0.6f, 3.2f, 8f, 20f, 45f };

        public static void AttachIfRequested(GameManager game)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-selftest");
            if (i < 0 || i + 1 >= args.Length) return;

            var test = game.gameObject.AddComponent<SelfTest>();
            test.game = game;
            test.folder = args[i + 1];
            Directory.CreateDirectory(test.folder);
            game.auto = test;
            Application.runInBackground = true;
            Application.logMessageReceived += test.OnLog;
        }

        void OnLog(string text, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception) return;
            if (errors++ == 0) firstError = text + "\n" + stack;
        }

        public void Escaped(Vector3 at)
        {
            escapes++;
            Debug.Log("Ball left the table at " + at);
        }

        void Update()
        {
            clock += Time.deltaTime;
            Vector3 p = game.Ball.Body.position;
            Vector3 v = game.Ball.Body.linearVelocity;
            topSpeed = Mathf.Max(topSpeed, v.magnitude);

            // measure what actually reaches the speakers
            AudioListener.GetOutputData(heard, 0);
            foreach (float s in heard) audioPeak = Mathf.Max(audioPeak, Mathf.Abs(s));
            frames++;
            if (game.Sounds.MusicPlaying) musicFrames++;

            // launch with varying strength
            if (game.State == GameState.Ready && game.BallAtPlunger)
            {
                readyTime += Time.deltaTime;
                float hold = 0.35f + (launches % 4) * 0.25f;
                bool was = Plunge;
                Plunge = readyTime > 0.5f && readyTime < 0.5f + hold;
                if (was && !Plunge) launches++;
                if (readyTime > 3f) readyTime = 0f;
            }
            else
            {
                Plunge = false;
                readyTime = 0f;
            }

            // flip when the ball comes down onto a flipper
            if (clock > nextMultiball && game.State == GameState.Playing) { game.StartMultiball(); nextMultiball = clock + 30f; }
            maxBalls = Mathf.Max(maxBalls, game.ActiveBalls);
            if (clock > nextRamp && game.State == GameState.Playing && !game.Multiball && !game.Ball.Riding)
            {
                game.Ball.Place(new Vector3(Ramp.Mouth.x, Ball.Radius, Ramp.Mouth.z - 0.8f));
                game.Ball.Body.linearVelocity = new Vector3(0f, 0f, 17f);
                nextRamp = clock + 9f;
            }
            if (!rampShot && game.Ball.Riding && game.Ball.transform.position.y > 2f)
            {
                rampShot = true;
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "ramp.png"));
            }

            foreach (var ball in game.Table.balls)
            {
            if (!ball.gameObject.activeSelf || ball.Riding) continue;
            p = ball.Body.position;
            v = ball.Body.linearVelocity;
            bool low = p.z < -6.6f && p.z > -8.4f;
            bool high = p.z < -0.5f && p.z > -2.2f && Mathf.Abs(p.x - Table.CentreX) > 2.4f;
            bool near = (low || high) && v.z < 1f && p.x < Table.LaneX;
            if (near && p.x < Table.CentreX + 0.1f && leftHold < -0.25f) { leftHold = 0.18f; flipSaves++; }
            if (near && p.x >= Table.CentreX + 0.1f && rightHold < -0.25f) { rightHold = 0.18f; flipSaves++; }
            }
            leftHold -= Time.deltaTime;
            rightHold -= Time.deltaTime;
            Left = leftHold > 0f;
            Right = rightHold > 0f;

            if (clock > 80f && !forcedEnd && game.State != GameState.Over) { forcedEnd = true; game.GameOver(); }
            if (game.State != GameState.Over) overTime = 0f;
            else
            {
                float was = overTime;
                overTime += Time.deltaTime;
                if (was < 1.5f && overTime >= 1.5f && game.Entry != null)
                {
                    game.Entry.Type('b');
                    game.Entry.Cycle(1);
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder, "initials.png"));
                }
                if (was < 2.5f && overTime >= 2.5f && game.Entry != null)
                {
                    game.Entry.Next();
                    game.Entry.Type('t');
                    game.FinishEntry();
                }
                if (was < 4f && overTime >= 4f) ScreenCapture.CaptureScreenshot(Path.Combine(folder, "table.png"));
                if (overTime > 5f) { games++; game.NewGame(); }
            }

            if (shot < shotTimes.Length && clock > shotTimes[shot])
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, "shot" + shot++ + ".png"));

            if (clock > Duration)
            {
                File.WriteAllText(Path.Combine(folder, "report.txt"),
                    $"seconds={clock:F0}\ngames={games}\nlaunches={launches}\ndrains={drains}\nflips={flipSaves}\n" +
                    $"bumpers={bumperHits}\nslingshots={slingHits}\ntargets={targetHits}\nrollovers={rolloverHits}\n" +
                    $"score={game.Score}\nhighscore={game.HighScore}\ntopSpeed={topSpeed:F1}\nescapes={escapes}\nmusicPlaying={100 * musicFrames / frames}%\neffects={game.Sounds.EffectsPlayed}\nmultiballs={multiballs}\nmaxBalls={maxBalls}\nramps={rampHits}\nmissions={missions}\ntable={(game.Scores.entries.Count > 0 ? game.Scores.entries[0].initials + " " + game.Scores.entries[0].score : "empty")}\nlamps={game.Lights.LampCount}\nfps={Time.frameCount / Time.realtimeSinceStartup:F0}\naudioPeak={audioPeak:F2}\nerrors={errors}\n{firstError}");
                Application.Quit();
                enabled = false;
            }
        }
    }
}
