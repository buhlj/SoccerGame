using System;
using SoccerGame.Gameplay;
using UnityEngine;

namespace SoccerGame.Match
{
    /// <summary>
    /// Din egen spillers evner, hver fra 0 (helt ny) til 1 (verdensklasse). Karrieren hæver dem med træning og gode kampe.
    /// Ved 0,5 bruges tallene fra Inspector uændret.
    /// </summary>
    [Serializable]
    public class PlayerSkills
    {
        [Range(0f, 1f)] public float shooting = 0.5f;
        [Range(0f, 1f)] public float passing = 0.5f;
        [Range(0f, 1f)] public float pace = 0.5f;
        [Range(0f, 1f)] public float goalkeeping = 0.5f;

        public PlayerSkills Clone() => (PlayerSkills)MemberwiseClone();

        /// <summary>Skud: mere kraft og mindre spredning. Målmand: hurtigere og længere rækkevidde.</summary>
        public void ApplyTo(ShotTuning t)
        {
            t.spreadAtFullPower *= Mathf.Lerp(1.8f, 0.35f, shooting);
            t.maxBallSpeed *= Mathf.Lerp(0.9f, 1.1f, shooting);
            t.playerKeeperSpeed *= Mathf.Lerp(0.85f, 1.15f, goalkeeping);
            t.playerKeeperReach *= Mathf.Lerp(0.85f, 1.15f, goalkeeping);
        }

        /// <summary>Afleveringer: mindre afvigelse og mere fart. Fart: hurtigere løb, også med bolden.</summary>
        public void ApplyTo(AttackTuning t)
        {
            t.passErrorDegrees *= Mathf.Lerp(2f, 0.2f, passing);
            t.maxPassSpeed *= Mathf.Lerp(0.9f, 1.1f, passing);
            t.runSpeed *= Mathf.Lerp(0.9f, 1.1f, pace);
            t.dribbleSpeed *= Mathf.Lerp(0.9f, 1.1f, pace);
        }
    }
}
