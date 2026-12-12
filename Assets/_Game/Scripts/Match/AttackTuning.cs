using System;
using UnityEngine;

namespace SoccerGame.Match
{
    /// <summary>
    /// Tallene, der styrer hvordan angrebs-højdepunkterne føles. Kan justeres i Inspector, mens spillet kører
    /// (vælg MatchSession i Hierarchy). Hastigheder er i meter pr. sekund.
    /// </summary>
    [Serializable]
    public class AttackTuning
    {
        [Header("Dig")]
        public float runSpeed = 6.8f;
        [Tooltip("Man løber lidt langsommere, når man har bolden.")]
        public float dribbleSpeed = 5.8f;

        [Header("Medspillere")]
        public float mateSpeed = 6.0f;
        [Tooltip("Hvor længe en medspiller holder bolden, før han spiller den tilbage til dig.")]
        public float mateHoldTime = 0.6f;
        [Tooltip("Medspilleren skyder selv, hvis han er fri inde i feltet (så får du en assist).")]
        public bool matesShoot = true;

        [Header("Modstandere")]
        [Tooltip("Den forsvarer, der går ud mod bolden.")]
        public float presserSpeed = 5.2f;
        [Tooltip("Forsvarerne, der dækker dine medspillere.")]
        public float markerSpeed = 5.6f;
        [Tooltip("Så tæt (meter) skal en forsvarer være for at tage bolden.")]
        public float tackleRange = 0.8f;
        [Tooltip("Så tæt (meter) skal en forsvarer være på en aflevering for at opsnappe den.")]
        public float interceptRange = 0.8f;

        [Header("Bold")]
        public float minPassSpeed = 11f;
        public float maxPassSpeed = 21f;
        [Tooltip("Hvor mange grader dine afleveringer kan ramme skævt (bliver mindre, når evnen 'passing' stiger).")]
        public float passErrorDegrees = 4f;
        [Tooltip("Hvor hurtigt en rullende bold bremser (m/s²).")]
        public float rollFriction = 5f;
        [Tooltip("Længste afstand til mål (meter), hvor et swipe mod målet bliver til et skud.")]
        public float maxShotDistance = 32f;
        [Tooltip("Hvor tæt (i skærmhøjder) swipet skal ende på en medspiller for at blive en aflevering til ham.")]
        public float passSnap = 0.13f;

        [Header("Tid")]
        [Tooltip("Sekunder, man har til at skabe en chance.")]
        public float timeLimit = 20f;

        public AttackTuning Clone() => (AttackTuning)MemberwiseClone();
    }
}
