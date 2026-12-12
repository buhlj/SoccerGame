using System;
using UnityEngine;

namespace SoccerGame.Gameplay
{
    /// <summary>
    /// Alle tal, der styrer hvordan skud og redninger føles. Kan justeres i Inspector mens spillet kører.
    /// </summary>
    [Serializable]
    public class ShotTuning
    {
        [Header("Swipe")]
        [Tooltip("Mindste swipe opad, målt i skærmhøjder.")]
        public float minSwipeUp = 0.06f;
        [Tooltip("Swipe-hastighed (skærmhøjder pr. sekund), der giver mindste kraft.")]
        public float slowSwipe = 0.8f;
        [Tooltip("Swipe-hastighed (skærmhøjder pr. sekund), der giver fuld kraft.")]
        public float fastSwipe = 4f;

        [Header("Skud")]
        public float minBallSpeed = 15f;
        public float maxBallSpeed = 30f;
        [Tooltip("Hvor meget sigtet spreder ved fuld kraft (meter). Hårde skud er sværere at placere.")]
        public float spreadAtFullPower = 0.6f;
        [Tooltip("Hvor følsom skruen er for bue i swipet.")]
        public float curveSensitivity = 4f;
        [Tooltip("Største sidelæns acceleration fra skru (m/s²).")]
        public float maxCurve = 10f;

        [Header("Computer-keeper (når du skyder)")]
        public float aiKeeperReaction = 0.18f;
        public float aiKeeperSpeed = 5.5f;
        public float aiKeeperReach = 0.7f;

        [Header("Din keeper (når du redder)")]
        public float playerKeeperSpeed = 7.5f;
        public float playerKeeperReach = 0.8f;

        [Header("Computer-skytte (når du redder)")]
        public float aiShotMinSpeed = 17f;
        public float aiShotMaxSpeed = 23f;
        [Range(0f, 1f)] public float aiShotMissChance = 0.12f;
        public float aiRunUpTime = 1.1f;

        public ShotTuning Clone() => (ShotTuning)MemberwiseClone();
    }
}
