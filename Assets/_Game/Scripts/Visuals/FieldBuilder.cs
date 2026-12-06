using SoccerGame.Gameplay;
using UnityEngine;

namespace SoccerGame.Visuals
{
    /// <summary>
    /// Hele banen: 105 x 68 m græs i striber, alle kridtlinjer og hjørneflag.
    /// Vores mål står ved z = Pitch.GoalZ, og banen går mod negativ z.
    /// </summary>
    public static class FieldBuilder
    {
        public const float Length = 105f;
        public const float HalfWidth = 34f;
        public static float NearLine => Pitch.GoalZ;
        public static float FarLine => Pitch.GoalZ - Length;
        public static float CenterZ => Pitch.GoalZ - Length / 2f;

        const float LineW = 0.12f;
        const float LineH = 0.01f;
        const float LineY = 0.005f;

        static readonly Color GrassA = new Color(0.24f, 0.56f, 0.24f);
        static readonly Color GrassB = new Color(0.20f, 0.49f, 0.21f);
        static readonly Color Apron = new Color(0.18f, 0.42f, 0.19f);
        static readonly Color LineColor = new Color(0.96f, 0.96f, 0.96f);
        static readonly Color FlagColor = new Color(1f, 0.85f, 0.1f);

        public static void Build(Transform parent)
        {
            var root = new GameObject("Field").transform;
            root.SetParent(parent, false);

            // Græs: kant rundt om banen og striber på selve banen
            var apron = new BoxBatch();
            apron.Add(new Vector3(0f, -0.06f, CenterZ), new Vector3(HalfWidth * 2f + 30f, 0.1f, Length + 30f));
            apron.Build("Apron", root, Materials.Get(Apron, 0.05f), false);

            var stripesA = new BoxBatch();
            var stripesB = new BoxBatch();
            const int stripes = 18;
            float stripeLen = Length / stripes;
            for (int i = 0; i < stripes; i++)
            {
                var batch = i % 2 == 0 ? stripesA : stripesB;
                batch.Add(new Vector3(0f, -0.05f, NearLine - stripeLen * (i + 0.5f)), new Vector3(HalfWidth * 2f + 4f, 0.1f, stripeLen));
            }
            stripesA.Build("GrassA", root, Materials.Get(GrassA, 0.05f), false);
            stripesB.Build("GrassB", root, Materials.Get(GrassB, 0.05f), false);

            // Kridtlinjer
            var lines = new BoxBatch();
            Line(lines, new Vector3(-HalfWidth, 0, NearLine), new Vector3(-HalfWidth, 0, FarLine)); // sidelinjer
            Line(lines, new Vector3(HalfWidth, 0, NearLine), new Vector3(HalfWidth, 0, FarLine));
            Line(lines, new Vector3(-HalfWidth, 0, NearLine), new Vector3(HalfWidth, 0, NearLine)); // mållinjer
            Line(lines, new Vector3(-HalfWidth, 0, FarLine), new Vector3(HalfWidth, 0, FarLine));
            Line(lines, new Vector3(-HalfWidth, 0, CenterZ), new Vector3(HalfWidth, 0, CenterZ)); // midterlinje
            Circle(lines, new Vector3(0, 0, CenterZ), 9.15f, 0f, 360f, null);
            Spot(lines, new Vector3(0, 0, CenterZ));

            EndMarkings(lines, NearLine, -1f);
            EndMarkings(lines, FarLine, 1f);
            lines.Build("Lines", root, Materials.Get(LineColor, 0.05f), false);

            // Hjørneflag
            var poles = new BoxBatch();
            var flags = new BoxBatch();
            foreach (float z in new[] { NearLine, FarLine })
            foreach (float x in new[] { -HalfWidth, HalfWidth })
            {
                poles.Add(new Vector3(x, 0.75f, z), new Vector3(0.04f, 1.5f, 0.04f));
                flags.Add(new Vector3(x + Mathf.Sign(-x) * 0.2f, 1.35f, z), new Vector3(0.4f, 0.28f, 0.01f));
            }
            poles.Build("CornerPoles", root, Materials.Get(Color.white));
            flags.Build("CornerFlags", root, Materials.Get(FlagColor));
        }

        /// <summary>Målfelt, straffesparksfelt, plet og bue i den ene ende. dir peger ind på banen.</summary>
        static void EndMarkings(BoxBatch lines, float goalLine, float dir)
        {
            // Målfelt (5,5 m)
            float gz = goalLine + dir * 5.5f;
            Line(lines, new Vector3(-9.16f, 0, gz), new Vector3(9.16f, 0, gz));
            Line(lines, new Vector3(-9.16f, 0, goalLine), new Vector3(-9.16f, 0, gz));
            Line(lines, new Vector3(9.16f, 0, goalLine), new Vector3(9.16f, 0, gz));

            // Straffesparksfelt (16,5 m)
            float pz = goalLine + dir * 16.5f;
            Line(lines, new Vector3(-20.16f, 0, pz), new Vector3(20.16f, 0, pz));
            Line(lines, new Vector3(-20.16f, 0, goalLine), new Vector3(-20.16f, 0, pz));
            Line(lines, new Vector3(20.16f, 0, goalLine), new Vector3(20.16f, 0, pz));

            // Plet og bue (kun den del, der ligger uden for feltet)
            var spot = new Vector3(0, 0, goalLine + dir * 11f);
            Spot(lines, spot);
            Circle(lines, spot, 9.15f, 0f, 360f, p => Mathf.Abs(p.z - goalLine) > 16.5f);
        }

        static void Line(BoxBatch b, Vector3 a, Vector3 c)
        {
            a.y = c.y = LineY;
            b.AddSegment(a, c, LineW, LineH);
        }

        static void Circle(BoxBatch b, Vector3 center, float radius, float fromDeg, float toDeg, System.Func<Vector3, bool> keep)
        {
            const int segments = 64;
            for (int i = 0; i < segments; i++)
            {
                float a0 = Mathf.Lerp(fromDeg, toDeg, i / (float)segments) * Mathf.Deg2Rad;
                float a1 = Mathf.Lerp(fromDeg, toDeg, (i + 1) / (float)segments) * Mathf.Deg2Rad;
                var p0 = center + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * radius;
                var p1 = center + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * radius;
                if (keep != null && !keep((p0 + p1) * 0.5f)) continue;
                // Lidt længere stykker, så der ikke opstår huller mellem dem
                Vector3 d = (p1 - p0).normalized * 0.03f;
                Line(b, p0 - d, p1 + d);
            }
        }

        static void Spot(BoxBatch b, Vector3 p)
        {
            b.Add(new Vector3(p.x, LineY, p.z), new Vector3(0.22f, LineH, 0.22f));
        }
    }
}
