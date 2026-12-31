using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace SandTilt.EditorTools
{
    /// <summary>
    /// Brings the words from a Google Sheet into Languages/words.csv and from there into the game. The sheet has the same columns as the file and is shared as
    /// "anyone with the link can view", so no account or key is needed. Its link stands in Languages/sheet-link.txt. A sheet with a mistake changes nothing.
    /// </summary>
    public static class WordSheet
    {
        const string LinkFile = "Assets/_Project/Languages/sheet-link.txt";
        public static string Link => File.Exists(LinkFile) ? File.ReadAllText(LinkFile).Trim() : "";

        [MenuItem("Sand Tilt/Pull words from Google Sheet")]
        static void PullFromMenu()
        {
            string problem = Pull(); EditorUtility.DisplayDialog("Words", problem ?? "The words in the game are the same as in the sheet now.", "OK");
        }

        /// <summary>Returns what went wrong, or null.</summary>
        public static string Pull()
        {
            if (Link == "") return "Paste the link of the sheet into " + LinkFile;
            string text; try { text = Download(Address(Link)); } catch (Exception e) { return "The sheet could not be read: " + e.Message; }
            string old = File.ReadAllText(LanguageSetup.Words), problem = Check(text, old); if (problem != null) return problem;
            if (text != old.Replace("\r\n", "\n")) { File.WriteAllText(LanguageSetup.Words, text); AssetDatabase.ImportAsset(LanguageSetup.Words); }
            LanguageSetup.Run(); return null;
        }

        /// <summary>Turns the link from the address bar of a browser into the one that gives the sheet as CSV.</summary>
        public static string Address(string link)
        {
            var id = Regex.Match(link, @"docs\.google\.com/spreadsheets/d/([\w-]+)"); if (!id.Success) throw new ArgumentException("this is not the link of a Google Sheet: " + link);
            var tab = Regex.Match(link, @"[?#&]gid=(\d+)"); return $"https://docs.google.com/spreadsheets/d/{id.Groups[1].Value}/export?format=csv&gid={(tab.Success ? tab.Groups[1].Value : "0")}";
        }

        static string Download(string address)
        {
            string problem = "";
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using var web = UnityWebRequest.Get(address); web.timeout = 15; web.SendWebRequest(); while (!web.isDone) System.Threading.Thread.Sleep(10);
                // A private sheet answers with an error or a sign-in page.
                bool answered = web.responseCode > 0; if (answered && (web.responseCode != 200 || !(web.GetResponseHeader("Content-Type") ?? "").StartsWith("text/csv"))) throw new Exception("share it as \"anyone with the link can view\" first");
                if (web.result == UnityWebRequest.Result.Success) return System.Text.Encoding.UTF8.GetString(web.downloadHandler.data).Replace("\r\n", "\n").TrimEnd('\n') + "\n";
                problem = web.error;
            }
            throw new Exception(problem);
        }

        /// <summary>Looks for mistakes in new words before they replace the old ones. Returns the first one, or null.</summary>
        public static string Check(string text, string old)
        {
            var rows = LanguageSetup.Read(text); var known = LanguageSetup.Read(old).Skip(1).Select(r => r[0]); if (rows.Count == 0 || rows[0][0] != "Key") return "The first cell of the sheet must be: Key";
            var columns = new List<int>(); foreach (var l in LanguageSetup.Languages) { int at = rows[0].IndexOf(l.column); if (at < 0) return "The sheet has no column " + l.column; columns.Add(at); }
            var seen = new HashSet<string>();
            foreach (var r in rows.Skip(1))
            {
                if (!seen.Add(r[0])) return $"The key {r[0]} stands in the sheet twice";
                foreach (int c in columns) if (c >= r.Count || r[c] == "") return $"{r[0]} has no word in {rows[0][c]}";
                foreach (int c in columns) if (r[c].Contains("{0}") != r[columns[0]].Contains("{0}")) return $"{r[0]}: {{0}} must stand in every language or in none";
            }
            string lost = known.FirstOrDefault(k => !seen.Contains(k)); return lost == null ? null : $"The key {lost} is gone from the sheet. If the game no longer needs it, delete it from words.csv too";
        }
    }
}
