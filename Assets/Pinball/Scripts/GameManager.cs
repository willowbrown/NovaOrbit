using UnityEngine;

namespace Pinball
{
    public enum GameState { Ready, Playing, Over }

    /// <summary>Sets up the scene and runs the rules: input, plunger, scoring, balls.</summary>
    public class GameManager : MonoBehaviour
    {
        const int BallsPerGame = 3;
        const int ExtraBallScore = 50000;
        const float BallSaveSeconds = 10f;
        const float MultiballSaveSeconds = 12f;

        public static GameManager Instance { get; private set; }

        public GameState State { get; private set; }
        public int Score { get; private set; }
        public int HighScore => Scores.Best;
        public int BallsLeft { get; private set; }
        public int Multiplier { get; private set; }
        public float Charge { get; private set; }
        public float BallSave { get; private set; }
        public bool Paused { get; private set; }
        public string Message { get; private set; }
        /// <summary>A ball that is on the table.</summary>
        public Ball Ball
        {
            get
            {
                foreach (var b in table.balls) if (b.gameObject.activeSelf) return b;
                return table.ball;
            }
        }
        public Table Table => table;
        public PinballAudio Sounds => sounds;
        public LightShow Lights => lights;
        public bool FlipperHeld => leftWas || rightWas;

        /// <summary>Set by the self test to play without a keyboard.</summary>
        public SelfTest auto;

        Table table;
        PinballAudio sounds;
        LightShow lights;
        public Missions Missions { get; } = new Missions();
        int bonusUnits, kickerStreak, ballsToAdd;
        float nextAddTime;
        float messageTime;
        bool extraBallGiven, saveUsed, leftWas, rightWas, plungeWas;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = Application.isMobilePlatform ? 60 : 120;
            if (Application.isMobilePlatform) Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Time.fixedDeltaTime = 1f / 240f;
            Physics.gravity = new Vector3(0f, -30f, -13f);
            Physics.bounceThreshold = 0.8f;
            Physics.defaultContactOffset = 0.005f;

            SetUpView();
            table = new Table(transform);
            sounds = gameObject.AddComponent<PinballAudio>();
            gameObject.AddComponent<Hud>();
            lights = gameObject.AddComponent<LightShow>();
            NewRow = -1;
            SelfTest.AttachIfRequested(this);
            Scores = new HighScores(auto == null);
        }

        void Start() { NewGame(); }

