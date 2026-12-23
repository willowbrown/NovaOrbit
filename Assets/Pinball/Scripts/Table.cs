using System.Collections.Generic;
using UnityEngine;

namespace Pinball
{
    /// <summary>
    /// Builds the whole table in code. The table lies flat in the XZ plane and the slope
    /// of a real machine is produced by tilting gravity towards -Z.
    /// </summary>
    public class Table
    {
        public const float LeftX = -5f;
        public const float LaneX = 4.6f;          // wall between playfield and shooter lane
        public const float RightX = 5.6f;
        public const float CentreX = -0.2f;       // centre of the playfield
        public const float DrainZ = -9.3f;
        public static readonly Vector3 LaunchSpot = new Vector3(5.1f, Ball.Radius, -8.7f);

        public Ball ball;                                      // the one served to the plunger
        public readonly List<Ball> balls = new List<Ball>();   // including the multiball spares
        public readonly List<Flipper> leftFlippers = new List<Flipper>();
        public readonly List<Flipper> rightFlippers = new List<Flipper>();
        public Collider gate;
        public Renderer gateLook;
        public Transform plunger;
        public readonly List<DropTarget> targets = new List<DropTarget>();
        public readonly List<Rollover> rollovers = new List<Rollover>();

        readonly Transform root;
        readonly PhysicsMaterial wallBounce, rubber, softRubber, flipperSurface, slick;
        readonly Material chrome, rail, wood, red;

        public Table(Transform parent)
        {
            root = new GameObject("Table").transform;
            root.SetParent(parent, false);

            slick = Surface(0f, PhysicsMaterialCombine.Minimum);
            wallBounce = Surface(0.35f, PhysicsMaterialCombine.Maximum);
            rubber = Surface(0.6f, PhysicsMaterialCombine.Maximum);
            softRubber = Surface(0.5f, PhysicsMaterialCombine.Maximum);   // kickers and drop targets
            flipperSurface = Surface(0.2f, PhysicsMaterialCombine.Average);

            chrome = Art.Solid(new Color(0.82f, 0.84f, 0.88f), 1f, 0.85f);
            rail = Art.Solid(new Color(0.55f, 0.6f, 0.72f), 0.9f, 0.7f);
            wood = Art.Solid(new Color(0.12f, 0.08f, 0.16f), 0.1f, 0.6f);
            red = Art.Solid(new Color(0.85f, 0.08f, 0.12f), 0f, 0.7f);

            BuildBed();
            BuildWalls();
            BuildBumpers();
            BuildSlingshots();
            BuildFlippers();
            BuildTargets();
            BuildRamp();
            BuildRollovers();
            BuildBall();
        }

        static PhysicsMaterial Surface(float bounce, PhysicsMaterialCombine combine)
        {
            return new PhysicsMaterial
            {
                bounciness = bounce,
                bounceCombine = combine,
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };
        }

        // ---- building blocks -------------------------------------------------------------

        GameObject Shape(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material material, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent ? parent : root, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>A straight wall with a rounded post at each end.</summary>
        GameObject Wall(Vector2 a, Vector2 b, Material material, PhysicsMaterial physics, float thickness = 0.2f, bool posts = true)
        {
            Vector2 d = b - a;
            var pos = new Vector3((a.x + b.x) / 2f, 0.3f, (a.y + b.y) / 2f);
            var go = Shape(PrimitiveType.Cube, "Wall", pos, new Vector3(thickness, 0.6f, d.magnitude), material);
            go.transform.localRotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.y));
            go.AddComponent<BoxCollider>().sharedMaterial = physics;
            if (posts)
            {
                Post(a, thickness / 2f, material, physics);
                Post(b, thickness / 2f, material, physics);
            }
            return go;
        }

        void Post(Vector2 at, float radius, Material material, PhysicsMaterial physics)
        {
            var go = Shape(PrimitiveType.Cylinder, "Post", new Vector3(at.x, 0.31f, at.y), new Vector3(radius * 2f, 0.31f, radius * 2f), material);
            var c = go.AddComponent<CapsuleCollider>();   // the straight part spans the ball's height
            c.radius = 0.5f;
            c.height = 4f;
            c.sharedMaterial = physics;
        }

