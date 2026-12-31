using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace SandTilt.EditorTools
{
    /// <summary>Turns Languages/words.csv into the string tables of Unity Localization. Change words in the file or in the Google Sheet (see WordSheet), never in the tables.</summary>
    public static class LanguageSetup
    {
        const string Folder = "Assets/_Project/Languages"; public const string Words = Folder + "/words.csv";
        // The first language is the one a new player sees.
        public static readonly (string code, string column)[] Languages = { ("en", "English"), ("vi", "Vietnamese") };

        [MenuItem("Sand Tilt/Update words from the file")]
        public static void Run()
        {
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null) { settings = ScriptableObject.CreateInstance<LocalizationSettings>(); settings.name = "Localization"; AssetDatabase.CreateAsset(settings, Folder + "/Localization.asset"); LocalizationEditorSettings.ActiveLocalizationSettings = settings; }
            foreach (var l in Languages) if (LocalizationEditorSettings.GetLocale(l.code) == null) { var locale = Locale.CreateLocale(l.code); locale.SortOrder = (ushort)System.Array.IndexOf(Languages, l); AssetDatabase.CreateAsset(locale, $"{Folder}/{l.column}.asset"); LocalizationEditorSettings.AddLocale(locale); }
            var choose = settings.GetStartupLocaleSelectors(); choose.Clear(); choose.Add(new PlayerPrefLocaleSelector { PlayerPreferenceKey = "language" }); choose.Add(new SpecificLocaleSelector { LocaleId = Languages[0].code }); EditorUtility.SetDirty(settings);

            var table = LocalizationEditorSettings.GetStringTableCollection(Language.Table); if (table == null) table = LocalizationEditorSettings.CreateStringTableCollection(Language.Table, Folder);
            var rows = Read(File.ReadAllText(Words)); var head = rows[0]; var keys = new HashSet<string>(rows.Skip(1).Select(r => r[0]));
            foreach (var old in table.SharedData.Entries.Where(e => !keys.Contains(e.Key)).ToList()) table.RemoveEntry(old.Key);
            foreach (var l in Languages) { var words = (StringTable)table.GetTable(l.code); int column = head.IndexOf(l.column); foreach (var r in rows.Skip(1)) words.AddEntry(r[0], r[column]); LocalizationEditorSettings.SetPreloadTableFlag(words, true); EditorUtility.SetDirty(words); }
            EditorUtility.SetDirty(table.SharedData); AssetDatabase.SaveAssets(); Debug.Log($"WORDS DONE {keys.Count} keys, {Languages.Length} languages");
        }

        /// <summary>The words of the first language, to lay out the menus.</summary>
        public static Dictionary<string, string> First() => Read(File.ReadAllText(Words)).Skip(1).ToDictionary(r => r[0], r => r[1]);

        // Reads CSV as a spreadsheet writes it: a cell with a comma or a quote stands in quotes.
        public static List<List<string>> Read(string text)
        {
            var rows = new List<List<string>>(); var row = new List<string>(); var cell = new StringBuilder(); bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (quoted) { if (c != '"') cell.Append(c); else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else quoted = false; }
                else if (c == '"') quoted = true;
                else if (c == ',' || c == '\n') { row.Add(cell.ToString().Trim()); cell.Clear(); if (c == '\n') { rows.Add(row); row = new List<string>(); } }
                else if (c != '\r' && c != '\uFEFF') cell.Append(c);
            }
            if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString().Trim()); rows.Add(row); }
            return rows.Where(r => r[0] != "").ToList();
        }
    }
}
