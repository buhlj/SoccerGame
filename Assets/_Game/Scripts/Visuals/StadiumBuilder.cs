using System.Collections.Generic;
using UnityEngine;

namespace SoccerGame.Visuals
{
    /// <summary>
    /// Et fiktivt stadion: fire tribuner med publikum, hjørner, tag, reklamebander og lysmaster.
    /// Alt er simple kasser samlet i få meshes, så det kører godt på telefoner.
    /// </summary>
    public static class StadiumBuilder
    {
        const int Rows = 10;
        const float RowDepth = 0.9f;
        const float RowStep = 0.55f;
        const float FirstRowHeight = 1.4f;
        const float SeatSpacing = 0.9f;
        const float StandGap = 8f; // afstand fra linjerne til tribunen

        static readonly Color Concrete = new Color(0.62f, 0.63f, 0.66f);
        static readonly Color SeatColor = new Color(0.16f, 0.3f, 0.62f);
        static readonly Color RoofColor = new Color(0.25f, 0.27f, 0.32f);
        static readonly Color MastColor = new Color(0.45f, 0.47f, 0.5f);

        static readonly Color HomeColor = new Color(0.15f, 0.35f, 0.85f);
        static readonly Color AwayColor = new Color(0.85f, 0.17f, 0.15f);
        static readonly Color[] Clothes =
        {
            new Color(0.15f, 0.35f, 0.85f), // hjemmeholdets blå
            new Color(0.95f, 0.95f, 0.95f),
            new Color(0.85f, 0.17f, 0.15f), // udeholdets rød
            new Color(0.95f, 0.8f, 0.15f),
            new Color(0.15f, 0.15f, 0.18f),
        };
        static readonly Color[] Skin = { new Color(0.96f, 0.8f, 0.66f), new Color(0.55f, 0.38f, 0.26f) };

        static readonly Color[] BoardColors =
        {
            new Color(0.1f, 0.25f, 0.6f), new Color(0.85f, 0.2f, 0.15f), new Color(0.1f, 0.5f, 0.3f),
            new Color(0.95f, 0.65f, 0.1f), new Color(0.35f, 0.15f, 0.55f), new Color(0.1f, 0.1f, 0.12f),
        };

        public static Crowd Build(Transform parent)
        {
            var root = new GameObject("Stadium").transform;
            root.SetParent(parent, false);
            var crowd = root.gameObject.AddComponent<Crowd>();

            float near = FieldBuilder.NearLine + StandGap;
            float far = FieldBuilder.FarLine - StandGap;
            float side = FieldBuilder.HalfWidth + StandGap;
            float centerZ = (near + far) / 2f;
            float sideLength = near - far;
            float endLength = side * 2f;

            var structure = new BoxBatch();
            var seats = new BoxBatch();
            var roofs = new BoxBatch();

            // (frontmidte, retning væk fra banen, længde, andel udefans)
            var stands = new List<(Vector3 front, Vector3 outDir, float length, bool awaySection)>
            {
                (new Vector3(0f, 0f, near), Vector3.forward, endLength, false),
                (new Vector3(0f, 0f, far), Vector3.back, endLength, true),
                (new Vector3(-side, 0f, centerZ), Vector3.left, sideLength, false),
                (new Vector3(side, 0f, centerZ), Vector3.right, sideLength, false),
            };

            for (int s = 0; s < stands.Count; s++)
            {
                var st = stands[s];
                BuildStand(structure, seats, roofs, st.front, st.outDir, st.length);
                BuildCrowd(root, crowd, s, st.front, st.outDir, st.length, st.awaySection);
            }

            // Hjørnetårne, så der ikke er huller mellem tribunerne
            float depth = Rows * RowDepth;
            float cornerH = FirstRowHeight + Rows * RowStep + 5f;
            foreach (float zc in new[] { near + depth / 2f, far - depth / 2f })
            foreach (float sx in new[] { -1f, 1f })
                structure.Add(new Vector3(sx * (side + depth / 2f), cornerH / 2f, zc), new Vector3(depth, cornerH, depth));

            structure.Build("Stands", root, Materials.Get(Concrete, 0.1f));
            seats.Build("Seats", root, Materials.Get(SeatColor, 0.3f), false);
            roofs.Build("Roofs", root, Materials.Get(RoofColor, 0.3f));

            BuildBoards(root);
            BuildFloodlights(root, near, far, side);
            return crowd;
        }

