using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SoccerGame.Core
{
    /// <summary>
    /// Enkel oversættelse. Alle tekster ligger i Resources/Localization/strings.csv
    /// (kolonner: key, da, en, ...). Et nyt sprog er bare en ny kolonne i regnearket.
    /// Ingen synlig tekst må skrives direkte i koden: brug altid Loc.Get("nøgle").
    /// </summary>
    public static class Loc
    {
        const string ResourcePath = "Localization/strings";
        const string PrefKey = "language";

        static readonly Dictionary<string, Dictionary<string, string>> tables = new Dictionary<string, Dictionary<string, string>>();
        static readonly List<string> languages = new List<string>();
        static string current;

        public static event Action LanguageChanged;

        public static IReadOnlyList<string> Languages { get { EnsureLoaded(); return languages; } }

        public static string Current
        {
            get { EnsureLoaded(); return current; }
            set
            {
                EnsureLoaded();
                if (!languages.Contains(value) || value == current) return;
                current = value;
                PlayerPrefs.SetString(PrefKey, value);
                LanguageChanged?.Invoke();
            }
        }

        public static string Get(string key) => GetIn(Current, key);

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        public static string GetIn(string language, string key)
        {
            EnsureLoaded();
            if (tables.TryGetValue(language, out var table) && table.TryGetValue(key, out var text) && !string.IsNullOrEmpty(text))
                return text;
            // Fald tilbage til engelsk, og ellers vis nøglen, så manglende tekster er lette at se.
            if (language != "en" && tables.TryGetValue("en", out var en) && en.TryGetValue(key, out var enText))
                return enText;
            return "#" + key;
        }

        /// <summary>Skifter til det næste sprog i listen.</summary>
        public static void NextLanguage()
        {
            EnsureLoaded();
            int i = languages.IndexOf(current);
            Current = languages[(i + 1) % languages.Count];
        }

        public static string PeekNextLanguage()
        {
            EnsureLoaded();
            int i = languages.IndexOf(current);
            return languages[(i + 1) % languages.Count];
        }

        static void EnsureLoaded()
        {
            if (current != null) return;

            var asset = Resources.Load<TextAsset>(ResourcePath);
            if (asset == null)
            {
                Debug.LogError("Loc: fandt ikke Resources/" + ResourcePath + ".csv");
                languages.Add("en");
                tables["en"] = new Dictionary<string, string>();
                current = "en";
                return;
            }

            var rows = ParseCsv(asset.text);
            var header = rows[0];
            for (int c = 1; c < header.Count; c++)
            {
                string lang = header[c].Trim();
                languages.Add(lang);
                tables[lang] = new Dictionary<string, string>();
            }
            for (int r = 1; r < rows.Count; r++)
            {
                var row = rows[r];
                if (row.Count == 0 || string.IsNullOrWhiteSpace(row[0])) continue;
                for (int c = 1; c < header.Count && c < row.Count; c++)
                    tables[languages[c - 1]][row[0].Trim()] = row[c];
            }

            string saved = PlayerPrefs.GetString(PrefKey, "");
            if (languages.Contains(saved)) current = saved;
            else if (Application.systemLanguage == SystemLanguage.Danish && languages.Contains("da")) current = "da";
            else current = languages.Contains("en") ? "en" : languages[0];
        }

        /// <summary>Lille CSV-læser, der forstår felter i anførselstegn (med komma og "" indeni).</summary>
        static List<List<string>> ParseCsv(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else field.Append(ch);
                }
                else if (ch == '"') inQuotes = true;
                else if (ch == ',') { row.Add(field.ToString()); field.Clear(); }
                else if (ch == '\n' || ch == '\r')
                {
                    if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    row.Add(field.ToString()); field.Clear();
                    rows.Add(row); row = new List<string>();
                }
                else field.Append(ch);
            }
            if (field.Length > 0 || row.Count > 0) { row.Add(field.ToString()); rows.Add(row); }
            return rows;
        }
    }
}
