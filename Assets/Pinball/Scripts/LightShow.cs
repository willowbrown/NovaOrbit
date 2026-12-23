using System.Collections.Generic;
using UnityEngine;

namespace Pinball
{
    /// <summary>
    /// The lamps of a modern machine: a dot-matrix backbox, chasing bulbs, light towers,
    /// playfield inserts and coloured flood lights. Purely decorative: nothing here has a collider.
    /// </summary>
    public class LightShow : MonoBehaviour
    {
        const string CalmKey = "NovaOrbit.CalmLights";
        const string Title = "NOVA ORBIT";
        const int Columns = 61, Rows = 7;

        enum Group { Rail, Frame, Tower, Ring, Arrow, Star }

        class Lamp
        {
            public Renderer bulb, halo;
            public Group group;
            public int index;       // position along its chase
            public float side;      // -1 left, +1 right
            public float seed;
        }

        readonly List<Lamp> lamps = new List<Lamp>();
        readonly Lamp[,] matrix = new Lamp[Columns, Rows];
        readonly bool[,] dots = new bool[Columns, Rows];
        readonly Light[] floods = new Light[4];

        Material bulbMaterial, haloMaterial;
        MaterialPropertyBlock block;
        Mesh quad;
        Quaternion facing;

        float clock, pulse, showTime;
        Color pulseColor = Color.white, showColor;

        public bool Calm { get; private set; }
        public int LampCount => lamps.Count;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            bulbMaterial = Art.Glow(new Color(0.12f, 0.12f, 0.14f), 0f);
            haloMaterial = new Material(Resources.Load<Shader>("PB_Glow")) { mainTexture = Falloff() };
            quad = Quad();
            facing = Camera.main.transform.rotation;
            Calm = PlayerPrefs.GetInt(CalmKey, 0) == 1;

            BuildBackbox();
            BuildRails();
            BuildTowers();
            BuildInserts();
            BuildStars();
            BuildFloods();
            Write(Title);
        }

        public void ToggleCalm()
        {
            Calm = !Calm;
            PlayerPrefs.SetInt(CalmKey, Calm ? 1 : 0);
        }

        /// <summary>A quick burst of colour for an ordinary hit.</summary>
        public void Pulse(Color color, float strength = 0.6f)
        {
            pulseColor = color;
            pulse = Mathf.Max(pulse, strength);
        }

        /// <summary>A celebration: the word goes up on the backbox and every lamp joins in.</summary>
        public void Show(string word, Color color, float seconds = 2.5f)
        {
            Write(word);
            showColor = color;
            showTime = seconds;
        }

        // ---- construction ----------------------------------------------------------------

        Lamp Add(Group group, Vector3 position, float size, int index, float side, float haloSize)
        {
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = group + " lamp";
            bulb.transform.SetParent(transform, false);
            bulb.transform.position = position;
            bool flat = group == Group.Ring || group == Group.Arrow;
            bulb.transform.localScale = flat ? new Vector3(size, 0.03f, size) : Vector3.one * size;

            var lamp = new Lamp { group = group, index = index, side = side, seed = Random.value };
            lamp.bulb = bulb.GetComponent<Renderer>();
            lamp.bulb.sharedMaterial = bulbMaterial;
            lamp.bulb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            if (haloSize > 0f)
            {
                var halo = new GameObject("Halo");
                halo.transform.SetParent(transform, false);
                halo.transform.position = flat ? position + Vector3.up * 0.04f : position - facing * Vector3.forward * size * 0.6f;
                halo.transform.rotation = flat ? Quaternion.Euler(90f, 0f, 0f) : facing;
                halo.transform.localScale = Vector3.one * haloSize;
                halo.AddComponent<MeshFilter>().sharedMesh = quad;
                lamp.halo = halo.AddComponent<MeshRenderer>();
                lamp.halo.sharedMaterial = haloMaterial;
                lamp.halo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            lamps.Add(lamp);
            return lamp;
        }

        void Box(string name, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Art.Solid(color, 0.3f, 0.6f);
        }

        void BuildBackbox()
        {
            const float z = 11.7f, spacing = 0.19f, bottom = 1.6f;
            float width = Columns * spacing, height = Rows * spacing;
            var centre = new Vector3(0.3f, bottom + height / 2f, z);
            Box("Backbox", centre + Vector3.forward * 0.25f, new Vector3(width + 1.1f, height + 0.9f, 0.3f), new Color(0.03f, 0.02f, 0.06f));
            Box("Neck", new Vector3(0.3f, 0.7f, z + 0.25f), new Vector3(5f, 1.2f, 0.3f), new Color(0.12f, 0.08f, 0.16f));

            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                var at = new Vector3(0.3f - width / 2f + (x + 0.5f) * spacing, bottom + (y + 0.5f) * spacing, z);
                matrix[x, y] = new Lamp { bulb = Dot(at, spacing * 1.15f), index = x };
            }

            // marquee bulbs round the display, numbered clockwise
            float left = 0.3f - width / 2f - 0.36f, right = 0.3f + width / 2f + 0.36f;
            float low = bottom - 0.27f, high = bottom + height + 0.27f;
            int across = 34, up = 5, n = 0;
            for (int i = 0; i < across; i++) Add(Group.Frame, new Vector3(Mathf.Lerp(left, right, (float)i / across), high, z), 0.24f, n++, 0f, 0.85f);
            for (int i = 0; i < up; i++) Add(Group.Frame, new Vector3(right, Mathf.Lerp(high, low, (float)i / up), z), 0.24f, n++, 1f, 0.85f);
            for (int i = 0; i < across; i++) Add(Group.Frame, new Vector3(Mathf.Lerp(right, left, (float)i / across), low, z), 0.24f, n++, 0f, 0.85f);
            for (int i = 0; i < up; i++) Add(Group.Frame, new Vector3(left, Mathf.Lerp(low, high, (float)i / up), z), 0.24f, n++, -1f, 0.85f);
        }