        void SetUpView()
        {
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0.3f, 21f, -17.5f);
            cam.transform.LookAt(new Vector3(0.3f, 0f, -0.9f));
            cam.fieldOfView = 48f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.02f, 0.05f);

            var sun = new GameObject("Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
            sun.intensity = 0.85f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.65f;
            QualitySettings.shadowDistance = 60f;
            QualitySettings.antiAliasing = Application.isMobilePlatform ? 2 : 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.pixelLightCount = Application.isMobilePlatform ? 2 : 5;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.38f, 0.38f, 0.48f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = Art.Studio();
        }

        public void NewGame()
        {
            Score = 0;
            BallsLeft = BallsPerGame;
            Multiplier = 1;
            bonusUnits = 0;
            extraBallGiven = false;
            Entry = null;
            NewRow = -1;
            Missions.Reset();
            foreach (var t in table.targets) t.Raise();
            foreach (var r in table.rollovers) r.SetLit(false);
            NextBall();
            Say(TouchInput.Active ? "Hold LAUNCH, then let go" : "Hold SPACE, then release to launch", 6f);
            sounds.Play(sounds.start);
            lights.Show("NOVA ORBIT", new Color(0.3f, 0.8f, 1f), 1.5f);
        }

        void NextBall()
        {
            saveUsed = false;
            BallSave = 0f;
            Serve();
        }

        void Serve()
        {
            State = GameState.Ready;
            Charge = 0f;
            ClearBalls();
            table.ball.gameObject.SetActive(true);
            table.ball.Place(Table.LaunchSpot);
            SetGate(false);
        }

        void ClearBalls()
        {
            ballsToAdd = 0;
            foreach (var b in table.balls) b.gameObject.SetActive(false);
        }

        void SetGate(bool closed)
        {
            table.gate.enabled = closed;
            table.gateLook.enabled = closed;
        }

        // ---- multiball -------------------------------------------------------------------

        public int ActiveBalls
        {
            get
            {
                int n = 0;
                foreach (var b in table.balls) if (b.gameObject.activeSelf) n++;
                return n;
            }
        }

        public bool Multiball => ballsToAdd > 0 || ActiveBalls > 1;

        /// <summary>Two more balls join the one in play; everything scores double until one is left.</summary>
        public void StartMultiball()
        {
            if (State != GameState.Playing || Multiball) return;
            ballsToAdd = table.balls.Count - ActiveBalls;
            nextAddTime = Time.time + 0.6f;
            BallSave = MultiballSaveSeconds;
            Say("MULTIBALL - DOUBLE POINTS", 3f);
            sounds.Play(sounds.extraBall, 0.8f);
            lights.Show("MULTIBALL", new Color(1f, 0.2f, 0.8f), 3f);
            if (auto != null) auto.multiballs++;
        }

        /// <summary>Feeds waiting balls in from the top corners, one at a time.</summary>
        void AddWaitingBalls()
        {
            if (ballsToAdd == 0 || Time.time < nextAddTime) return;
            float side = ballsToAdd % 2 == 0 ? -1f : 1f;
            var spot = new Vector3(Table.CentreX + side * (side < 0f ? 3.1f : 2.7f), Ball.Radius, 7f);
            foreach (var b in table.balls)
                if (b.gameObject.activeSelf && (b.Body.position - spot).magnitude < 0.8f) return;   // wait for room

            foreach (var b in table.balls)
            {
                if (b.gameObject.activeSelf) continue;
                b.gameObject.SetActive(true);
                b.Place(spot);
                b.Body.linearVelocity = new Vector3(-side * 3f, 0f, -4f);
                sounds.Play(sounds.launch);
                break;
            }
            ballsToAdd--;
            nextAddTime = Time.time + 0.8f;
        }

        void Update()
        {
            if (auto == null && TouchInput.Active) ReadTouchButtons();
            if (auto == null && Entry != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    // on a phone the back button pauses first
                    if (Application.isMobilePlatform && !Paused && State != GameState.Over) SetPaused(true);
                    else Application.Quit();
                }
                else ReadInitials();   // letters are not hotkeys here
            }
            else if (auto == null)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    // on a phone the back button pauses first
                    if (Application.isMobilePlatform && !Paused && State != GameState.Over) SetPaused(true);
                    else Application.Quit();
                }
                if (Input.GetKeyDown(KeyCode.P) && State != GameState.Over)
                {
                    SetPaused(!Paused);
                }
                if (State == GameState.Over && Input.GetKeyDown(KeyCode.Return)) NewGame();
                if (Input.GetKeyDown(KeyCode.M)) sounds.ToggleMusic();
                if (Input.GetKeyDown(KeyCode.N)) sounds.ToggleSound();
                if (Input.GetKeyDown(KeyCode.L)) lights.ToggleCalm();
            }
            if (Paused) return;
            sounds.SetQuiet(State == GameState.Over);
            float fastest = 0f;
            foreach (var b in table.balls)
                if (b.gameObject.activeSelf && b.Body.position.y < Ball.Radius + 0.1f)
                    fastest = Mathf.Max(fastest, b.Body.linearVelocity.magnitude);
            sounds.SetRolling(State == GameState.Over ? 0f : fastest);

            messageTime -= Time.deltaTime;
            if (messageTime <= 0f) Message = "";
            if (State == GameState.Playing) BallSave = Mathf.Max(0f, BallSave - Time.deltaTime);

            ReadControls(out bool left, out bool right, out bool plunge);
            if (State == GameState.Over) left = right = plunge = false;

            if ((left && !leftWas) || (right && !rightWas)) { sounds.Play(sounds.flipper, 0.5f); kickerStreak = 0; }
            leftWas = left;
            rightWas = right;
            foreach (var f in table.leftFlippers) f.Pressed = left;
            foreach (var f in table.rightFlippers) f.Pressed = right;

            UpdatePlunger(plunge);
            AddWaitingBalls();
            WatchBalls();
        }

        void ReadControls(out bool left, out bool right, out bool plunge)
        {
            if (auto != null)
            {
                left = auto.Left;
                right = auto.Right;
                plunge = auto.Plunge;
                return;
            }
            left = Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.LeftShift);
            right = Input.GetKey(KeyCode.Slash) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.RightShift);
            plunge = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.DownArrow);
            left |= TouchInput.LeftHeld;
            right |= TouchInput.RightHeld;
            plunge |= TouchInput.LaunchHeld;
        }

        public bool BallAtPlunger
        {
            get
            {
                Vector3 p = table.ball.Body.position;
                return p.x > Table.LaneX && p.z < -8.2f;
            }
        }

        void UpdatePlunger(bool held)
        {
            if (held && State != GameState.Over) Charge = Mathf.Min(1f, Charge + Time.deltaTime / 1.1f);
            else
            {
                if (plungeWas && Charge > 0f && BallAtPlunger)
                {
                    table.ball.Body.linearVelocity = new Vector3(0f, 0f, Mathf.Lerp(20f, 32f, Charge));
                    sounds.Play(sounds.launch);
                    messageTime = 0f;
                }
                Charge = 0f;
            }
            plungeWas = held;

            // purely visual pull-back; it never travels far enough to let the ball through
            Vector3 p = table.plunger.localPosition;
            p.z = -9.25f - Charge * 0.45f;
            table.plunger.localPosition = p;
        }

        void WatchBalls()
        {
            if (State == GameState.Over) return;
            foreach (var ball in table.balls)
            {
                if (!ball.gameObject.activeSelf) continue;
                Vector3 p = ball.Body.position;

                if (p.y < -1f || p.x < Table.LeftX - 1f || p.x > Table.RightX + 1f || p.z > 12f || p.z < -11f)
                {
                    if (auto != null) auto.Escaped(p);
                    if (!Multiball) { Serve(); return; }
                    ball.gameObject.SetActive(false);
                    ballsToAdd++;
                }
                else if (State == GameState.Ready)
                {
                    if (p.x < Table.LaneX - 0.6f)
                    {
                        State = GameState.Playing;
                        SetGate(true);
                        if (!saveUsed) BallSave = BallSaveSeconds;
                    }
                }
                else if (p.z < Table.DrainZ && p.x < Table.LaneX)
                {
                    if (!Multiball) { Drain(); return; }
                    LoseExtraBall(ball);
                }
            }
        }

        /// <summary>A ball draining during multiball does not cost a turn.</summary>
        void LoseExtraBall(Ball ball)
        {
            if (auto != null) auto.drains++;
            sounds.Play(sounds.drain, 0.4f);
            lights.Pulse(Color.red, 1f);
            ball.gameObject.SetActive(false);
            if (BallSave > 0f)
            {
                ballsToAdd++;   // saved: it comes back in from the top
                nextAddTime = Mathf.Max(nextAddTime, Time.time + 0.5f);
            }
            else if (!Multiball) Say("Multiball over", 2f);
        }

        void Drain()
        {
            if (auto != null) auto.drains++;
            sounds.Play(sounds.drain);
            lights.Pulse(Color.red, 1f);
            if (BallSave > 0f && !saveUsed)
            {
                saveUsed = true;
                BallSave = 0f;
                Serve();
                Say("BALL SAVED - launch again", 3f);
                sounds.Play(sounds.saved);
                lights.Show("SAVED", new Color(0.2f, 1f, 0.4f));
                return;
            }

            int bonus = bonusUnits * 100 * Multiplier;
            AddScore(bonus);
            bonusUnits = 0;
            Multiplier = 1;
            foreach (var r in table.rollovers) r.SetLit(false);
            BallsLeft--;

            if (BallsLeft > 0)
            {
                NextBall();
                Say("End of ball bonus " + bonus.ToString("N0"), 3f);
                return;
            }

            GameOver();
        }

        // ---- touch -----------------------------------------------------------------------

        void SetPaused(bool paused)
        {
            Paused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
        }

        /// <summary>Taps on the on-screen buttons, including the Android back button.</summary>
        void ReadTouchButtons()
        {
            if (Entry != null)
            {
                if (Time.unscaledTime < entryOpensAt) return;
                if (TouchInput.Tapped(TouchInput.LetterDown)) Entry.Cycle(-1);
                else if (TouchInput.Tapped(TouchInput.LetterUp)) Entry.Cycle(1);
                else if (TouchInput.Tapped(TouchInput.Back)) Entry.Back();
                else if (TouchInput.Tapped(TouchInput.Next)) Entry.Next();
                else return;
                sounds.Play(sounds.flipper, 0.4f);
                if (Entry.Done) FinishEntry();
            }
            else if (State == GameState.Over)
            {
                if (TouchInput.Tapped(TouchInput.PlayAgain)) NewGame();
            }
            else if (!Paused)
            {
                if (TouchInput.Tapped(TouchInput.Pause)) SetPaused(true);
            }
            else if (TouchInput.Tapped(TouchInput.Resume)) SetPaused(false);
            else if (TouchInput.Tapped(TouchInput.Music)) sounds.ToggleMusic();
            else if (TouchInput.Tapped(TouchInput.Sound)) sounds.ToggleSound();
            else if (TouchInput.Tapped(TouchInput.Lights)) lights.ToggleCalm();
            else if (TouchInput.Tapped(TouchInput.Quit)) Application.Quit();
        }

        /// <summary>A phone call or a switch to another app pauses the game.</summary>
        void OnApplicationPause(bool leaving)
        {
            if (leaving && Application.isMobilePlatform && auto == null && State != GameState.Over) SetPaused(true);
        }

        // ---- high scores -----------------------------------------------------------------

        public HighScores Scores { get; private set; }
        /// <summary>Set while the player is putting in initials.</summary>
        public InitialsEntry Entry { get; private set; }
        /// <summary>The row of the table that the last game earned, or -1.</summary>
        public int NewRow { get; private set; }
        float entryOpensAt;

        public void GameOver()
        {
            State = GameState.Over;
            ClearBalls();
            NewRow = -1;
            sounds.Play(sounds.gameOver, 0.8f);
            if (Scores.Qualifies(Score))
            {
                Entry = new InitialsEntry();
                entryOpensAt = Time.unscaledTime + 1f;   // ignore keys still being hammered
                Say("", 0f);
                lights.Show("HIGH SCORE", new Color(1f, 0.8f, 0.1f), 4f);
            }
            else lights.Show("GAME OVER", new Color(1f, 0.15f, 0.2f), 3f);
        }

        /// <summary>Writes the initials into the table.</summary>
        public void FinishEntry()
        {
            if (Entry == null) return;
            NewRow = Scores.Add(Entry.Text, Score);
            Scores.Save();
            Entry = null;
            sounds.Play(sounds.saved);
        }

        /// <summary>Keys while entering initials. Flippers or arrows pick, SPACE or ENTER accept.</summary>
        void ReadInitials()
        {
            if (Time.unscaledTime < entryOpensAt) return;

            int step = 0;
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.DownArrow)) step = -1;
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.UpArrow)) step = 1;
            if (step != 0)
            {
                Entry.Cycle(step);
                sounds.Play(sounds.flipper, 0.4f);
            }

            if (Input.GetKeyDown(KeyCode.Backspace)) Entry.Back();
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                Entry.Next();
                sounds.Play(sounds.rollover, 0.5f);
            }
            else
                foreach (char c in Input.inputString)
                    if (char.IsLetterOrDigit(c)) Entry.Type(c);

            if (Entry.Done) FinishEntry();
        }

        void OnApplicationQuit()
        {
            FinishEntry();   // quitting part way through still keeps the score
        }

        void AddScore(int points)
        {
            if (Multiball) points *= 2;
            Score += points;
            if (!extraBallGiven && Score >= ExtraBallScore)
            {
                extraBallGiven = true;
                BallsLeft++;
                sounds.Play(sounds.extraBall, 0.8f);
                lights.Show("EXTRA BALL", new Color(1f, 0.8f, 0.1f), 3f);
                Say("EXTRA BALL!", 3f);
            }
        }

        public void Say(string text, float seconds)
        {
            Message = text;
            messageTime = seconds;
        }

        public void HitBumper()
        {
            bonusUnits++;
            kickerStreak = 0;
            AddScore(100 * Multiplier);
            sounds.PlayBumper();
            lights.Pulse(new Color(1f, 0.3f, 0.7f));
            if (auto != null) auto.bumperHits++;
            Progress(Goal.Bumper);
        }

        public void HitSlingshot(Ball ball)
        {
            AddScore(10 * Multiplier);
            if (++kickerStreak >= 4)
            {
                // the ball is rallying between the kickers: send it up the table instead
                kickerStreak = 0;
                ball.Body.linearVelocity = new Vector3(Random.Range(-3f, 3f), 0f, 17f);
            }
            sounds.Play(sounds.sling);
            lights.Pulse(new Color(0.6f, 0.3f, 1f));
            if (auto != null) auto.slingHits++;
        }

        public void HitRamp()
        {
            if (State != GameState.Playing) return;
            bonusUnits += 5;
            kickerStreak = 0;
            AddScore(2500 * Multiplier);
            sounds.Play(sounds.launch, 0.8f);
            lights.Pulse(new Color(0.2f, 0.8f, 1f), 1f);
            Say("RAMP!", 1.5f);
            if (auto != null) auto.rampHits++;
            Progress(Goal.Ramp);
        }

        void Progress(Goal goal)
        {
            if (State != GameState.Playing) return;
            string finished = Missions.Current.name;
            int award = Missions.Count(goal);
            if (award == 0) return;

            AddScore(award);
            Say(finished + " COMPLETE  +" + award.ToString("N0"), 3.5f);
            sounds.Play(sounds.bonus, 0.9f);
            lights.Show("COMPLETE", new Color(1f, 0.85f, 0.2f), 3f);
            if (auto != null) auto.missions++;
            if (Missions.RoundDone) StartMultiball();   // the reward for a full round
        }

        public void HitDropTarget()
        {
            bonusUnits += 2;
            AddScore(250 * Multiplier);
            sounds.Play(sounds.target);
            lights.Pulse(new Color(0.2f, 1f, 0.5f), 0.8f);
            if (auto != null) auto.targetHits++;
            Progress(Goal.Target);

            foreach (var t in table.targets)
                if (!t.Down) return;
            AddScore(5000 * Multiplier);
            sounds.Play(sounds.bonus);
            if (Multiball) lights.Show("JACKPOT", new Color(0.2f, 1f, 0.5f));
            if (Multiball) Say("JACKPOT!", 2.5f);
            else StartMultiball();
            Invoke(nameof(RaiseTargets), 1.2f);
        }

        void RaiseTargets()
        {
            foreach (var t in table.targets) t.Raise();
        }

        public void HitRollover(Rollover rollover)
        {
            if (State != GameState.Playing) return;
            bonusUnits += 3;
            AddScore(500 * Multiplier);
            rollover.SetLit(true);
            sounds.Play(sounds.rollover);
            lights.Pulse(new Color(1f, 0.8f, 0.2f), 0.8f);
            if (auto != null) auto.rolloverHits++;
            Progress(Goal.Lane);

            foreach (var r in table.rollovers)
                if (!r.Lit) return;
            Multiplier = Mathf.Min(5, Multiplier + 1);
            Say("MULTIPLIER x" + Multiplier, 2.5f);
            sounds.Play(sounds.multiplier);
            lights.Show("MULTI X" + Multiplier, new Color(1f, 0.5f, 0.1f));
            foreach (var r in table.rollovers) r.SetLit(false);
        }
    }
}
