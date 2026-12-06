using System;
using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>
    /// Bolden flyver efter vores egen enkle fysik (tyngdekraft + skru som sidelæns kraft),
    /// så samme swipe altid giver samme skud. Ingen Rigidbody.
    /// </summary>
    public class BallFlight : MonoBehaviour
    {
        public const float Radius = 0.11f;

        public Vector3 Velocity { get; private set; }
        public bool InFlight { get; private set; }

        /// <summary>Spørges når bolden når keeperens linje. Returner true hvis keeperen tager den.</summary>
        public Func<Vector3, bool> KeeperCheck;
        public event Action<Vector3> Saved;
        public event Action<Vector3> CrossedGoalLine;
        public event Action HitWoodwork;

        float sideAccel;
        bool passedKeeper, crossedGoal, hitWood, caughtInNet;

        public void Launch(Vector3 velocity, float sideAcceleration)
        {
            Velocity = velocity;
            sideAccel = sideAcceleration;
            InFlight = true;
            passedKeeper = crossedGoal = hitWood = caughtInNet = false;
        }

        public void ResetTo(Vector3 position)
        {
            transform.position = position;
            transform.rotation = Quaternion.identity;
            Velocity = Vector3.zero;
            InFlight = false;
        }

        void Update()
        {
            if (!InFlight) return;
            float dt = Time.deltaTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.004f));
            float h = dt / steps;
            for (int i = 0; i < steps && InFlight; i++) Step(h);

            // Lad bolden rotere, så den ser ud til at spinne.
            if (Velocity.sqrMagnitude > 0.01f)
            {
                Vector3 axis = Vector3.Cross(Vector3.up, Velocity).normalized + Vector3.up * sideAccel * 0.05f;
                transform.Rotate(axis, Velocity.magnitude / Radius * Mathf.Rad2Deg * dt, Space.World);
            }
        }

        void Step(float h)
        {
            Vector3 prev = transform.position;
            Vector3 v = Velocity + new Vector3(sideAccel, -Pitch.Gravity, 0f) * h;
            Vector3 p = prev + v * h;

            // Keeperen
            if (!passedKeeper && prev.z < Pitch.KeeperZ && p.z >= Pitch.KeeperZ)
            {
                passedKeeper = true;
                Vector3 at = Vector3.Lerp(prev, p, (Pitch.KeeperZ - prev.z) / (p.z - prev.z));
                if (KeeperCheck != null && KeeperCheck(at))
                {
                    // Bolden prelles ud igen.
                    v = new Vector3(v.x * 0.3f + UnityEngine.Random.Range(-2f, 2f), Mathf.Abs(v.y) * 0.3f + 2f, -Mathf.Abs(v.z) * 0.3f);
                    sideAccel = 0f;
                    p = at;
                    crossedGoal = true; // den kan ikke længere gå i mål
                    Saved?.Invoke(at);
                }
            }

            // Stolper og overligger
            if (!hitWood && !crossedGoal && HitsWoodwork(p))
            {
                hitWood = true;
                v = new Vector3(v.x * 0.5f, v.y * 0.5f, -Mathf.Abs(v.z) * 0.45f);
                sideAccel = 0f;
                p = prev;
                crossedGoal = true;
                HitWoodwork?.Invoke();
            }

            // Mållinjen
            if (!crossedGoal && prev.z < Pitch.GoalZ && p.z >= Pitch.GoalZ)
            {
                crossedGoal = true;
                Vector3 at = Vector3.Lerp(prev, p, (Pitch.GoalZ - prev.z) / (p.z - prev.z));
                caughtInNet = Pitch.IsInsideGoal(at, Radius);
                CrossedGoalLine?.Invoke(at);
            }

            // Nettet stopper bolden
            if (caughtInNet && p.z > Pitch.GoalZ + 1.6f)
            {
                p.z = Pitch.GoalZ + 1.6f;
                v = new Vector3(v.x * 0.2f, v.y * 0.2f, -0.3f);
                sideAccel = 0f;
            }

            // Jorden
            if (p.y < Radius)
            {
                p.y = Radius;
                if (v.y < 0f) v.y = -v.y * 0.45f;
                v.x *= 0.85f;
                v.z *= 0.85f;
                if (v.y < 0.4f) v.y = 0f;
                sideAccel *= 0.7f; // skruen dør ud, når bolden ruller
            }

            Velocity = v;
            transform.position = p;

            if (v.sqrMagnitude < 0.04f && p.y <= Radius + 0.001f) InFlight = false;
        }

        static bool HitsWoodwork(Vector3 p)
        {
            if (Mathf.Abs(p.z - Pitch.GoalZ) > Radius + Pitch.PostRadius) return false;
            float postX = Pitch.GoalHalfWidth + Pitch.PostRadius;
            float barY = Pitch.GoalHeight + Pitch.PostRadius;
            float touch = Radius + Pitch.PostRadius;

            bool post = Mathf.Abs(Mathf.Abs(p.x) - postX) < touch && p.y < barY + touch;
            bool bar = Mathf.Abs(p.y - barY) < touch && Mathf.Abs(p.x) < postX + touch;
            return post || bar;
        }
    }
}
