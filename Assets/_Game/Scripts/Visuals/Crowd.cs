using System.Collections.Generic;
using UnityEngine;

namespace SoccerGame.Visuals
{
    /// <summary>
    /// Publikum er samlet i grupper (én mesh pr. gruppe). Grupperne vipper lidt hele tiden
    /// og hopper, når der bliver jublet.
    /// </summary>
    public class Crowd : MonoBehaviour
    {
        struct Group
        {
            public Transform Transform;
            public float Phase;
            public float Speed;
        }

        readonly List<Group> groups = new List<Group>();
        float cheerUntil;

        public void AddGroup(Transform t)
        {
            groups.Add(new Group { Transform = t, Phase = Random.value * 10f, Speed = Random.Range(7f, 10f) });
        }

        public void Cheer(float seconds = 3f)
        {
            cheerUntil = Time.time + seconds;
        }

        void Update()
        {
            float now = Time.time;
            float cheer = Mathf.Clamp01((cheerUntil - now) / 0.6f); // bløder ud til sidst
            foreach (var g in groups)
            {
                float idle = 0.015f * Mathf.Max(0f, Mathf.Sin(now * 1.7f + g.Phase));
                float jump = 0.28f * Mathf.Abs(Mathf.Sin(now * g.Speed + g.Phase));
                var p = g.Transform.localPosition;
                p.y = Mathf.Lerp(idle, jump, cheer);
                g.Transform.localPosition = p;
            }
        }
    }
}
