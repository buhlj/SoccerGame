using SoccerGame.Visuals;
using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>
    /// Bygger banen, stadionet og de ting, der bevæger sig (bold, keeper, skytte).
    /// Alt er gratis "pladsholder-grafik" lavet af simple figurer: senere kan de enkelte dele
    /// skiftes ud med rigtige 3D-modeller uden at røre spillogikken.
    /// </summary>
    public static class PitchBuilder
    {
        public struct Result
        {
            public BallFlight Ball;
            public Keeper Keeper;
            public Transform Shooter;
            public Transform AimMarker;
            public GoalNet Net;
            public Crowd Crowd;
        }

        static readonly Color KeeperColor = new Color(0.98f, 0.75f, 0.1f);
        static readonly Color ShooterColor = new Color(0.85f, 0.17f, 0.15f);

        public static Result Build(Transform root)
        {
            FieldBuilder.Build(root);
            var crowd = StadiumBuilder.Build(root);
            var net = GoalNet.Build(root, Pitch.GoalZ, 1f);
            GoalNet.Build(root, FieldBuilder.FarLine, -1f);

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

            return new Result { Ball = ball, Keeper = keeper, Shooter = shooter, AimMarker = aim, Net = net, Crowd = crowd };
        }

        /// <summary>En simpel spillerfigur (kapsel), der står på græsset. Bruges til med- og modspillere i kampene.</summary>
        public static Transform MakeFigure(string name, Transform parent, Color color)
        {
            var t = Make(PrimitiveType.Capsule, name, parent, color);
            t.localScale = new Vector3(0.5f, 0.9f, 0.4f);
            t.position = new Vector3(0f, 0.9f, 0f);
            t.gameObject.SetActive(false);
            return t;
        }

        /// <summary>En flad ring på græsset, fx under din egen spiller.</summary>
        public static Transform MakeRing(string name, Transform parent, Color color, float diameter)
        {
            var t = Make(PrimitiveType.Cylinder, name, parent, color);
            t.localScale = new Vector3(diameter, 0.01f, diameter);
            t.gameObject.SetActive(false);
            return t;
        }

        static Transform Make(PrimitiveType type, string name, Transform parent, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>()); // vi bruger vores egen boldfysik
            go.transform.SetParent(parent, false);
            Materials.Apply(go, color, 0.3f);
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
