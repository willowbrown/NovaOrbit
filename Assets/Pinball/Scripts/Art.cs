using System.Collections.Generic;
using UnityEngine;

namespace Pinball
{
    /// <summary>Procedural materials, meshes and textures. The game ships no art files.</summary>
    public static class Art
    {
        public static Material Solid(Color color, float metallic = 0f, float smoothness = 0.5f)
        {
            var m = new Material(Resources.Load<Material>("PB_Base"));
            m.color = color;
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Glossiness", smoothness);
            return m;
        }

        public static Material Glow(Color color, float strength)
        {
            var m = new Material(Resources.Load<Material>("PB_Emissive"));
            m.color = color;
            m.SetColor("_EmissionColor", color * strength);
            return m;
        }

        public static void SetGlow(Material m, Color color, float strength)
        {
            m.SetColor("_EmissionColor", color * strength);
        }

        /// <summary>Extrudes a convex outline (in the XZ plane, counter-clockwise or clockwise) upwards.</summary>
        public static Mesh Prism(IList<Vector2> outline, float bottom, float top)
        {
            var pts = new List<Vector2>(outline);
            float area = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                area += a.x * b.y - b.x * a.y;
            }
            if (area < 0f) pts.Reverse();

            var v = new List<Vector3>();
            var t = new List<int>();
            int n = pts.Count;

            // top and bottom caps
            for (int i = 0; i < n; i++) v.Add(new Vector3(pts[i].x, top, pts[i].y));
            for (int i = 1; i < n - 1; i++) { t.Add(0); t.Add(i + 1); t.Add(i); }
            for (int i = 0; i < n; i++) v.Add(new Vector3(pts[i].x, bottom, pts[i].y));
            for (int i = 1; i < n - 1; i++) { t.Add(n); t.Add(n + i); t.Add(n + i + 1); }

            // sides, with their own vertices so the edges stay sharp
            for (int i = 0; i < n; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % n];
                int s = v.Count;
                v.Add(new Vector3(a.x, bottom, a.y));
                v.Add(new Vector3(b.x, bottom, b.y));
                v.Add(new Vector3(b.x, top, b.y));
                v.Add(new Vector3(a.x, top, a.y));
                t.Add(s); t.Add(s + 2); t.Add(s + 1);
                t.Add(s); t.Add(s + 3); t.Add(s + 2);
            }

            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A painted space-themed playfield.</summary>
        public static Texture2D Playfield(float minX, float maxX, float minZ, float maxZ)
        {
            const int ppu = 48;
            int w = Mathf.RoundToInt((maxX - minX) * ppu);
            int h = Mathf.RoundToInt((maxZ - minZ) * ppu);
            var px = new Color[w * h];
            var rng = new System.Random(7);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float wx = minX + (float)x / ppu;
                float wz = minZ + (float)y / ppu;
                float t = (float)y / h;
                Color c = Color.Lerp(new Color(0.04f, 0.05f, 0.14f), new Color(0.16f, 0.05f, 0.24f), t);
                float neb = Mathf.PerlinNoise(wx * 0.35f + 11f, wz * 0.35f + 3f);
                c += new Color(0.02f, 0.10f, 0.16f) * Mathf.Clamp01((neb - 0.45f) * 2.5f);

                // orbit rings around the bumper cluster
                float d = Vector2.Distance(new Vector2(wx, wz), new Vector2(-0.2f, 3.9f));
                c = Ring(c, d, 2.9f, 0.05f, new Color(0.2f, 0.8f, 0.9f));
                c = Ring(c, d, 3.4f, 0.025f, new Color(0.9f, 0.4f, 0.8f));

                // a planet in the middle of the table
                float p = Vector2.Distance(new Vector2(wx, wz), new Vector2(-0.2f, -1.9f));
                if (p < 1.5f)
                {
                    float band = Mathf.Sin((wz + wx * 0.3f) * 7f) * 0.5f + 0.5f;
                    float shade = Mathf.Clamp01(1.1f - Vector2.Distance(new Vector2(wx, wz), new Vector2(-0.7f, -1.4f)) / 2f);
                    c = Color.Lerp(new Color(0.55f, 0.2f, 0.12f), new Color(0.95f, 0.6f, 0.2f), band) * (0.25f + shade * 0.6f);
                }
                c = Ring(c, p, 1.9f, 0.04f, new Color(1f, 0.8f, 0.3f));
                c.a = 1f;
                px[y * w + x] = c;
            }

            for (int i = 0; i < 700; i++)
            {
                int x = rng.Next(1, w - 1), y = rng.Next(1, h - 1);
                float b = 0.25f + (float)rng.NextDouble() * 0.6f;
                px[y * w + x] = new Color(b, b, b, 1f);
                if (i % 12 == 0)
                {
                    px[y * w + x + 1] = px[y * w + x - 1] = px[(y + 1) * w + x] = px[(y - 1) * w + x] = new Color(b * 0.6f, b * 0.6f, b * 0.7f, 1f);
                }
            }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Color Ring(Color under, float d, float radius, float width, Color ring)
        {
            float k = Mathf.Clamp01(1f - (Mathf.Abs(d - radius) - width) * 30f);
            return Color.Lerp(under, ring * 0.7f, k);
        }

        /// <summary>A small studio-like cubemap so that polished steel has something to reflect.</summary>
        public static Cubemap Studio()
        {
            const int n = 64;
            var cube = new Cubemap(n, TextureFormat.RGBA32, true);
            for (int f = 0; f < 6; f++)
            {
                var face = (CubemapFace)f;
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    Vector3 d;
                    switch (face)
                    {
                        case CubemapFace.PositiveX: d = new Vector3(1, -v, -u); break;
                        case CubemapFace.NegativeX: d = new Vector3(-1, -v, u); break;
                        case CubemapFace.PositiveY: d = new Vector3(u, 1, v); break;
                        case CubemapFace.NegativeY: d = new Vector3(u, -1, -v); break;
                        case CubemapFace.PositiveZ: d = new Vector3(u, -v, 1); break;
                        default: d = new Vector3(-u, -v, -1); break;
                    }
                    d.Normalize();
                    Color c = d.y > 0f
                        ? Color.Lerp(new Color(0.45f, 0.48f, 0.55f), new Color(0.12f, 0.14f, 0.22f), d.y)
                        : new Color(0.10f, 0.07f, 0.14f);
                    if (d.y > 0.35f && Mathf.Abs(d.x - 0.45f) < 0.16f) c = Color.white;
                    if (d.y > 0.55f && Mathf.Abs(d.x + 0.5f) < 0.09f) c = new Color(0.7f, 0.85f, 1f);
                    if (d.y > 0f && d.y < 0.25f && d.z < -0.6f) c = new Color(0.9f, 0.55f, 0.7f);
                    px[y * n + x] = c;
                }
                cube.SetPixels(px, face);
            }
            cube.Apply();
            return cube;
        }
    }
}