        GameObject Solid(string name, Mesh mesh, Material material, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ---- the parts -------------------------------------------------------------------

        void BuildBed()
        {
            const float minZ = -10f, maxZ = 10.4f;

            var bed = new GameObject("Bed");
            bed.transform.SetParent(root, false);
            var floor = bed.AddComponent<BoxCollider>();
            floor.center = new Vector3(0.3f, -0.5f, 0.2f);
            floor.size = new Vector3(11.4f, 1f, 21.4f);
            floor.sharedMaterial = slick;
            var glass = bed.AddComponent<BoxCollider>();   // invisible: keeps the ball on the table
            glass.center = new Vector3(0.3f, 1.15f, 0.2f);
            glass.size = new Vector3(11.4f, 1f, 21.4f);
            glass.sharedMaterial = slick;

            var paint = Art.Solid(Color.white, 0f, 0.55f);
            paint.mainTexture = Art.Playfield(LeftX, RightX, minZ, maxZ);
            var mesh = new Mesh
            {
                vertices = new[]
                {
                    new Vector3(LeftX, 0f, minZ), new Vector3(LeftX, 0f, maxZ),
                    new Vector3(RightX, 0f, maxZ), new Vector3(RightX, 0f, minZ)
                },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            mesh.RecalculateNormals();
            Solid("Playfield", mesh, paint, root);

            // cabinet sides and apron
            Shape(PrimitiveType.Cube, "SideL", new Vector3(LeftX - 0.45f, 0.1f, 0.2f), new Vector3(0.7f, 1.4f, 21.2f), wood);
            Shape(PrimitiveType.Cube, "SideR", new Vector3(RightX + 0.45f, 0.1f, 0.2f), new Vector3(0.7f, 1.4f, 21.2f), wood);
            Shape(PrimitiveType.Cube, "Back", new Vector3(0.3f, 0.1f, 10.85f), new Vector3(12.2f, 1.4f, 0.7f), wood);
            Shape(PrimitiveType.Cube, "Front", new Vector3(0.3f, -0.2f, -10.35f), new Vector3(12.2f, 1f, 0.7f), wood);
        }

        void BuildWalls()
        {
            Wall(new Vector2(LeftX, -10f), new Vector2(LeftX, 5f), rail, wallBounce);
            Wall(new Vector2(RightX, -10f), new Vector2(RightX, 5f), rail, wallBounce);
            Wall(new Vector2(LaneX, -10f), new Vector2(LaneX, 5.5f), rail, wallBounce);

            // the rounded top that carries a launched ball across the table
            const int steps = 40;
            float cx = (LeftX + RightX) / 2f, r = (RightX - LeftX) / 2f;
            Vector2 last = new Vector2(RightX, 5f);
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.PI * i / steps;
                var next = new Vector2(cx + Mathf.Cos(a) * r, 5f + Mathf.Sin(a) * r);
                Wall(last, next, rail, wallBounce, 0.2f, false);
                last = next;
            }

            // one-way gate at the top of the shooter lane
            var g = Wall(new Vector2(LaneX, 5.5f), new Vector2(RightX, 6.35f), chrome, wallBounce, 0.08f, false);
            gate = g.GetComponent<Collider>();
            gateLook = g.GetComponent<Renderer>();

            // inlane guides leading down to the flippers
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 top = Mirror(side, 4f, -3.6f), bend = Mirror(side, 4f, -6f), end = Mirror(side, 2.1f, -7.3f);
                Wall(top, bend, chrome, wallBounce, 0.16f);
                Wall(bend, end, chrome, wallBounce, 0.16f);
            }

            // plunger
            var p = Shape(PrimitiveType.Cube, "Plunger", new Vector3(LaunchSpot.x, 0.27f, -9.25f), new Vector3(0.7f, 0.45f, 0.5f), red);
            p.AddComponent<BoxCollider>().sharedMaterial = slick;
            plunger = p.transform;
        }

        /// <summary>A point given as a distance out from the playfield centre, on the left (-1) or right (+1).</summary>
        static Vector2 Mirror(float side, float out_, float z)
        {
            return new Vector2(CentreX + side * out_, z);
        }

