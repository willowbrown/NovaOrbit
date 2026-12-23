using System;
using UnityEngine;

namespace Pinball
{
    /// <summary>Sound effects and background music, all synthesised so the game ships no audio files.</summary>
    public class PinballAudio : MonoBehaviour
    {
        const int Rate = 44100;
        const string MusicKey = "NovaOrbit.Music", SoundKey = "NovaOrbit.Sound";
        const float MusicVolume = 0.32f;

        enum Wave { Sine, Triangle, Square }

        public AudioClip sling, target, rollover, flipper, launch, drain, bonus, wall,
            extraBall, saved, multiplier, gameOver, start;
        AudioClip[] bumpers;

        AudioSource effects, music, roll;
        int nextBumper;
        float wallReadyAt;

        public bool MusicOn { get; private set; }
        public bool SoundOn { get; private set; }
        public bool MusicPlaying => music.isPlaying && !music.mute;
        public int EffectsPlayed { get; private set; }

        void Awake()
        {
            effects = gameObject.AddComponent<AudioSource>();
            music = gameObject.AddComponent<AudioSource>();
            roll = gameObject.AddComponent<AudioSource>();
            MakeEffects();

            music.clip = Music();
            music.loop = true;
            music.priority = 0;
            music.volume = MusicVolume;
            roll.clip = Rolling();
            roll.loop = true;
            roll.volume = 0f;

            MusicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
            SoundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
            music.mute = !MusicOn;
            effects.mute = roll.mute = !SoundOn;
            music.Play();
            roll.Play();
        }

        public void ToggleMusic()
        {
            MusicOn = !MusicOn;
            music.mute = !MusicOn;
            PlayerPrefs.SetInt(MusicKey, MusicOn ? 1 : 0);
        }

        public void ToggleSound()
        {
            SoundOn = !SoundOn;
            effects.mute = roll.mute = !SoundOn;
            PlayerPrefs.SetInt(SoundKey, SoundOn ? 1 : 0);
        }

        public void Play(AudioClip clip, float volume = 0.6f)
        {
            effects.PlayOneShot(clip, volume);
            EffectsPlayed++;
        }

        /// <summary>Each bumper hit rings a different note.</summary>
        public void PlayBumper()
        {
            Play(bumpers[nextBumper], 0.55f);
            nextBumper = (nextBumper + 1) % bumpers.Length;
        }

        /// <summary>A knock against a rail or post, louder the harder the hit.</summary>
        public void PlayKnock(float speed)
        {
            if (speed < 3f || Time.time < wallReadyAt) return;
            wallReadyAt = Time.time + 0.05f;
            Play(wall, Mathf.Clamp01(speed / 25f) * 0.6f);
        }

        /// <summary>The rumble of the steel ball on the wood.</summary>
        public void SetRolling(float speed)
        {
            float k = Mathf.Clamp01(speed / 25f);
            roll.volume = Mathf.MoveTowards(roll.volume, k * 0.3f, Time.unscaledDeltaTime * 2f);
            roll.pitch = 0.7f + k * 0.8f;
        }

        /// <summary>The music drops back once the game is over.</summary>
        public void SetQuiet(bool quiet)
        {
            music.volume = Mathf.MoveTowards(music.volume, quiet ? MusicVolume * 0.4f : MusicVolume, Time.unscaledDeltaTime * 0.4f);
        }

        // ---- effects ---------------------------------------------------------------------

