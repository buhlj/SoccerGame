using SoccerGame.Visuals;
using UnityEngine;

namespace SoccerGame.Career
{
    /// <summary>
    /// En sød, enkel fodboldspiller bygget af simple figurer ud fra en PlayerProfile.
    /// Står med fødderne i y = 0 og kigger mod +z. Ca. 1,80 m høj (mellem-højde).
    ///
    /// Leddene (Hips, Spine, Head, arme og ben) kan drejes af animationer (fx Celebrations).
    /// Kan genbruges af kampen til alle spillere: PlayerFigure.Build(parent, profil).
    ///
    /// Opbygning:
    ///   Player (PlayerFigure)  - flyttes og drejes af spillet
    ///     Scaler               - skaleres efter højde
    ///       Hips               - hofterne (0,85 m oppe). Hele kroppen hopper/drejer herfra
    ///         Shorts, LegL, LegR
    ///         Spine            - overkrop med trøje, mønster og nummer på ryggen
    ///           Head, ArmL, ArmR
    /// </summary>
    public class PlayerFigure : MonoBehaviour
    {
        public const float HipHeight = 0.85f;
        const float TorsoW = 0.5f, TorsoH = 0.55f, TorsoD = 0.28f;
        const float HeadRadius = 0.19f;

        static readonly Color BootColor = new Color(0.1f, 0.1f, 0.12f);
        static readonly Color EyeColor = new Color(0.08f, 0.08f, 0.1f);
        static readonly Color MouthColor = new Color(0.55f, 0.18f, 0.18f);
        static readonly Color GloveColor = new Color(0.95f, 0.95f, 0.9f);

        public PlayerProfile Profile { get; private set; }

        public Transform Scaler { get; private set; }
        public Transform Hips { get; private set; }
        public Transform Spine { get; private set; }
        public Transform Head { get; private set; }
        public Transform ArmL { get; private set; }
        public Transform ArmR { get; private set; }
        public Transform LegL { get; private set; }
        public Transform LegR { get; private set; }

        // Hvilestilling for leddene, så animationer altid kan regne ud fra den
        Transform[] joints;
        Vector3[] restPos;
        Quaternion[] restRot;
        Vector3[] blendPos;
        Quaternion[] blendRot;

        /// <summary>Bruges af Celebrations til at holde styr på den animation, der kører.</summary>
        internal Coroutine celebration;

        /// <summary>Laver en ny spiller-figur som barn af parent.</summary>
        public static PlayerFigure Build(Transform parent, PlayerProfile p)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            var fig = go.AddComponent<PlayerFigure>();
            fig.Apply(p);
            return fig;
        }