        Renderer Dot(Vector3 at, float size)
        {
            var go = new GameObject("Pixel");
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = haloMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.rotation = facing;
            return r;
        }

        void BuildRails()
        {
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 34; i++)
                    Add(Group.Rail, new Vector3(0.3f + side * 5.75f, 0.9f, -9.9f + i * 0.62f), 0.26f, i, side, 0.95f);
        }

        void BuildTowers()
        {
            foreach (float side in new[] { -1f, 1f })
            for (int column = 0; column < 2; column++)
            {
                float x = 0.3f + side * (7.2f + column * 1.3f);
                Box("Tower", new Vector3(x, -0.9f, 0.6f), new Vector3(0.25f, 0.25f, 19f), new Color(0.08f, 0.07f, 0.14f));
                for (int i = 0; i < 22; i++)
                    Add(Group.Tower, new Vector3(x, -0.6f, -8.4f + i * 0.86f), column == 0 ? 0.42f : 0.34f, i + column * 3, side, 1.5f);
            }
        }

        void BuildInserts()
        {
            // a ring of lamps round the planet
            for (int i = 0; i < 18; i++)
            {
                float a = Mathf.PI * 2f * i / 18f;
                Add(Group.Ring, new Vector3(Table.CentreX + Mathf.Cos(a) * 1.9f, 0.01f, -1.9f + Mathf.Sin(a) * 1.9f), 0.27f, i, 0f, 0.7f);
            }

            // chevrons into the ramp
            for (int row = 0; row < 3; row++)
            for (int i = -1; i <= 1; i++)
                Add(Group.Arrow, new Vector3(Ramp.Mouth.x + i * 0.22f, 0.01f, -1.5f + row * 0.55f - Mathf.Abs(i) * 0.16f), 0.19f, row, 0f, 0.45f);

            // chevrons pointing up from the flippers
            for (int row = 0; row < 4; row++)
            for (int i = -2; i <= 2; i++)
                Add(Group.Arrow, new Vector3(Table.CentreX + i * 0.24f, 0.01f, -6.6f + row * 0.62f - Mathf.Abs(i) * 0.16f), 0.19f, row, 0f, 0.45f);
        }

        void BuildStars()
        {
            var rng = new System.Random(21);
            for (int i = 0; i < 220; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = 0.3f + side * (9.6f + (float)rng.NextDouble() * 13f);
                float z = -14f + (float)rng.NextDouble() * 36f;
                Add(Group.Star, new Vector3(x, -3f, z), 0.09f + (float)rng.NextDouble() * 0.1f, i, side, i % 3 == 0 ? 0.8f : 0f);
            }
        }

        void BuildFloods()
        {
            for (int i = 0; i < floods.Length; i++)
            {
                var l = new GameObject("Flood").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.position = new Vector3(i % 2 == 0 ? -5f : 5.6f, 2.6f, i < 2 ? 7.5f : -4f);
                l.type = LightType.Point;
                l.range = 9f;
                l.intensity = 0f;
                floods[i] = l;
            }
        }

        // ---- animation -------------------------------------------------------------------

        static Color Rainbow(float hue) { return Color.HSVToRGB(Mathf.Repeat(hue, 1f), 0.85f, 1f); }

        void Update()
        {
            var game = GameManager.Instance;
            if (game.Paused) return;

            float dt = Time.deltaTime;
            bool attract = game.State == GameState.Over;
            clock += dt * (Calm ? 0.25f : 1f + pulse * 1.5f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 2.2f);
            if (showTime > 0f && (showTime -= dt) <= 0f) Write(attract ? "GAME OVER" : Title);
            else if (showTime <= 0f && attract) Write(Mathf.Repeat(clock, 4f) < 2f ? "GAME OVER" : Title);

            bool show = showTime > 0f;
            // kept under three flashes a second, and off altogether in calm mode
            float blink = Calm || !show ? 1f : (Mathf.Repeat(showTime * 2.5f, 1f) < 0.55f ? 1f : 0.15f);

            foreach (var lamp in lamps)
            {
                Color c;
                float k = Level(lamp, out c, attract);
                if (show && lamp.group != Group.Star)
                {
                    c = (lamp.index / 2) % 2 == 0 ? showColor : Color.white;
                    k = Mathf.Max(0.25f, blink);
                }
                else if (pulse > 0f && lamp.group != Group.Star)
                {
                    c = Color.Lerp(c, pulseColor, pulse);
                    k = Mathf.Max(k, pulse * 0.8f);
                }
                if (Calm) k = 0.25f + k * 0.35f;
                Paint(lamp, c, k);
            }

            PaintMatrix(show ? showColor : Rainbow(clock * 0.07f + 0.05f), blink);

            for (int i = 0; i < floods.Length; i++)
            {
                floods[i].color = show ? showColor : Color.Lerp(Rainbow(clock * 0.08f + i * 0.25f), pulseColor, pulse);
                float wave = Calm ? 0.5f : 0.5f + 0.5f * Mathf.Sin(clock * 2.5f + i * 1.7f);
                floods[i].intensity = 0.35f + wave * 0.45f + pulse * 0.6f;
            }
        }

        /// <summary>Brightness (0 to 1) and colour of a lamp in the everyday chase patterns.</summary>
        float Level(Lamp lamp, out Color color, bool attract)
        {
            int i = lamp.index;
            float speed = attract ? 1.8f : 1f;
            switch (lamp.group)
            {
                case Group.Rail:
                    color = Rainbow(i * 0.035f - clock * 0.25f * speed);
                    return Mathf.Repeat(i - clock * 12f * speed, 4f) < 2f ? 1f : 0.2f;

                case Group.Frame:
                    color = i % 2 == 0 ? new Color(1f, 0.75f, 0.2f) : new Color(1f, 0.25f, 0.55f);
                    return Mathf.Repeat(i - clock * 9f * speed, 3f) < 1f ? 1f : 0.18f;

                case Group.Tower:
                    // alternates between a rising bar and a travelling rainbow
                    if (Mathf.Repeat(clock, 12f) < 6f)
                    {
                        float top = Mathf.PingPong(clock * 20f * speed + (lamp.side > 0f ? 6f : 0f), 24f);
                        color = Rainbow(lamp.side > 0f ? 0.55f + i * 0.012f : 0.85f + i * 0.012f);
                        return i < top ? 0.9f : 0.08f;
                    }
                    color = Rainbow(i * 0.06f - clock * 0.5f * speed + lamp.side * 0.2f);
                    return Mathf.Repeat(i * lamp.side - clock * 10f * speed, 6f) < 3f ? 1f : 0.15f;

                case Group.Ring:
                    color = Rainbow(i / 18f + clock * 0.2f);
                    return Mathf.Clamp01(1f - Mathf.Repeat(clock * 14f * speed - i, 18f) / 8f);

                case Group.Arrow:
                    color = new Color(0.2f, 0.9f, 1f);
                    return Mathf.Repeat(clock * 5f * speed - i, 4f) < 1f ? 0.9f : 0.08f;

                default:
                    color = Color.Lerp(new Color(0.5f, 0.7f, 1f), Rainbow(lamp.seed), 0.5f);
                    float twinkle = Mathf.Max(0f, Mathf.Sin(clock * (0.8f + lamp.seed * 2f) + lamp.seed * 40f));
                    return 0.08f + twinkle * twinkle * twinkle * 0.8f;
            }
        }

        void Paint(Lamp lamp, Color color, float level)
        {
            block.Clear();
            block.SetColor("_Color", Color.Lerp(new Color(0.08f, 0.08f, 0.1f), color, level));
            block.SetColor("_EmissionColor", color * (level * 2.2f));
            lamp.bulb.SetPropertyBlock(block);
            if (lamp.halo == null) return;
            block.Clear();
            block.SetColor("_Tint", color * (level * level * 0.55f));
            lamp.halo.SetPropertyBlock(block);
        }

        void PaintMatrix(Color color, float blink)
        {
            for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                Color c = dots[x, y]
                    ? Color.Lerp(color, Color.white, 0.55f) * blink * 2.6f
                    : Rainbow(x * 0.02f - clock * 0.3f) * 0.035f;
                block.Clear();
                block.SetColor("_Tint", c);
                matrix[x, y].bulb.SetPropertyBlock(block);
            }
        }

        // ---- dot matrix lettering --------------------------------------------------------

        // five columns per letter; bit 0 is the top row
        static readonly Dictionary<char, byte[]> Font = new Dictionary<char, byte[]>
        {
            { 'A', new byte[] { 0x7E, 0x11, 0x11, 0x11, 0x7E } }, { 'B', new byte[] { 0x7F, 0x49, 0x49, 0x49, 0x36 } },
            { 'C', new byte[] { 0x3E, 0x41, 0x41, 0x41, 0x22 } }, { 'D', new byte[] { 0x7F, 0x41, 0x41, 0x22, 0x1C } },
            { 'E', new byte[] { 0x7F, 0x49, 0x49, 0x49, 0x41 } }, { 'G', new byte[] { 0x3E, 0x41, 0x49, 0x49, 0x7A } },
            { 'H', new byte[] { 0x7F, 0x08, 0x08, 0x08, 0x7F } },
            { 'I', new byte[] { 0x00, 0x41, 0x7F, 0x41, 0x00 } }, { 'J', new byte[] { 0x20, 0x40, 0x41, 0x3F, 0x01 } },
            { 'K', new byte[] { 0x7F, 0x08, 0x14, 0x22, 0x41 } }, { 'L', new byte[] { 0x7F, 0x40, 0x40, 0x40, 0x40 } },
            { 'M', new byte[] { 0x7F, 0x02, 0x0C, 0x02, 0x7F } }, { 'N', new byte[] { 0x7F, 0x04, 0x08, 0x10, 0x7F } },
            { 'O', new byte[] { 0x3E, 0x41, 0x41, 0x41, 0x3E } }, { 'P', new byte[] { 0x7F, 0x09, 0x09, 0x09, 0x06 } },
            { 'R', new byte[] { 0x7F, 0x09, 0x19, 0x29, 0x46 } }, { 'S', new byte[] { 0x46, 0x49, 0x49, 0x49, 0x31 } },
            { 'T', new byte[] { 0x01, 0x01, 0x7F, 0x01, 0x01 } }, { 'U', new byte[] { 0x3F, 0x40, 0x40, 0x40, 0x3F } },
            { 'V', new byte[] { 0x1F, 0x20, 0x40, 0x20, 0x1F } }, { '2', new byte[] { 0x42, 0x61, 0x51, 0x49, 0x46 } }, { '3', new byte[] { 0x21, 0x41, 0x45, 0x4B, 0x31 } },
            { '4', new byte[] { 0x18, 0x14, 0x12, 0x7F, 0x10 } }, { '5', new byte[] { 0x27, 0x45, 0x45, 0x45, 0x39 } },
            { 'X', new byte[] { 0x63, 0x14, 0x08, 0x14, 0x63 } },
        };

        void Write(string text)
        {
            System.Array.Clear(dots, 0, dots.Length);
            int at = Mathf.Max(0, (Columns - (text.Length * 6 - 1)) / 2);
            foreach (char ch in text)
            {
                if (Font.TryGetValue(ch, out byte[] glyph))
                    for (int x = 0; x < 5 && at + x < Columns; x++)
                    for (int y = 0; y < Rows; y++)
                        dots[at + x, Rows - 1 - y] = (glyph[x] & (1 << y)) != 0;
                at += 6;
            }
        }

        // ---- helpers ---------------------------------------------------------------------

        static Texture2D Falloff()
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                float v = Mathf.Clamp01(1f - d);
                v = v * v * 0.7f + Mathf.Clamp01((0.45f - d) * 4f) * 0.3f;
                tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
            tex.Apply();
            return tex;
        }

        static Mesh Quad()
        {
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
