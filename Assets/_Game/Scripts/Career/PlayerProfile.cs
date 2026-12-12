using System;
using UnityEngine;

namespace SoccerGame.Career
{
    /// <summary>
    /// Din egen spiller i karrieren: navn, position, udseende, trøje og jubelscene.
    /// Gemmes som JSON i PlayerPrefs. Farver gemmes som numre i paletterne herunder,
    /// så det er let at bladre igennem dem med pile-knapper.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        const string PrefKey = "career_player_profile";

        // ---------- Felter (gemmes) ----------

        public string name = "";

        /// <summary>
        /// 0 = angriber, 1 = midtbane, 2 = forsvar, 3 = målmand.
        /// Samme rækkefølge som SoccerGame.Match.PlayerPosition (på en anden gren),
        /// så tallet kan castes direkte: (PlayerPosition)profile.position.
        /// </summary>
        public int position;

        public int skinTone = 1;
        public int hairStyle;
        public int hairColor = 1;
        /// <summary>0 = lille, 1 = mellem, 2 = høj.</summary>
        public int height = 1;

        public int shirtPrimary = 9;    // blå
        public int shirtSecondary;      // hvid
        public int shirtPattern;
        public int shortsColor;         // hvid
        public int socksColor = 9;      // blå
        public int shirtNumber = 10;

        public int celebration;

        // ---------- Valgmuligheder ----------

        public const int PositionCount = 4;
        public const int HeightCount = 3;
        public const int MinNumber = 1;
        public const int MaxNumber = 99;

        public static readonly Color[] SkinTones =
        {
            new Color(1.00f, 0.87f, 0.77f),
            new Color(0.96f, 0.78f, 0.64f),
            new Color(0.87f, 0.66f, 0.49f),
            new Color(0.72f, 0.52f, 0.36f),
            new Color(0.55f, 0.38f, 0.26f),
            new Color(0.38f, 0.26f, 0.18f),
        };

        public static readonly Color[] HairColors =
        {
            new Color(0.08f, 0.07f, 0.07f), // sort
            new Color(0.25f, 0.15f, 0.08f), // mørkebrun
            new Color(0.48f, 0.31f, 0.16f), // brun
            new Color(0.90f, 0.75f, 0.42f), // lys
            new Color(0.80f, 0.38f, 0.14f), // rødt
            new Color(0.93f, 0.92f, 0.86f), // platin
            new Color(0.15f, 0.45f, 0.95f), // blå (for sjov)
            new Color(0.20f, 0.75f, 0.35f), // grøn (for sjov)
        };

        /// <summary>Trøje-, shorts- og strømpefarver.</summary>
        public static readonly Color[] KitColors =
        {
            new Color(0.96f, 0.96f, 0.96f), // 0 hvid
            new Color(0.10f, 0.10f, 0.12f), // 1 sort
            new Color(0.85f, 0.12f, 0.12f), // 2 rød
            new Color(0.50f, 0.08f, 0.14f), // 3 vinrød
            new Color(0.98f, 0.50f, 0.10f), // 4 orange
            new Color(0.98f, 0.84f, 0.12f), // 5 gul
            new Color(0.45f, 0.85f, 0.30f), // 6 lysegrøn
            new Color(0.08f, 0.50f, 0.22f), // 7 grøn
            new Color(0.45f, 0.72f, 0.95f), // 8 lyseblå
            new Color(0.12f, 0.32f, 0.85f), // 9 blå
            new Color(0.08f, 0.12f, 0.32f), // 10 marineblå
            new Color(0.48f, 0.20f, 0.70f), // 11 lilla
            new Color(0.98f, 0.55f, 0.75f), // 12 lyserød
        };

        /// <summary>Loc-nøgler. Rækkefølgen er den samme som tallene i profilen.</summary>
        public static readonly string[] PositionKeys = { "pos_forward", "pos_midfielder", "pos_defender", "pos_goalkeeper" };
        public static readonly string[] PositionDescriptionKeys = { "pos_forward_desc", "pos_midfielder_desc", "pos_defender_desc", "pos_goalkeeper_desc" };
        public static readonly string[] HeightKeys = { "height_small", "height_medium", "height_tall" };
        public static readonly string[] HairStyleKeys = { "hair_short", "hair_spiky", "hair_curly", "hair_long", "hair_mohawk", "hair_bun", "hair_bald" };
        public static readonly string[] PatternKeys = { "pattern_plain", "pattern_stripes", "pattern_hoops", "pattern_halves", "pattern_sash", "pattern_band" };

        /// <summary>Størrelse i forhold til en spiller på 1,80 m.</summary>
        public static readonly float[] HeightScales = { 0.92f, 1f, 1.08f };

        public bool IsGoalkeeper => position == 3;
        public Color SkinColor => SkinTones[Wrap(skinTone, SkinTones.Length)];
        public Color HairColorValue => HairColors[Wrap(hairColor, HairColors.Length)];
        public Color ShirtPrimaryColor => KitColors[Wrap(shirtPrimary, KitColors.Length)];
        public Color ShirtSecondaryColor => KitColors[Wrap(shirtSecondary, KitColors.Length)];
        public Color ShortsColorValue => KitColors[Wrap(shortsColor, KitColors.Length)];
        public Color SocksColorValue => KitColors[Wrap(socksColor, KitColors.Length)];
        public float HeightScale => HeightScales[Wrap(height, HeightScales.Length)];

        // ---------- Gem og hent ----------

        public static bool HasProfile => PlayerPrefs.HasKey(PrefKey);

        /// <summary>Henter den gemte spiller, eller en ny standardspiller hvis der ikke er nogen.</summary>
        public static PlayerProfile Load()
        {
            var p = new PlayerProfile();
            string json = PlayerPrefs.GetString(PrefKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { JsonUtility.FromJsonOverwrite(json, p); }
                catch (Exception e) { Debug.LogWarning("PlayerProfile: kunne ikke læse den gemte spiller: " + e.Message); }
            }
            p.Validate();
            return p;
        }

        public void Save()
        {
            Validate();
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(PrefKey);
            PlayerPrefs.Save();
        }

        public PlayerProfile Clone()
        {
            return JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(this));
        }

        /// <summary>Holder alle tal inden for gyldige grænser (fx hvis der kommer flere valg til senere).</summary>
        public void Validate()
        {
            if (name == null) name = "";
            name = name.Trim();
            position = Mathf.Clamp(position, 0, PositionCount - 1);
            skinTone = Wrap(skinTone, SkinTones.Length);
            hairStyle = Wrap(hairStyle, HairStyleKeys.Length);
            hairColor = Wrap(hairColor, HairColors.Length);
            height = Mathf.Clamp(height, 0, HeightCount - 1);
            shirtPrimary = Wrap(shirtPrimary, KitColors.Length);
            shirtSecondary = Wrap(shirtSecondary, KitColors.Length);
            shirtPattern = Wrap(shirtPattern, PatternKeys.Length);
            shortsColor = Wrap(shortsColor, KitColors.Length);
            socksColor = Wrap(socksColor, KitColors.Length);
            shirtNumber = Mathf.Clamp(shirtNumber, MinNumber, MaxNumber);
            celebration = Wrap(celebration, Celebrations.Count);
        }

        /// <summary>Tal der løber rundt: Wrap(-1, 5) = 4 og Wrap(5, 5) = 0.</summary>
        public static int Wrap(int value, int count)
        {
            if (count <= 0) return 0;
            int m = value % count;
            return m < 0 ? m + count : m;
        }
    }
}
