using System.Collections.Generic;
using UnityEngine;

namespace SoccerGame.Visuals
{
    /// <summary>
    /// Deler materialer pr. farve, så mange ting med samme farve tegnes billigt.
    /// Bygger på projektets standardmateriale (URP Lit), så vi ikke skal finde shadere ved navn.
    /// </summary>
    public static class Materials
    {
        static Material baseMaterial;
        static Mesh cubeMesh;
        static readonly Dictionary<(Color, float), Material> cache = new Dictionary<(Color, float), Material>();

        public static Mesh Cube { get { EnsureBase(); return cubeMesh; } }

        public static Material Get(Color color, float smoothness = 0.2f)
        {
            EnsureBase();
            if (cache.TryGetValue((color, smoothness), out var m)) return m;
            m = new Material(baseMaterial) { color = color, enableInstancing = true };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            cache[(color, smoothness)] = m;
            return m;
        }

        /// <summary>Et selvlysende materiale (fx lysmaster). Gløder med bloom.</summary>
        public static Material GetGlowing(Color color, float intensity)
        {
            var m = new Material(Get(color));
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", color * intensity);
            return m;
        }

        public static void Apply(GameObject go, Color color, float smoothness = 0.2f)
        {
            go.GetComponent<Renderer>().sharedMaterial = Get(color, smoothness);
        }

        static void EnsureBase()
        {
            if (baseMaterial != null) return;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMaterial = tmp.GetComponent<Renderer>().sharedMaterial;
            cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(tmp);
        }
    }

    /// <summary>
    /// Samler mange kasser til én mesh (ét objekt), så fx alle linjer eller hele nettet koster ét kald at tegne.
    /// </summary>
    public class BoxBatch
    {
        readonly List<CombineInstance> parts = new List<CombineInstance>();

        public int Count => parts.Count;

        public void Add(Vector3 center, Vector3 size, Quaternion rotation)
        {
            parts.Add(new CombineInstance { mesh = Materials.Cube, transform = Matrix4x4.TRS(center, rotation, size) });
        }

        public void Add(Vector3 center, Vector3 size) => Add(center, size, Quaternion.identity);

        /// <summary>En flad stribe fra a til b (fx en kridtlinje).</summary>
        public void AddSegment(Vector3 a, Vector3 b, float width, float height)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Add((a + b) * 0.5f, new Vector3(width, height, d.magnitude), Quaternion.LookRotation(d));
        }

        public GameObject Build(string name, Transform parent, Material material, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (parts.Count == 0) return go;

            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
