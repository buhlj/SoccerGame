using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>
    /// Bygger en simpel bane af Unitys standardfigurer. Det er gratis "pladsholder-grafik":
    /// senere udskifter vi bare de enkelte dele med rigtige 3D-modeller, uden at røre spillogikken.
    /// </summary>
    public static class PitchBuilder
    {
        public struct Result
        {
            public BallFlight Ball;
            public Keeper Keeper;
            public Transform Shooter;
            public Transform AimMarker;
        }

        static readonly Color Grass = new Color(0.22f, 0.55f, 0.24f);
        static readonly Color GrassDark = new Color(0.19f, 0.49f, 0.21f);
        static readonly Color Line = new Color(0.95f, 0.95f, 0.95f);
        static readonly Color KeeperColor = new Color(0.98f, 0.75f, 0.1f);
        static readonly Color ShooterColor = new Color(0.15f, 0.35f, 0.85f);

        public static Result Build(Transform root)
        {
            // Græs i striber
            for (int i = 0; i < 12; i++)
            {
                var stripe = Make(PrimitiveType.Cube, "Grass", root, i % 2 == 0 ? Grass : GrassDark);
                stripe.localScale = new Vector3(70f, 0.1f, 5f);
                stripe.position = new Vector3(0f, -0.05f, -18f + i * 5f + 2.5f);
            }

            // Linjer: mållinje, målfelt, straffesparksfelt og plet
            LineBox(root, Pitch.GoalZ, 0f, 40f, 0.12f);                 // mållinje
            LineBox(root, Pitch.GoalZ - 5.5f, 0f, 18.32f, 0.12f);       // målfelt forkant
            LineBox(root, Pitch.GoalZ - 2.75f, 9.16f, 0.12f, 5.5f);     // målfelt sider
            LineBox(root, Pitch.GoalZ - 2.75f, -9.16f, 0.12f, 5.5f);
            LineBox(root, Pitch.GoalZ - 16.5f, 0f, 40.32f, 0.12f);      // feltet forkant
            LineBox(root, Pitch.GoalZ - 8.25f, 20.16f, 0.12f, 16.5f);   // feltet sider
            LineBox(root, Pitch.GoalZ - 8.25f, -20.16f, 0.12f, 16.5f);
            var spot = Make(PrimitiveType.Cylinder, "PenaltySpot", root, Line);
            spot.localScale = new Vector3(0.22f, 0.006f, 0.22f);
            spot.position = new Vector3(0f, 0.006f, 0f);

            // Mål
            float postX = Pitch.GoalHalfWidth + Pitch.PostRadius;
            float d = Pitch.PostRadius * 2f;
            var leftPost = Make(PrimitiveType.Cube, "PostLeft", root, Color.white);
            leftPost.localScale = new Vector3(d, Pitch.GoalHeight + d, d);
            leftPost.position = new Vector3(-postX, (Pitch.GoalHeight + d) / 2f, Pitch.GoalZ);
            var rightPost = Make(PrimitiveType.Cube, "PostRight", root, Color.white);
            rightPost.localScale = leftPost.localScale;
            rightPost.position = new Vector3(postX, leftPost.position.y, Pitch.GoalZ);
            var bar = Make(PrimitiveType.Cube, "Crossbar", root, Color.white);
            bar.localScale = new Vector3(postX * 2f + d, d, d);
            bar.position = new Vector3(0f, Pitch.GoalHeight + Pitch.PostRadius, Pitch.GoalZ);

            // Net (simple grå stænger bagved, så målet har dybde)
            Color net = new Color(0.8f, 0.8f, 0.8f);
            var backTop = Make(PrimitiveType.Cube, "NetTop", root, net);
            backTop.localScale = new Vector3(postX * 2f, 0.04f, 0.04f);
            backTop.position = new Vector3(0f, Pitch.GoalHeight * 0.8f, Pitch.GoalZ + 1.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                var side = Make(PrimitiveType.Cube, "NetSide", root, net);
                side.localScale = new Vector3(0.04f, 0.04f, 1.9f);
                side.position = new Vector3(s * postX, Pitch.GoalHeight * 0.9f, Pitch.GoalZ + 0.9f);
                var back = Make(PrimitiveType.Cube, "NetBack", root, net);
                back.localScale = new Vector3(0.04f, Pitch.GoalHeight * 0.8f, 0.04f);
                back.position = new Vector3(s * postX, Pitch.GoalHeight * 0.4f, Pitch.GoalZ + 1.8f);
            }
            var netWall = Make(PrimitiveType.Cube, "NetBackWall", root, new Color(0.85f, 0.88f, 0.9f));
            netWall.localScale = new Vector3(postX * 2f, Pitch.GoalHeight * 0.8f, 0.01f);
            netWall.position = new Vector3(0f, Pitch.GoalHeight * 0.4f, Pitch.GoalZ + 1.85f);

            // Tribuner som baggrund
            Color[] crowd = { new Color(0.75f, 0.2f, 0.2f), new Color(0.2f, 0.3f, 0.7f), new Color(0.85f, 0.85f, 0.85f) };
            for (int i = 0; i < 3; i++)
            {
                var stand = Make(PrimitiveType.Cube, "Stand", root, crowd[i]);
                stand.localScale = new Vector3(70f, 2.5f, 3f);
                stand.position = new Vector3(0f, 1.25f + i * 2.5f, Pitch.GoalZ + 8f + i * 3f);
                var standBack = Make(PrimitiveType.Cube, "StandBehindShooter", root, crowd[(i + 1) % 3]);
                standBack.localScale = new Vector3(70f, 2.5f, 3f);
                standBack.position = new Vector3(0f, 1.25f + i * 2.5f, -20f - i * 3f);
            }

            // Bold
            var ballT = Make(PrimitiveType.Sphere, "Ball", root, Color.white);
            ballT.localScale = Vector3.one * BallFlight.Radius * 2f;
            var ball = ballT.gameObject.AddComponent<BallFlight>();
            ball.ResetTo(new Vector3(0f, BallFlight.Radius, 0f));
            var stripeT = Make(PrimitiveType.Sphere, "BallPattern", ballT, Color.black);
            stripeT.localScale = new Vector3(0.35f, 1.02f, 0.35f);
            stripeT.localPosition = Vector3.zero;
            AddTrail(ballT.gameObject);

            // Keeper
            var keeperRoot = new GameObject("Keeper").transform;
            keeperRoot.SetParent(root);
            var keeperBody = Make(PrimitiveType.Capsule, "KeeperBody", keeperRoot, KeeperColor);
            keeperBody.localScale = new Vector3(0.5f, 0.9f, 0.4f);
            for (int s = -1; s <= 1; s += 2)
            {
                var glove = Make(PrimitiveType.Sphere, "Glove", keeperBody, Color.white);
                glove.localScale = new Vector3(0.45f, 0.22f, 0.5f);
                glove.localPosition = new Vector3(s * 0.75f, 0.75f, -0.3f);
            }
            var keeper = keeperRoot.gameObject.AddComponent<Keeper>();
            keeper.Init(keeperBody);

            // Skytte (bruges når du er keeper)
            var shooter = Make(PrimitiveType.Capsule, "Shooter", root, ShooterColor);
            shooter.localScale = new Vector3(0.5f, 0.9f, 0.4f);
            shooter.position = new Vector3(-1.2f, 0.9f, -2f);

            // Sigte-ring
            var aim = Make(PrimitiveType.Cylinder, "AimMarker", root, new Color(1f, 0.9f, 0.1f));
            aim.localScale = new Vector3(0.45f, 0.01f, 0.45f);
            aim.rotation = Quaternion.Euler(90f, 0f, 0f);
            aim.gameObject.SetActive(false);

            return new Result { Ball = ball, Keeper = keeper, Shooter = shooter, AimMarker = aim };
        }

        static void LineBox(Transform root, float z, float x, float width, float depth)
        {
            var t = Make(PrimitiveType.Cube, "Line", root, Line);
            t.localScale = new Vector3(width, 0.01f, depth);
            t.position = new Vector3(x, 0.005f, z);
        }

        static Transform Make(PrimitiveType type, string name, Transform parent, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>()); // vi bruger vores egen boldfysik
            go.transform.SetParent(parent, false);
            var renderer = go.GetComponent<Renderer>();
            renderer.material.color = color;
            return go.transform;
        }

        static void AddTrail(GameObject ball)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            var trail = ball.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.startWidth = 0.18f;
            trail.endWidth = 0f;
            trail.material = new Material(shader);
            trail.startColor = new Color(1f, 1f, 1f, 0.6f);
            trail.endColor = new Color(1f, 1f, 1f, 0f);
            trail.emitting = false;
        }
    }
}