        void MakeEffects()
        {
            float[] notes = { 72, 76, 79, 81, 84 };
            bumpers = new AudioClip[notes.Length];
            for (int i = 0; i < notes.Length; i++)
            {
                var b = Buffer(0.35f);
                Add(b, 0f, 0.09f, 190f, 60f, 0.7f, Wave.Sine, 2f);                    // thump
                Add(b, 0f, 0.33f, Hz(notes[i]), Hz(notes[i]), 0.4f, Wave.Sine, 3f);  // bell
                Add(b, 0f, 0.2f, Hz(notes[i]) * 2.76f, Hz(notes[i]) * 2.76f, 0.15f, Wave.Sine, 4f);
                bumpers[i] = Clip("bumper" + i, b);
            }

            var d = Buffer(0.14f);
            Noise(d, 0f, 0.06f, 0.6f, 0.6f, 1);
            Add(d, 0f, 0.13f, 420f, 150f, 0.45f, Wave.Square, 2f);
            sling = Clip("sling", d);

            d = Buffer(0.25f);
            Noise(d, 0f, 0.03f, 0.5f, 0.3f, 2);
            Add(d, 0f, 0.2f, 240f, 90f, 0.5f, Wave.Triangle, 2f);
            Add(d, 0.01f, 0.22f, 1320f, 1320f, 0.25f, Wave.Sine, 3f);
            target = Clip("target", d);

            d = Buffer(0.3f);
            Add(d, 0f, 0.14f, Hz(84), Hz(84), 0.35f, Wave.Triangle, 2f);
            Add(d, 0.07f, 0.22f, Hz(91), Hz(91), 0.35f, Wave.Triangle, 2f);
            rollover = Clip("rollover", d);

            d = Buffer(0.09f);
            Noise(d, 0f, 0.025f, 0.55f, 0.5f, 3);
            Add(d, 0f, 0.08f, 130f, 55f, 0.7f, Wave.Sine, 2f);
            flipper = Clip("flipper", d);

            d = Buffer(0.45f);
            Noise(d, 0f, 0.05f, 0.5f, 0.4f, 4);
            Add(d, 0f, 0.4f, 90f, 520f, 0.4f, Wave.Triangle, 1f);
            Add(d, 0.02f, 0.4f, 185f, 1050f, 0.18f, Wave.Sine, 1.5f);
            launch = Clip("launch", d);

            d = Buffer(0.9f);
            Add(d, 0f, 0.85f, 330f, 55f, 0.45f, Wave.Triangle, 1f);
            Add(d, 0f, 0.85f, 247f, 41f, 0.3f, Wave.Sine, 1f);
            drain = Clip("drain", d);

            d = Buffer(0.06f);
            Noise(d, 0f, 0.015f, 0.4f, 0.7f, 5);
            Add(d, 0f, 0.05f, 950f, 700f, 0.3f, Wave.Sine, 3f);
            wall = Clip("wall", d);

            bonus = Jingle("bonus", 0.07f, 72, 76, 79, 84, 88, 91, 96);
            extraBall = Jingle("extraBall", 0.11f, 67, 72, 76, 79, 76, 79, 84);
            saved = Jingle("saved", 0.09f, 76, 72, 79, 84);
            multiplier = Jingle("multiplier", 0.08f, 72, 79, 84, 91);
            gameOver = Jingle("gameOver", 0.24f, 72, 67, 63, 60);
            start = Jingle("start", 0.09f, 60, 67, 72, 79);
        }

        static AudioClip Jingle(string name, float step, params int[] notes)
        {
            var d = Buffer(step * notes.Length + 0.35f);
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == notes.Length - 1 ? 0.33f : step * 1.6f;
                Add(d, i * step, length, Hz(notes[i]), Hz(notes[i]), 0.3f, Wave.Square, 2f);
                Add(d, i * step, length, Hz(notes[i] - 12), Hz(notes[i] - 12), 0.25f, Wave.Triangle, 2f);
            }
            return Clip(name, d);
        }

