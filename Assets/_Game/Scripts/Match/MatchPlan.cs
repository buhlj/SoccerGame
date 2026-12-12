using System.Collections.Generic;

namespace SoccerGame.Match
{
    /// <summary>Den position, man har valgt til sin spiller i karrieren.</summary>
    public enum PlayerPosition { Forward, Midfielder, Defender, Goalkeeper }

    /// <summary>De slags øjeblikke, en kamp kan bestå af.</summary>
    public enum HighlightKind
    {
        /// <summary>Angriber: bolden lige uden for feltet. Spil dig fri og skyd.</summary>
        AttackChance,
        /// <summary>Midtbane: bolden på midtbanen. Find medspillerne og byg et angreb op.</summary>
        BuildUp,
        /// <summary>Forsvar: stop en angriber med en tackling (kommer senere, med gule og røde kort).</summary>
        Tackle,
        /// <summary>Målmand: en angriber er brudt igennem. Red skuddet.</summary>
        KeeperSave,
    }

    /// <summary>Ét højdepunkt i kampen, og hvad der skete i kampen inden (mål, man ikke selv spillede).</summary>
    public sealed class HighlightSpec
    {
        public HighlightKind Kind;
        public int Minute;
        public int OffscreenOurGoals;
        public int OffscreenTheirGoals;
    }

    /// <summary>
    /// Planlægger en kamp: fire højdepunkter fordelt over 90 minutter, valgt efter spillerens position.
    /// Ren C# uden Unity, så den kan testes for sig selv.
    /// </summary>
    public static class MatchPlan
    {
        public const int HighlightsPerMatch = 4;

        static readonly int[,] Windows = { { 6, 24 }, { 28, 44 }, { 50, 68 }, { 72, 89 } };

        public static bool IsPlayable(PlayerPosition position) => position != PlayerPosition.Defender;

        public static List<HighlightSpec> Create(PlayerPosition position, int seed)
        {
            var rng = new System.Random(seed);
            var list = new List<HighlightSpec>();
            for (int i = 0; i < HighlightsPerMatch; i++)
            {
                list.Add(new HighlightSpec
                {
                    Kind = KindFor(position, i),
                    Minute = rng.Next(Windows[i, 0], Windows[i, 1] + 1),
                    // Resten af kampen spilles "uden for skærmen": nogle gange scorer et af holdene imens.
                    OffscreenOurGoals = rng.NextDouble() < 0.15 ? 1 : 0,
                    OffscreenTheirGoals = rng.NextDouble() < 0.22 ? 1 : 0,
                });
            }
            return list;
        }

        public static HighlightKind KindFor(PlayerPosition position, int index)
        {
            switch (position)
            {
                case PlayerPosition.Forward: return HighlightKind.AttackChance;
                // Midtbanespilleren bygger mest op, men kommer også selv til chancer.
                case PlayerPosition.Midfielder: return index % 2 == 0 ? HighlightKind.BuildUp : HighlightKind.AttackChance;
                case PlayerPosition.Defender: return HighlightKind.Tackle;
                default: return HighlightKind.KeeperSave;
            }
        }

        /// <summary>Karakter for kampen (som i avisen): 6 er middel, 10 er perfekt.</summary>
        public static float Rating(int successes, int neutrals, int fails)
        {
            float r = 6f + successes * 1.0f + neutrals * 0.2f - fails * 0.4f;
            if (r < 3f) r = 3f;
            if (r > 10f) r = 10f;
            return r;
        }
    }
}
