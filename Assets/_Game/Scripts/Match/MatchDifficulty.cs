using SoccerGame.Gameplay;
using UnityEngine;

namespace SoccerGame.Match
{
    /// <summary>
    /// Sværhedsgrad fra 0 (ungdomsklub) til 1 (landsholdet). Karrieren sætter den ud fra det niveau, man spiller på.
    /// Ved 0,5 bruges tallene fra Inspector uændret. Lavere gør modstanderne langsommere og keeperen dårligere,
    /// højere gør dem hurtigere, skarpere og giver mindre tid.
    /// </summary>
    public static class MatchDifficulty
    {
        public static AttackTuning Apply(AttackTuning baseTuning, float level)
        {
            var t = baseTuning.Clone();
            float k = Mathf.Clamp01(level);
            t.presserSpeed *= Mathf.Lerp(0.85f, 1.15f, k);
            t.markerSpeed *= Mathf.Lerp(0.85f, 1.15f, k);
            t.tackleRange *= Mathf.Lerp(0.85f, 1.15f, k);
            t.interceptRange *= Mathf.Lerp(0.75f, 1.25f, k);
            t.timeLimit *= Mathf.Lerp(1.25f, 0.75f, k);
            // Medspillerne bliver også bedre på højere niveau, men ikke så meget som modstanderne.
            t.mateSpeed *= Mathf.Lerp(0.95f, 1.05f, k);
            return t;
        }

        public static ShotTuning Apply(ShotTuning baseTuning, float level)
        {
            var t = baseTuning.Clone();
            float k = Mathf.Clamp01(level);
            // Modstandernes keeper, når du skyder
            t.aiKeeperReaction *= Mathf.Lerp(1.5f, 0.6f, k);
            t.aiKeeperSpeed *= Mathf.Lerp(0.8f, 1.2f, k);
            t.aiKeeperReach *= Mathf.Lerp(0.85f, 1.15f, k);
            // Modstandernes angribere, når du står på mål
            t.aiShotMinSpeed *= Mathf.Lerp(0.88f, 1.12f, k);
            t.aiShotMaxSpeed *= Mathf.Lerp(0.88f, 1.12f, k);
            t.aiShotMissChance *= Mathf.Lerp(1.6f, 0.5f, k);
            return t;
        }
    }
}