        void BuildBumpers()
        {
            Bumper(new Vector2(CentreX - 1.55f, 4.7f), new Color(1f, 0.15f, 0.35f));
            Bumper(new Vector2(CentreX + 1.55f, 4.7f), new Color(0.1f, 0.85f, 1f));
            Bumper(new Vector2(CentreX, 2.5f), new Color(1f, 0.65f, 0.05f));
            Bumper(new Vector2(CentreX, 6.05f), new Color(0.3f, 1f, 0.3f));
            Bumper(new Vector2(CentreX - 2.75f, 3.25f), new Color(0.65f, 0.3f, 1f));
            Bumper(new Vector2(CentreX + 2.95f, 3.1f), new Color(1f, 0.35f, 0.05f));
        }

        void Bumper(Vector2 at, Color color)
        {
            var go = new GameObject("Bumper");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(at.x, 0f, at.y);
            var c = go.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 0.4f, 0f);
            c.radius = 0.62f;
            c.height = 2.4f;
            c.sharedMaterial = rubber;

            var lamp = Art.Glow(color, 0.35f);
            Shape(PrimitiveType.Cylinder, "Ring", new Vector3(0f, 0.06f, 0f), new Vector3(1.6f, 0.06f, 1.6f), chrome, go.transform);
            Shape(PrimitiveType.Cylinder, "Body", new Vector3(0f, 0.34f, 0f), new Vector3(1.15f, 0.34f, 1.15f), Art.Solid(Color.white, 0f, 0.8f), go.transform);
            var cap = new GameObject("Cap").transform;
            cap.SetParent(go.transform, false);
            cap.localPosition = new Vector3(0f, 0.72f, 0f);
            Shape(PrimitiveType.Cylinder, "Skirt", Vector3.zero, new Vector3(1.4f, 0.09f, 1.4f), lamp, cap);
            Shape(PrimitiveType.Sphere, "Dome", new Vector3(0f, 0.08f, 0f), new Vector3(0.95f, 0.45f, 0.95f), lamp, cap);
            Shape(PrimitiveType.Sphere, "Stud", new Vector3(0f, 0.31f, 0f), new Vector3(0.28f, 0.16f, 0.28f), chrome, cap);