        static void BuildStand(BoxBatch structure, BoxBatch seats, BoxBatch roofs, Vector3 front, Vector3 outDir, float length)
        {
            var rot = Quaternion.LookRotation(outDir);
            for (int i = 0; i < Rows; i++)
            {
                float top = FirstRowHeight + i * RowStep;
                Vector3 c = front + outDir * (i * RowDepth + RowDepth / 2f);
                structure.Add(new Vector3(c.x, top / 2f, c.z), new Vector3(length, top, RowDepth), rot);
                // Sæderække (kun synlig der hvor der ikke sidder nogen)
                Vector3 sc = front + outDir * (i * RowDepth + RowDepth * 0.75f);
                seats.Add(new Vector3(sc.x, top + 0.2f, sc.z), new Vector3(length, 0.4f, 0.3f), rot);
            }

            float lastTop = FirstRowHeight + Rows * RowStep;
            float depth = Rows * RowDepth;
            // Bagvæg
            Vector3 wall = front + outDir * (depth + 0.3f);
            structure.Add(new Vector3(wall.x, (lastTop + 5f) / 2f, wall.z), new Vector3(length, lastTop + 5f, 0.6f), rot);
            // Tag, der rækker lidt ud over tilskuerne
            Vector3 roof = front + outDir * (depth / 2f + 0.3f);
            roofs.Add(new Vector3(roof.x, lastTop + 5f, roof.z), new Vector3(length, 0.4f, depth + 3f), rot);
        }

        static void BuildCrowd(Transform root, Crowd crowd, int standIndex, Vector3 front, Vector3 outDir, float length, bool awaySection)
        {
            Vector3 along = Vector3.Cross(Vector3.up, outDir).normalized;
            var rot = Quaternion.LookRotation(-outDir); // tilskuerne kigger mod banen
            int groupsPerStand = 2;

            // Én BoxBatch pr. (rækkegruppe, tøjfarve) og pr. (rækkegruppe, tøjfarve, hudfarve)
            var bodies = new BoxBatch[groupsPerStand, Clothes.Length];
            var heads = new BoxBatch[groupsPerStand, Clothes.Length, Skin.Length];
            for (int g = 0; g < groupsPerStand; g++)
            for (int c = 0; c < Clothes.Length; c++)
            {
                bodies[g, c] = new BoxBatch();
                for (int k = 0; k < Skin.Length; k++) heads[g, c, k] = new BoxBatch();
            }

            int seatsPerRow = Mathf.FloorToInt(length / SeatSpacing);
            for (int i = 0; i < Rows; i++)
            {
                float top = FirstRowHeight + i * RowStep;
                int g = i * groupsPerStand / Rows;
                for (int n = 0; n < seatsPerRow; n++)
                {
                    if (Random.value < 0.15f) continue; // nogle tomme pladser
                    float u = (n + 0.5f) / seatsPerRow - 0.5f;
                    Vector3 p = front + outDir * (i * RowDepth + RowDepth * 0.45f) + along * (u * length + Random.Range(-0.15f, 0.15f));

                    int c = PickClothes(awaySection && u < -0.15f);
                    float h = Random.Range(0.5f, 0.65f);
                    bodies[g, c].Add(new Vector3(p.x, top + h / 2f, p.z), new Vector3(0.44f, h, 0.3f), rot);
                    heads[g, c, Random.Range(0, Skin.Length)].Add(new Vector3(p.x, top + h + 0.13f, p.z), new Vector3(0.22f, 0.24f, 0.22f), rot);
                }
            }

            for (int g = 0; g < groupsPerStand; g++)
            for (int c = 0; c < Clothes.Length; c++)
            {
                if (bodies[g, c].Count == 0) continue;
                var group = new GameObject($"Crowd_{standIndex}_{g}_{c}").transform;
                group.SetParent(root, false);
                bodies[g, c].Build("Bodies", group, Materials.Get(Clothes[c], 0.15f), false);
                for (int k = 0; k < Skin.Length; k++)
                    if (heads[g, c, k].Count > 0) heads[g, c, k].Build("Heads", group, Materials.Get(Skin[k], 0.15f), false);
                crowd.AddGroup(group);
            }
        }

        static int PickClothes(bool awayFans)
        {
            float r = Random.value;
            if (awayFans) return r < 0.75f ? 2 : (r < 0.9f ? 1 : 4);
            if (r < 0.6f) return 0;
            if (r < 0.75f) return 1;
            if (r < 0.82f) return 2;
            return r < 0.91f ? 3 : 4;
        }

