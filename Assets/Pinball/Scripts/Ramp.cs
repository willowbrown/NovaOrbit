using System.Collections.Generic;
using UnityEngine;

namespace Pinball
{
    /// <summary>
    /// A wire ramp. A ball shot into its mouth fast enough is carried up over the bumpers
    /// and dropped into the left inlane, ready for the left flipper.
    /// </summary>
    public class Ramp : MonoBehaviour
    {
        public static readonly Vector3 Mouth = new Vector3(1.5f, Ball.Radius, 0.4f);
        const float EntrySpeed = 7f;

        static readonly Vector3[] Route =
        {
            Mouth,
            new Vector3(1.6f, 0.9f, 2.0f),
            new Vector3(1.9f, 1.9f, 4.2f),
            new Vector3(1.0f, 2.3f, 6.2f),
            new Vector3(-1.0f, 2.35f, 6.6f),
            new Vector3(-2.9f, 2.2f, 5.2f),
            new Vector3(-3.9f, 1.9f, 2.5f),
            new Vector3(-4.0f, 1.5f, -0.5f),
            new Vector3(-3.9f, 1.0f, -2.6f),
            new Vector3(-3.8f, Ball.Radius, -4.4f),
        };

        List<Vector3> path;

        /// <summary>Lays the two wires and their cross ties.</summary>
        public void Build(Material wire, Material tie)
        {
            path = Smooth(Route, 10);
            for (int i = 0; i + 1 < path.Count; i++)
            {
                Vector3 a = path[i], b = path[i + 1];
                Vector3 across = Vector3.Cross(Vector3.up, b - a).normalized * 0.27f;
                Vector3 across2 = i + 2 < path.Count ? Vector3.Cross(Vector3.up, path[i + 2] - b).normalized * 0.27f : across;
                Vector3 drop = Vector3.down * 0.17f;
                Rod(a + across + drop, b + across2 + drop, 0.07f, wire);
                Rod(a - across + drop, b - across2 + drop, 0.07f, wire);
                if (i % 5 == 2) Rod(a + across + Vector3.down * 0.24f, a - across + Vector3.down * 0.24f, 0.06f, tie);
            }
        }

        void Rod(Vector3 a, Vector3 b, float thickness, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Wire";
            go.transform.SetParent(transform, false);
            go.transform.position = (a + b) / 2f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
            go.transform.localScale = new Vector3(thickness, (b - a).magnitude / 2f + 0.01f, thickness);
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>Catmull-Rom through the route points.</summary>
        static List<Vector3> Smooth(Vector3[] p, int steps)
        {
            var result = new List<Vector3>();
            for (int i = 0; i + 1 < p.Length; i++)
            {
                Vector3 p0 = p[Mathf.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(i + 2, p.Length - 1)];
                for (int s = 0; s < steps; s++)
                {
                    float t = (float)s / steps;
                    result.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t
                        + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                }
            }
            result.Add(p[p.Length - 1]);
            return result;
        }

        void FixedUpdate()
        {
            var game = GameManager.Instance;
            foreach (var ball in game.Table.balls)
            {
                if (!ball.gameObject.activeSelf || ball.Riding) continue;
                Vector3 p = ball.Body.position;
                if (Mathf.Abs(p.x - Mouth.x) > 0.36f || p.z < Mouth.z - 0.1f || p.z > Mouth.z + 0.5f) continue;
                if (ball.Body.linearVelocity.z < EntrySpeed) continue;
                ball.Ride(path);
                game.HitRamp();
            }
        }
    }
}
