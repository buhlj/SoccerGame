using SoccerGame.Gameplay;
using UnityEngine;

namespace SoccerGame.Visuals
{
    /// <summary>
    /// Et mål med stolper og net. Nettet er én mesh, der bugter sig, når bolden rammer det.
    /// back = +1 betyder at nettet ligger bag målet i positiv z (vores mål), -1 i den anden ende.
    /// </summary>
    public class GoalNet : MonoBehaviour
    {
        const float Depth = 1.8f;
        const float Spacing = 0.25f;
        const float Strand = 0.018f;

        float goalLineZ;
        float back;
        Mesh mesh;
        Vector3[] rest;
        Vector3[] work;
        Vector2 hitPoint;
        float hitTime = -10f;
        bool animating;

        public static GoalNet Build(Transform parent, float goalLineZ, float back)
        {
            var go = new GameObject("Goal");
            go.transform.SetParent(parent, false);
            var net = go.AddComponent<GoalNet>();
            net.goalLineZ = goalLineZ;
            net.back = back;
            net.BuildPosts();
            net.BuildNet();
            return net;
        }

        void BuildPosts()
        {
            float d = Pitch.PostRadius * 2f;
            float postX = Pitch.GoalHalfWidth + Pitch.PostRadius;
            float h = Pitch.GoalHeight + d;
            for (int s = -1; s <= 1; s += 2)
            {
                var post = Primitive(PrimitiveType.Cylinder, "Post");
                post.localScale = new Vector3(d, h / 2f, d);
                post.position = new Vector3(s * postX, h / 2f, goalLineZ);
            }
            var bar = Primitive(PrimitiveType.Cylinder, "Crossbar");
            bar.localScale = new Vector3(d, postX + Pitch.PostRadius, d);
            bar.rotation = Quaternion.Euler(0f, 0f, 90f);
            bar.position = new Vector3(0f, Pitch.GoalHeight + Pitch.PostRadius, goalLineZ);

            // Bagstænger, som holder nettet
            var frame = new BoxBatch();
            float zBack = goalLineZ + back * Depth;
            frame.Add(new Vector3(0f, 0.03f, zBack), new Vector3(postX * 2f, 0.05f, 0.05f));
            for (int s = -1; s <= 1; s += 2)
            {
                frame.AddSegment(new Vector3(s * postX, 0.03f, goalLineZ), new Vector3(s * postX, 0.03f, zBack), 0.05f, 0.05f);
                frame.AddSegment(new Vector3(s * postX, Pitch.GoalHeight, goalLineZ), new Vector3(s * postX, 0.03f, zBack), 0.05f, 0.05f);
            }
            frame.Build("NetFrame", transform, Materials.Get(new Color(0.85f, 0.85f, 0.85f)));
        }

        void BuildNet()
        {
            var b = new BoxBatch();
            float w = Pitch.GoalHalfWidth;
            float H = Pitch.GoalHeight;
            float zBack = goalLineZ + back * Depth;
            // Taget hælder: forrest i højde H, bagerst i højde 0,8 H
            float hBack = H * 0.8f;

            // Bagnet
            for (float x = -w; x <= w + 0.001f; x += Spacing)
                b.AddSegment(new Vector3(x, 0f, zBack), new Vector3(x, hBack, zBack), Strand, Strand);
            for (float y = 0f; y <= hBack + 0.001f; y += Spacing)
                b.AddSegment(new Vector3(-w, y, zBack), new Vector3(w, y, zBack), Strand, Strand);

            // Tag
            for (float x = -w; x <= w + 0.001f; x += Spacing)
                b.AddSegment(new Vector3(x, H, goalLineZ), new Vector3(x, hBack, zBack), Strand, Strand);
            for (float t = 0f; t <= 1.001f; t += Spacing / Depth)
            {
                float z = Mathf.Lerp(goalLineZ, zBack, t);
                float y = Mathf.Lerp(H, hBack, t);
                b.AddSegment(new Vector3(-w, y, z), new Vector3(w, y, z), Strand, Strand);
            }

            // Sider
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * w;
                for (float t = 0f; t <= 1.001f; t += Spacing / Depth)
                {
                    float z = Mathf.Lerp(goalLineZ, zBack, t);
                    float top = Mathf.Lerp(H, hBack, t);
                    b.AddSegment(new Vector3(x, 0f, z), new Vector3(x, top, z), Strand, Strand);
                }
                for (float y = 0f; y <= H + 0.001f; y += Spacing)
                {
                    // Vandrette tråde stopper der, hvor taget skærer
                    float frac = y <= hBack ? 1f : Mathf.InverseLerp(H, hBack, y);
                    b.AddSegment(new Vector3(x, y, goalLineZ), new Vector3(x, y, Mathf.Lerp(goalLineZ, zBack, frac)), Strand, Strand);
                }
            }

            var go = b.Build("Net", transform, Materials.Get(new Color(0.95f, 0.95f, 0.95f)), false);
            mesh = go.GetComponent<MeshFilter>().sharedMesh;
            mesh.MarkDynamic();
            rest = mesh.vertices;
            work = new Vector3[rest.Length];
        }

        /// <summary>Kald når bolden går i nettet. point er hvor bolden krydsede mållinjen.</summary>
        public void Hit(Vector3 point)
        {
            hitPoint = new Vector2(point.x, point.y);
            hitTime = Time.time;
            animating = true;
        }

        void Update()
        {
            if (mesh == null || !animating) return;
            float t = Time.time - hitTime;
            if (t > 1.6f)
            {
                mesh.vertices = rest;
                animating = false;
                return;
            }

            // Dæmpet svingning: nettet bules bagud og svinger tilbage
            float amp = 0.55f * Mathf.Exp(-3.2f * t) * Mathf.Cos(11f * t);
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 v = rest[i];
                float behind = Mathf.Clamp01(back * (v.z - goalLineZ) / Depth);
                float dx = v.x - hitPoint.x, dy = v.y - hitPoint.y;
                float falloff = Mathf.Exp(-(dx * dx + dy * dy) / 1.2f);
                v.z += back * amp * falloff * (0.3f + 0.7f * behind);
                work[i] = v;
            }
            mesh.vertices = work;
            mesh.RecalculateBounds();
        }

        Transform Primitive(PrimitiveType type, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            Materials.Apply(go, Color.white, 0.6f);
            return go.transform;
        }
    }
}
