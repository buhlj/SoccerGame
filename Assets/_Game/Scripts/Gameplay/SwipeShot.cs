using System.Collections.Generic;
using UnityEngine;

namespace SoccerGame.Gameplay
{
    public struct ShotParams
    {
        public Vector3 Velocity;
        public float SideAcceleration;
        public Vector3 Aim;
        public float Power01;
    }

    /// <summary>
    /// Laver et swipe om til et skud:
    /// - Der hvor swipet slutter på skærmen = det sted i målet, man sigter efter.
    /// - Swipets hastighed = kraft.
    /// - Bue i swipet = skru (bolden starter ud til siden og drejer ind mod sigtet).
    /// </summary>
    public static class SwipeShot
    {
        /// <summary>Punktet på målets flade, som et skærmpunkt peger på.</summary>
        public static bool ScreenToGoalPlane(Camera cam, Vector2 screenPoint, float planeZ, out Vector3 point)
        {
            Ray ray = cam.ScreenPointToRay(screenPoint);
            point = default;
            if (Mathf.Abs(ray.direction.z) < 0.01f) return false;
            float t = (planeZ - ray.origin.z) / ray.direction.z;
            if (t <= 0f) return false;
            point = ray.origin + ray.direction * t;
            return true;
        }

        public static Vector3 ClampAim(Vector3 aim)
        {
            aim.x = Mathf.Clamp(aim.x, -7f, 7f);
            aim.y = Mathf.Clamp(aim.y, BallFlight.Radius, 4.5f);
            aim.z = Pitch.GoalZ;
            return aim;
        }

        public static bool TryCompute(IReadOnlyList<Vector2> path, float duration, Camera cam, Vector3 ballPos,
                                      ShotTuning tuning, out ShotParams shot)
        {
            shot = default;
            if (path.Count < 2) return false;

            Vector2 start = path[0];
            Vector2 end = path[path.Count - 1];
            Vector2 delta = end - start;
            float screenH = Screen.height;
            if (delta.y / screenH < tuning.minSwipeUp) return false;

            if (!ScreenToGoalPlane(cam, end, Pitch.GoalZ, out Vector3 aim)) return false;
            aim = ClampAim(aim);

            // Kraft fra swipe-hastighed
            float length = delta.magnitude;
            float speedNorm = length / screenH / Mathf.Max(duration, 0.05f);
            float power01 = Mathf.InverseLerp(tuning.slowSwipe, tuning.fastSwipe, speedNorm);
            float speed = Mathf.Lerp(tuning.minBallSpeed, tuning.maxBallSpeed, power01);

            // Hårde skud er lidt mindre præcise
            Vector2 spread = Random.insideUnitCircle * tuning.spreadAtFullPower * power01 * power01;
            aim += new Vector3(spread.x, spread.y, 0f);
            aim = ClampAim(aim);

            // Skru fra swipets bue: find det punkt, der ligger længst fra den lige linje
            Vector2 dir = delta / length;
            Vector2 right = new Vector2(dir.y, -dir.x);
            float bulge = 0f;
            for (int i = 1; i < path.Count - 1; i++)
            {
                float d = Vector2.Dot(path[i] - start, right);
                if (Mathf.Abs(d) > Mathf.Abs(bulge)) bulge = d;
            }
            float curve01 = Mathf.Clamp(bulge / length * tuning.curveSensitivity, -1f, 1f);
            // Buer swipet ud til højre, starter bolden til højre og drejer mod venstre (og omvendt).
            float side = -curve01 * tuning.maxCurve;

            // Regn starthastigheden ud, så bolden rammer sigtet trods tyngdekraft og skru
            float distance = Vector3.Distance(ballPos, aim);
            float t = distance / speed;
            Vector3 v;
            v.z = (aim.z - ballPos.z) / t;
            v.x = (aim.x - ballPos.x - 0.5f * side * t * t) / t;
            v.y = (aim.y - ballPos.y + 0.5f * Pitch.Gravity * t * t) / t;

            shot = new ShotParams { Velocity = v, SideAcceleration = side, Aim = aim, Power01 = power01 };
            return true;
        }

        /// <summary>Hvor bolden ville krydse en linje, hvis den fløj lige (uden skru). Bruges af computer-keeperen.</summary>
        public static Vector2 PredictStraight(Vector3 from, Vector3 velocity, float planeZ)
        {
            float t = (planeZ - from.z) / Mathf.Max(velocity.z, 0.01f);
            float x = from.x + velocity.x * t;
            float y = from.y + velocity.y * t - 0.5f * Pitch.Gravity * t * t;
            return new Vector2(x, Mathf.Max(y, BallFlight.Radius));
        }
    }
}