            var b = go.AddComponent<Bumper>();
            b.cap = cap;
            b.lamp = lamp;
            b.color = color;
        }

        void BuildSlingshots()
        {
            var color = new Color(0.55f, 0.3f, 1f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector2 a = Mirror(side, 3.2f, -3.7f), b = Mirror(side, 3.2f, -5.6f), c = Mirror(side, 2.2f, -6.3f);
                var lamp = Art.Glow(color, 0.25f);
                Solid("SlingPlate", Art.Prism(new[] { a, b, c }, 0.45f, 0.56f), lamp, root);
                Wall(a, b, chrome, wallBounce, 0.14f);
                Wall(b, c, chrome, wallBounce, 0.14f);
                var face = Wall(a, c, red, softRubber, 0.16f, false);

                var s = face.AddComponent<Slingshot>();
                Vector2 along = c - a;
                Vector2 normal = new Vector2(-along.y, along.x).normalized;
                if (normal.x * side > 0f) normal = -normal;   // point towards the middle
                // aim up the table rather than across at the other kicker
                s.kickDirection = new Vector3(normal.x, 0f, normal.y + 0.9f).normalized;
                s.lamp = lamp;
                s.color = color;
            }
        }

        void BuildFlippers()
        {
            // the main pair at the bottom, and a shorter pair half way up on the same keys
            leftFlippers.Add(Flipper(new Vector2(CentreX - 2f, -7.45f), 1f, 28f, -30f, 1.6f));
            rightFlippers.Add(Flipper(new Vector2(CentreX + 2f, -7.45f), -1f, -28f, 30f, 1.6f));
            leftFlippers.Add(Flipper(new Vector2(CentreX - 3.9f, -1.2f), 1f, 32f, -28f, 1.15f));
            rightFlippers.Add(Flipper(new Vector2(CentreX + 3.9f, -1.2f), -1f, -32f, 28f, 1.15f));
            // the upper pair only flicks, so the ball cannot be trapped on it by a held key
            leftFlippers[1].holdLimit = rightFlippers[1].holdLimit = 0.3f;

            // ledges that feed the ball from the side walls onto the upper pair
            Wall(new Vector2(LeftX, -0.3f), new Vector2(CentreX - 3.9f, -1.05f), chrome, wallBounce, 0.16f);
            Wall(new Vector2(LaneX, -0.3f), new Vector2(CentreX + 3.9f, -1.05f), chrome, wallBounce, 0.16f);
        }

        Flipper Flipper(Vector2 pivot, float direction, float restYaw, float activeYaw, float length)
        {
            const float baseRadius = 0.27f, tipRadius = 0.15f;

            var outline = new List<Vector2>();
            for (int i = 0; i <= 8; i++)
            {
                float a = Mathf.PI / 2f + Mathf.PI * i / 8f;
                outline.Add(new Vector2(Mathf.Cos(a) * baseRadius * direction, Mathf.Sin(a) * baseRadius));
            }
            for (int i = 0; i <= 8; i++)
            {
                float a = -Mathf.PI / 2f + Mathf.PI * i / 8f;
                outline.Add(new Vector2((length + Mathf.Cos(a) * tipRadius) * direction, Mathf.Sin(a) * tipRadius));
            }

            var mesh = Art.Prism(outline, 0.04f, 0.5f);
            var go = Solid("Flipper", mesh, Art.Solid(new Color(1f, 0.82f, 0.1f), 0.1f, 0.75f), root);
            go.transform.localPosition = new Vector3(pivot.x, 0f, pivot.y);
            go.transform.localRotation = Quaternion.Euler(0f, restYaw, 0f);
            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var collider = go.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            collider.sharedMaterial = flipperSurface;
            Shape(PrimitiveType.Cylinder, "Pin", new Vector3(0f, 0.52f, 0f), new Vector3(0.24f, 0.04f, 0.24f), chrome, go.transform);

            var f = go.AddComponent<Flipper>();
            f.restYaw = restYaw;
            f.activeYaw = activeYaw;
            return f;
        }

        void BuildTargets()
        {
            var face = Art.Glow(new Color(0.2f, 1f, 0.5f), 0.5f);
            for (int i = 0; i < 3; i++)
            {
                var go = Shape(PrimitiveType.Cube, "DropTarget", new Vector3(LeftX + 0.42f, 0.3f, 0.55f + i * 0.9f), new Vector3(0.24f, 0.6f, 0.75f), face);
                go.AddComponent<BoxCollider>().sharedMaterial = softRubber;
                targets.Add(go.AddComponent<DropTarget>());
            }
            // a rubber post on the right to balance the bank
            Post(new Vector2(LaneX - 1.35f, 0.9f), 0.28f, red, rubber);
        }

        void BuildRollovers()
        {
            foreach (float x in new[] { -1.8f, -0.6f, 0.6f, 1.8f })
                Wall(new Vector2(CentreX + x, 7f), new Vector2(CentreX + x, 8.1f), chrome, wallBounce, 0.16f);

            foreach (float x in new[] { -1.2f, 0f, 1.2f })
            {
                var lamp = Art.Glow(new Color(1f, 0.8f, 0.2f), 0.08f);
                var go = Shape(PrimitiveType.Cylinder, "Rollover", new Vector3(CentreX + x, 0.01f, 7.55f), new Vector3(0.6f, 0.01f, 0.6f), lamp);
                var r = go.AddComponent<Rollover>();
                r.lamp = lamp;
                rollovers.Add(r);
            }
        }

        void BuildRamp()
        {
            foreach (float side in new[] { -0.55f, 0.55f })
                Wall(new Vector2(Ramp.Mouth.x + side, Ramp.Mouth.z - 0.2f), new Vector2(Ramp.Mouth.x + side * 0.85f, Ramp.Mouth.z + 0.7f), chrome, wallBounce, 0.1f);

            var ramp = new GameObject("Ramp").AddComponent<Ramp>();
            ramp.transform.SetParent(root, false);
            ramp.Build(chrome, Art.Glow(new Color(0.2f, 0.8f, 1f), 0.9f));
        }

        void BuildBall()
        {
            var steel = Art.Solid(new Color(0.78f, 0.8f, 0.83f), 1f, 0.93f);
            for (int i = 0; i < 3; i++) balls.Add(MakeBall(steel));
            ball = balls[0];
            balls[1].gameObject.SetActive(false);
            balls[2].gameObject.SetActive(false);
        }

        Ball MakeBall(Material steel)
        {
            var go = Shape(PrimitiveType.Sphere, "SteelBall", LaunchSpot, Vector3.one * Ball.Radius * 2f, steel);
            go.AddComponent<SphereCollider>().sharedMaterial = slick;
            var body = go.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.linearDamping = 0.05f;
            body.angularDamping = 0.5f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            return go.AddComponent<Ball>();
        }
    }
}