        /// <summary>Bygger figuren om, så den passer til profilen (kaldes igen, når noget ændres).</summary>
        public void Apply(PlayerProfile p)
        {
            if (p == null) p = new PlayerProfile();
            Celebrations.Stop(this);
            Profile = p;

            if (Scaler != null)
            {
                Scaler.gameObject.SetActive(false);
                Destroy(Scaler.gameObject);
            }

            Scaler = new GameObject("Scaler").transform;
            Scaler.SetParent(transform, false);
            Scaler.localScale = Vector3.one * p.HeightScale;

            Hips = Node("Hips", Scaler, new Vector3(0f, HipHeight, 0f));
            BuildLegs(p);
            Spine = Node("Spine", Hips, Vector3.zero);
            BuildTorso(p);
            BuildArms(p);
            Head = Node("Head", Spine, new Vector3(0f, TorsoH + 0.07f, 0f));
            BuildHead(p);

            joints = new[] { Hips, Spine, Head, ArmL, ArmR, LegL, LegR };
            restPos = new Vector3[joints.Length];
            restRot = new Quaternion[joints.Length];
            blendPos = new Vector3[joints.Length];
            blendRot = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                restPos[i] = joints[i].localPosition;
                restRot[i] = joints[i].localRotation;
            }
        }

        // ---------- Stillinger (bruges af animationer) ----------

        /// <summary>Sætter alle led tilbage i hvilestilling.</summary>
        public void ResetPose()
        {
            if (joints == null) return;
            for (int i = 0; i < joints.Length; i++)
            {
                joints[i].localPosition = restPos[i];
                joints[i].localRotation = restRot[i];
            }
        }

        /// <summary>Husker den nuværende stilling, så BlendToRest kan glide derfra tilbage til hvile.</summary>
        public void CapturePose()
        {
            if (joints == null) return;
            for (int i = 0; i < joints.Length; i++)
            {
                blendPos[i] = joints[i].localPosition;
                blendRot[i] = joints[i].localRotation;
            }
        }

        /// <summary>k = 0 er den huskede stilling, k = 1 er hvilestilling.</summary>
        public void BlendToRest(float k)
        {
            if (joints == null) return;
            k = Mathf.SmoothStep(0f, 1f, k);
            for (int i = 0; i < joints.Length; i++)
            {
                joints[i].localPosition = Vector3.Lerp(blendPos[i], restPos[i], k);
                joints[i].localRotation = Quaternion.Slerp(blendRot[i], restRot[i], k);
            }
        }

        /// <summary>Flytter og drejer hele kroppen (i forhold til hvilestilling). Grader: x = bøj frem, y = drej, z = vip.</summary>
        public void SetBody(Vector3 offset, Vector3 euler)
        {
            Hips.localPosition = restPos[0] + offset;
            Hips.localRotation = restRot[0] * Quaternion.Euler(euler);
        }

        /// <summary>Overkroppen. x positiv = bøj frem, negativ = læn bagover.</summary>
        public void SetSpine(Vector3 euler) => Spine.localRotation = restRot[1] * Quaternion.Euler(euler);

        /// <summary>Hovedet. x negativ = kig op.</summary>
        public void SetHead(Vector3 euler) => Head.localRotation = restRot[2] * Quaternion.Euler(euler);

        /// <summary>
        /// En arm. forward = grader fremad (90 = strakt frem, 180 = lige op),
        /// side = grader ud til siden (90 = vandret ud). Venstre og højre spejles automatisk.
        /// </summary>
        public void SetArm(bool right, float forward, float side)
        {
            float s = right ? 1f : -1f;
            var t = right ? ArmR : ArmL;
            t.localRotation = (right ? restRot[4] : restRot[3]) * Quaternion.Euler(-forward, 0f, s * side);
        }

        public void SetArms(float leftForward, float leftSide, float rightForward, float rightSide)
        {
            SetArm(false, leftForward, leftSide);
            SetArm(true, rightForward, rightSide);
        }

        /// <summary>Et ben. forward = grader fremad (negativ = bagud), side = grader ud til siden.</summary>
        public void SetLeg(bool right, float forward, float side)
        {
            float s = right ? 1f : -1f;
            var t = right ? LegR : LegL;
            t.localRotation = (right ? restRot[6] : restRot[5]) * Quaternion.Euler(-forward, 0f, s * side);
        }

        public void SetLegs(float leftForward, float rightForward)
        {
            SetLeg(false, leftForward, 0f);
            SetLeg(true, rightForward, 0f);
        }

        // ---------- Opbygning ----------

        void BuildLegs(PlayerProfile p)
        {
            // Shorts om hofterne
            Part(PrimitiveType.Cube, "Shorts", Hips, new Vector3(0f, -0.02f, 0f), new Vector3(TorsoW - 0.02f, 0.2f, TorsoD - 0.01f), p.ShortsColorValue);

            LegL = Node("LegL", Hips, new Vector3(-0.12f, 0f, 0f));
            LegR = Node("LegR", Hips, new Vector3(0.12f, 0f, 0f));
            foreach (var leg in new[] { LegL, LegR })
            {
                Part(PrimitiveType.Cube, "ShortsLeg", leg, new Vector3(0f, -0.14f, 0f), new Vector3(0.21f, 0.2f, 0.23f), p.ShortsColorValue);
                Part(PrimitiveType.Capsule, "Knee", leg, new Vector3(0f, -0.3f, 0f), new Vector3(0.14f, 0.13f, 0.14f), p.SkinColor);
                Part(PrimitiveType.Cylinder, "Sock", leg, new Vector3(0f, -0.56f, 0f), new Vector3(0.15f, 0.17f, 0.15f), p.SocksColorValue);
                Part(PrimitiveType.Cylinder, "SockTop", leg, new Vector3(0f, -0.4f, 0f), new Vector3(0.155f, 0.02f, 0.155f), p.ShirtSecondaryColor);
                Part(PrimitiveType.Cube, "Boot", leg, new Vector3(0f, -0.8f, 0.04f), new Vector3(0.16f, 0.1f, 0.28f), BootColor, 0.5f);
            }
        }

        void BuildTorso(PlayerProfile p)
        {
            Color primary = p.ShirtPrimaryColor;
            Color secondary = p.ShirtSecondaryColor;
            float cy = TorsoH / 2f + 0.03f;

            Part(PrimitiveType.Cube, "Shirt", Spine, new Vector3(0f, cy, 0f), new Vector3(TorsoW, TorsoH, TorsoD), primary);
            // Krave og hals
            Part(PrimitiveType.Cylinder, "Collar", Spine, new Vector3(0f, TorsoH + 0.035f, 0f), new Vector3(0.2f, 0.015f, 0.17f), secondary);
            Part(PrimitiveType.Cylinder, "Neck", Spine, new Vector3(0f, TorsoH + 0.07f, 0f), new Vector3(0.13f, 0.05f, 0.13f), p.SkinColor);

            // Mønster: tynde kasser, der er en anelse tykkere end trøjen, så de ses både foran og bagpå.
            float d = TorsoD + 0.006f;
            float h = TorsoH + 0.004f;
            switch (p.shirtPattern)
            {
                case 1: // lodrette striber
                    for (int i = -1; i <= 1; i++)
                        Part(PrimitiveType.Cube, "Stripe", Spine, new Vector3(i * 0.16f, cy, 0f), new Vector3(0.08f, h, d), secondary);
                    break;
                case 2: // tværstriber
                    for (int i = -1; i <= 1; i++)
                        Part(PrimitiveType.Cube, "Hoop", Spine, new Vector3(0f, cy + i * 0.17f, 0f), new Vector3(TorsoW + 0.006f, 0.085f, d), secondary);
                    break;
                case 3: // halvdele
                    Part(PrimitiveType.Cube, "Half", Spine, new Vector3(-TorsoW / 4f - 0.002f, cy, 0f), new Vector3(TorsoW / 2f + 0.002f, h, d), secondary);
                    break;
                case 4: // skråstribe
                {
                    var sash = Part(PrimitiveType.Cube, "Sash", Spine, new Vector3(0f, cy, 0f), new Vector3(0.12f, 0.62f, d), secondary);
                    sash.localRotation = Quaternion.Euler(0f, 0f, 42f);
                    break;
                }
                case 5: // brystbånd
                    Part(PrimitiveType.Cube, "Band", Spine, new Vector3(0f, cy + 0.08f, 0f), new Vector3(TorsoW + 0.006f, 0.13f, d), secondary);
                    break;
            }

            BuildNumber(p, primary, secondary, cy);
        }

        void BuildNumber(PlayerProfile p, Color primary, Color secondary, float cy)
        {
            // Nummeret skal kunne ses: er de to farver ens, bruges hvid eller sort.
            Color numberColor = secondary;
            if (ColorDistance(primary, secondary) < 0.2f)
                numberColor = Luminance(primary) > 0.5f ? new Color(0.1f, 0.1f, 0.12f) : Color.white;

            float back = -(TorsoD / 2f + 0.003f);
            // Med mønster får nummeret en ensfarvet plade bagved, som på rigtige trøjer.
            if (p.shirtPattern != 0)
                Part(PrimitiveType.Cube, "NumberPatch", Spine, new Vector3(0f, cy + 0.02f, back - 0.002f), new Vector3(0.3f, 0.27f, 0.004f), primary);

            var root = Node("Number", Spine, new Vector3(0f, cy + 0.02f, back - 0.006f));
            int n = Mathf.Clamp(p.shirtNumber, PlayerProfile.MinNumber, PlayerProfile.MaxNumber);
            if (n >= 10)
            {
                SevenSegmentDigit(root, n / 10, new Vector3(-0.065f, 0f, 0f), numberColor);
                SevenSegmentDigit(root, n % 10, new Vector3(0.065f, 0f, 0f), numberColor);
            }
            else
            {
                SevenSegmentDigit(root, n, Vector3.zero, numberColor);
            }
        }

        // Segmenter: a top, b øverst højre, c nederst højre, d bund, e nederst venstre, f øverst venstre, g midte
        static readonly bool[][] DigitSegments =
        {
            new[] { true, true, true, true, true, true, false },     // 0
            new[] { false, true, true, false, false, false, false }, // 1
            new[] { true, true, false, true, true, false, true },    // 2
            new[] { true, true, true, true, false, false, true },    // 3
            new[] { false, true, true, false, false, true, true },   // 4
            new[] { true, false, true, true, false, true, true },    // 5
            new[] { true, false, true, true, true, true, true },     // 6
            new[] { true, true, true, false, false, false, false },  // 7
            new[] { true, true, true, true, true, true, true },      // 8
            new[] { true, true, true, true, false, true, true },     // 9
        };

        /// <summary>Et ciffer bygget af små kasser (som på et digitalur). Ses bagfra, hvor +x er til højre.</summary>
        void SevenSegmentDigit(Transform parent, int digit, Vector3 center, Color color)
        {
            const float w = 0.095f, h = 0.19f, t = 0.026f, depth = 0.006f;
            var seg = DigitSegments[Mathf.Clamp(digit, 0, 9)];
            float hw = w / 2f, hh = h / 2f;
            var horiz = new Vector3(w, t, depth);
            var vert = new Vector3(t, hh + t / 2f, depth);
            if (seg[0]) Part(PrimitiveType.Cube, "SegA", parent, center + new Vector3(0f, hh, 0f), horiz, color);
            if (seg[1]) Part(PrimitiveType.Cube, "SegB", parent, center + new Vector3(hw, hh / 2f, 0f), vert, color);
            if (seg[2]) Part(PrimitiveType.Cube, "SegC", parent, center + new Vector3(hw, -hh / 2f, 0f), vert, color);
            if (seg[3]) Part(PrimitiveType.Cube, "SegD", parent, center + new Vector3(0f, -hh, 0f), horiz, color);
            if (seg[4]) Part(PrimitiveType.Cube, "SegE", parent, center + new Vector3(-hw, -hh / 2f, 0f), vert, color);
            if (seg[5]) Part(PrimitiveType.Cube, "SegF", parent, center + new Vector3(-hw, hh / 2f, 0f), vert, color);
            if (seg[6]) Part(PrimitiveType.Cube, "SegG", parent, center, horiz, color);
        }

        void BuildArms(PlayerProfile p)
        {
            Color primary = p.ShirtPrimaryColor;
            // Ærmerne får andenfarven ved halvdele-mønster på venstre side, ellers trøjens farve
            Color leftSleeve = p.shirtPattern == 3 ? p.ShirtSecondaryColor : primary;

            ArmL = Node("ArmL", Spine, new Vector3(-(TorsoW / 2f + 0.07f), TorsoH - 0.03f, 0f));
            ArmR = Node("ArmR", Spine, new Vector3(TorsoW / 2f + 0.07f, TorsoH - 0.03f, 0f));
            foreach (var arm in new[] { ArmL, ArmR })
            {
                Color sleeve = arm == ArmL ? leftSleeve : primary;
                Part(PrimitiveType.Cube, "Sleeve", arm, new Vector3(0f, -0.08f, 0f), new Vector3(0.14f, 0.2f, 0.15f), sleeve);
                Part(PrimitiveType.Cube, "Cuff", arm, new Vector3(0f, -0.175f, 0f), new Vector3(0.145f, 0.025f, 0.155f), p.ShirtSecondaryColor);
                Part(PrimitiveType.Capsule, "Forearm", arm, new Vector3(0f, -0.3f, 0f), new Vector3(0.11f, 0.15f, 0.11f), p.SkinColor);
                // Målmænd får store handsker
                if (p.IsGoalkeeper)
                    Part(PrimitiveType.Sphere, "Glove", arm, new Vector3(0f, -0.49f, 0f), new Vector3(0.17f, 0.17f, 0.12f), GloveColor);
                else
                    Part(PrimitiveType.Sphere, "Hand", arm, new Vector3(0f, -0.48f, 0f), Vector3.one * 0.12f, p.SkinColor);
            }
        }

        void BuildHead(PlayerProfile p)
        {
            float r = HeadRadius;
            Part(PrimitiveType.Sphere, "Face", Head, new Vector3(0f, r, 0f), Vector3.one * r * 2f, p.SkinColor);
            // Øjne, mund og ører
            for (int s = -1; s <= 1; s += 2)
            {
                Part(PrimitiveType.Sphere, "Eye", Head, new Vector3(s * 0.065f, r + 0.02f, 0.168f), new Vector3(0.05f, 0.06f, 0.04f), EyeColor, 0.7f);
                Part(PrimitiveType.Sphere, "Ear", Head, new Vector3(s * r, r, 0f), new Vector3(0.05f, 0.09f, 0.07f), p.SkinColor);
            }
            Part(PrimitiveType.Cube, "Mouth", Head, new Vector3(0f, r - 0.08f, 0.165f), new Vector3(0.07f, 0.016f, 0.02f), MouthColor);

            BuildHair(p, r);
        }

        void BuildHair(PlayerProfile p, float r)
        {
            Color c = p.HairColorValue;
            const float gloss = 0.35f;
            switch (p.hairStyle)
            {
                case 0: // kort
                    HairCap(c, r);
                    var fringe = Part(PrimitiveType.Cube, "Fringe", Head, new Vector3(0f, r + 0.13f, 0.12f), new Vector3(0.26f, 0.06f, 0.09f), c, gloss);
                    fringe.localRotation = Quaternion.Euler(-25f, 0f, 0f);
                    break;
                case 1: // pigget
                    HairCap(c, r);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (i - 3) * 0.32f;
                        var spike = Part(PrimitiveType.Cube, "Spike", Head,
                            new Vector3(Mathf.Sin(a) * 0.11f, r + 0.16f + Mathf.Cos(a) * 0.03f, (i % 2 == 0 ? 0.03f : -0.05f)),
                            new Vector3(0.06f, 0.13f, 0.06f), c, gloss);
                        spike.localRotation = Quaternion.Euler(i % 2 == 0 ? -15f : 15f, 0f, -a * Mathf.Rad2Deg * 0.7f);
                    }
                    break;
                case 2: // krøllet
                    Part(PrimitiveType.Sphere, "Curls", Head, new Vector3(0f, r + 0.07f, -0.05f), new Vector3(0.46f, 0.4f, 0.42f), c, 0.1f);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 2f / 8f;
                        Part(PrimitiveType.Sphere, "Curl", Head,
                            new Vector3(Mathf.Cos(a) * 0.19f, r + 0.13f + Mathf.Sin(a * 2f) * 0.02f, Mathf.Sin(a) * 0.16f - 0.06f),
                            Vector3.one * 0.13f, c, 0.1f);
                    }
                    break;
                case 3: // langt
                    HairCap(c, r);
                    Part(PrimitiveType.Cube, "LongHair", Head, new Vector3(0f, r - 0.04f, -0.12f), new Vector3(0.38f, 0.36f, 0.12f), c, gloss);
                    for (int s = -1; s <= 1; s += 2)
                        Part(PrimitiveType.Cube, "SideHair", Head, new Vector3(s * 0.17f, r - 0.02f, -0.03f), new Vector3(0.07f, 0.3f, 0.2f), c, gloss);
                    break;
                case 4: // hanekam
                    Part(PrimitiveType.Cube, "Mohawk", Head, new Vector3(0f, r * 2f + 0.02f, -0.02f), new Vector3(0.07f, 0.14f, 0.34f), c, gloss);
                    break;
                case 5: // knold
                    HairCap(c, r);
                    Part(PrimitiveType.Sphere, "Bun", Head, new Vector3(0f, r + 0.15f, -0.17f), Vector3.one * 0.15f, c, gloss);
                    break;
                // 6: skaldet - intet hår
            }
        }

        /// <summary>En hårhue over toppen og baghovedet, skubbet lidt bagud så panden og øjnene er fri.</summary>
        void HairCap(Color c, float r)
        {
            Part(PrimitiveType.Sphere, "HairCap", Head, new Vector3(0f, r + 0.06f, -0.04f), new Vector3(r * 2.1f, r * 1.6f, r * 2.15f), c, 0.35f);
        }

        // ---------- Hjælpere ----------

        static Transform Node(string name, Transform parent, Vector3 localPos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        static Transform Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 size, Color color, float smoothness = 0.3f)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col); // spillet bruger sin egen fysik
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localScale = size;
            Materials.Apply(go, color, smoothness);
            return t;
        }

        static float Luminance(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        static float ColorDistance(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
    }
}