        static void BuildBoards(Transform root)
        {
            // Reklamebander med enkle "logoer" (figurer i stedet for tekst).
            // Rigtig tekst kommer senere, når vi tager TextMeshPro i brug.
            var parent = new GameObject("AdBoards").transform;
            parent.SetParent(root, false);
            const float boardW = 6f, boardH = 0.9f;

            var boards = new BoxBatch[BoardColors.Length];
            for (int i = 0; i < boards.Length; i++) boards[i] = new BoxBatch();
            var logos = new BoxBatch();
            int index = 0;

            float nearZ = FieldBuilder.NearLine + 5f; // lige bag kameraet i keeper-visning
            float farZ = FieldBuilder.FarLine - 4f;
            float sideX = FieldBuilder.HalfWidth + 4f;

            for (float x = -30f; x <= 30f; x += boardW)
            {
                Board(boards, logos, new Vector3(x, 0f, nearZ), 0f, boardW, boardH, index++);
                Board(boards, logos, new Vector3(x, 0f, farZ), 180f, boardW, boardH, index++);
            }
            for (float z = FieldBuilder.FarLine + 3f; z <= FieldBuilder.NearLine - 3f; z += boardW)
            {
                Board(boards, logos, new Vector3(sideX, 0f, z), 90f, boardW, boardH, index++);
                Board(boards, logos, new Vector3(-sideX, 0f, z), -90f, boardW, boardH, index++);
            }

            for (int i = 0; i < boards.Length; i++)
                boards[i].Build("Boards", parent, Materials.Get(BoardColors[i], 0.5f));
            logos.Build("BoardLogos", parent, Materials.Get(Color.white, 0.5f), false);
        }

        static void Board(BoxBatch[] boards, BoxBatch logos, Vector3 pos, float yaw, float w, float h, int index)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = pos + Vector3.up * h / 2f;
            Vector3 front = rot * Vector3.back * 0.06f; // siden der vender ind mod banen
            Vector3 right = rot * Vector3.right;

            boards[index % boards.Length].Add(center, new Vector3(w - 0.05f, h, 0.1f), rot);

            // Tre forskellige logo-former, så banderne ikke ser ens ud
            switch (index % 3)
            {
                case 0: // bred stribe
                    logos.Add(center + front, new Vector3(w * 0.7f, h * 0.22f, 0.02f), rot);
                    break;
                case 1: // firkant + stribe
                    logos.Add(center + front - right * (w * 0.3f), new Vector3(h * 0.55f, h * 0.55f, 0.02f), rot);
                    logos.Add(center + front + right * (w * 0.08f), new Vector3(w * 0.45f, h * 0.18f, 0.02f), rot);
                    break;
                default: // to striber
                    logos.Add(center + front + Vector3.up * h * 0.15f, new Vector3(w * 0.55f, h * 0.14f, 0.02f), rot);
                    logos.Add(center + front - Vector3.up * h * 0.15f, new Vector3(w * 0.35f, h * 0.14f, 0.02f), rot);
                    break;
            }
        }

        static void BuildFloodlights(Transform root, float near, float far, float side)
        {
            var masts = new BoxBatch();
            var lamps = new List<(Vector3 pos, Quaternion rot)>();
            const float height = 32f;
            foreach (float z in new[] { near + 12f, far - 12f })
            foreach (float sx in new[] { -1f, 1f })
            {
                var basePos = new Vector3(sx * (side + 12f), 0f, z);
                masts.Add(basePos + Vector3.up * height / 2f, new Vector3(0.9f, height, 0.9f));
                var head = basePos + Vector3.up * (height + 1.5f);
                var toCenter = new Vector3(0f, 0f, FieldBuilder.CenterZ) - head;
                lamps.Add((head, Quaternion.LookRotation(toCenter)));
            }
            masts.Build("FloodlightMasts", root, Materials.Get(MastColor, 0.4f));

            var lampBatch = new BoxBatch();
            foreach (var l in lamps) lampBatch.Add(l.pos, new Vector3(7f, 3.5f, 0.6f), l.rot);
            lampBatch.Build("FloodlightLamps", root, Materials.GetGlowing(new Color(1f, 0.97f, 0.9f), 3f), false);
        }
    }
}