        static AudioClip Rolling()
        {
            var d = Buffer(1f);
            var rng = new System.Random(6);
            float low = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.06f;
                d[i] = low * 2.2f * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 23f * i / Rate));
            }
            for (int i = 0; i < 400; i++)   // fade the ends so the loop does not click
            {
                d[i] *= i / 400f;
                d[d.Length - 1 - i] *= i / 400f;
            }
            return Clip("rolling", d);
        }

        // ---- music -----------------------------------------------------------------------

        /// <summary>A 16 bar synth loop: drums, bass, chords and arpeggio, with a tune in the second half.</summary>
        static AudioClip Music()
        {
            const float beat = 60f / 112f, bar = beat * 4f;
            int[][] chords =
            {
                new[] { 57, 60, 64 },   // A minor
                new[] { 53, 57, 60 },   // F
                new[] { 48, 52, 55 },   // C
                new[] { 55, 59, 62 },   // G
            };
            int[][] tune =              // one note per beat, 0 is a rest
            {
                new[] { 76, 0, 81, 79 }, new[] { 77, 76, 72, 0 }, new[] { 76, 79, 84, 0 }, new[] { 83, 81, 79, 74 },
                new[] { 76, 81, 84, 83 }, new[] { 81, 0, 77, 81 }, new[] { 79, 76, 72, 76 }, new[] { 74, 0, 79, 0 },
            };
            int[] arp = { 0, 1, 2, 3, 2, 1, 2, 1 };

            var d = Buffer(bar * 16);
            for (int n = 0; n < 16; n++)
            {
                float at = n * bar;
                int[] chord = chords[n % 4];

                foreach (int note in chord)
                    Add(d, at, bar, Hz(note), Hz(note), 0.055f, Wave.Triangle, 0.3f, 0.08f);

                for (int i = 0; i < 8; i++)
                {
                    float t = at + i * beat / 2f;
                    int bass = chord[0] - (i % 2 == 0 ? 24 : 12);
                    Add(d, t, beat * 0.45f, Hz(bass), Hz(bass), 0.22f, Wave.Triangle, 1f);
                    int a = arp[i] == 3 ? chord[0] + 24 : chord[arp[i]] + 12;
                    Add(d, t, beat * 0.4f, Hz(a), Hz(a), 0.04f, Wave.Square, 2f);
                    Noise(d, t, 0.04f, i % 2 == 0 ? 0.05f : 0.09f, 0.9f, n * 8 + i);   // hi-hat
                }

                for (int i = 0; i < 4; i++)
                {
                    float t = at + i * beat;
                    if (i % 2 == 0) Add(d, t, 0.18f, 140f, 45f, 0.5f, Wave.Sine, 2f);   // kick
                    else
                    {
                        Noise(d, t, 0.14f, 0.2f, 0.45f, 500 + n * 4 + i);              // snare
                        Add(d, t, 0.1f, 200f, 150f, 0.15f, Wave.Triangle, 2f);
                    }
                    int lead = n >= 8 ? tune[n - 8][i] : 0;
                    if (lead > 0) Add(d, t, beat * 0.95f, Hz(lead), Hz(lead), 0.13f, Wave.Triangle, 1f);
                }
            }
            return Clip("music", d);
        }

        // ---- synthesiser -----------------------------------------------------------------

        static float Hz(float midi) { return 440f * Mathf.Pow(2f, (midi - 69f) / 12f); }

        static float[] Buffer(float seconds) { return new float[(int)(seconds * Rate)]; }

        /// <summary>Mixes a tone into the buffer. Tails wrap round to the start, so the music loops cleanly.</summary>
        static void Add(float[] data, float at, float seconds, float from, float to, float volume, Wave wave, float decay, float attack = 0.003f)
        {
            int first = (int)(at * Rate), n = (int)(seconds * Rate);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += Mathf.Lerp(from, to, t) / Rate;
                phase -= Mathf.Floor(phase);
                float s;
                if (wave == Wave.Sine) s = Mathf.Sin(phase * 2f * Mathf.PI);
                else if (wave == Wave.Triangle) s = 1f - 4f * Mathf.Abs(phase - 0.5f);
                else s = phase < 0.5f ? 0.6f : -0.6f;

                float envelope = Mathf.Min(1f, i / (attack * Rate)) * Mathf.Pow(1f - t, decay);
                data[(first + i) % data.Length] += s * envelope * volume;
            }
        }

        /// <summary>Mixes in a burst of noise. A higher brightness leaves more of the hiss.</summary>
        static void Noise(float[] data, float at, float seconds, float volume, float brightness, int seed)
        {
            var rng = new System.Random(seed);
            int first = (int)(at * Rate), n = (int)(seconds * Rate);
            float low = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                low += (white - low) * 0.25f;
                float t = (float)i / n;
                data[(first + i) % data.Length] += Mathf.Lerp(low, white - low, brightness) * (1f - t) * (1f - t) * volume;
            }
        }

        static AudioClip Clip(string name, float[] data)
        {
            for (int i = 0; i < data.Length; i++) data[i] = (float)Math.Tanh(data[i]);   // soft limit
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
