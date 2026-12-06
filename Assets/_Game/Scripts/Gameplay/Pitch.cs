using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>Banens mål i meter. Bolden ligger i (0, 0, 0), og målet står ved z = GoalZ.</summary>
    public static class Pitch
    {
        public const float GoalZ = 11f;            // straffesparkspletten er 11 m fra mål
        public const float GoalHalfWidth = 3.66f;  // målet er 7,32 m bredt
        public const float GoalHeight = 2.44f;
        public const float PostRadius = 0.06f;
        public const float KeeperZ = GoalZ - 0.35f;
        public const float Gravity = 9.81f;

        public static bool IsInsideGoal(Vector3 p, float ballRadius)
        {
            return Mathf.Abs(p.x) < GoalHalfWidth - ballRadius * 0.5f
                && p.y < GoalHeight - ballRadius * 0.5f
                && p.y > 0f;
        }
    }
}
