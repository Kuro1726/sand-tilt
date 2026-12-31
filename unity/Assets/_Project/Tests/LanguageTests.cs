using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

namespace SandTilt.Tests
{
    public class LanguageTests
    {
        [Test]
        public void EveryWordExistsInEveryLanguageAndInTheFont()
        {
            var words = LocalizationEditorSettings.GetStringTableCollection(Language.Table); var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Fonts/Nunito-Black.ttf"); Assert.AreEqual(2, words.StringTables.Count);
            foreach (var key in words.SharedData.Entries)
                foreach (StringTable t in words.StringTables)
                {
                    string s = t.GetEntry(key.Id)?.Value, at = key.Key + " in " + t.LocaleIdentifier.Code; Assert.IsFalse(string.IsNullOrEmpty(s), at); foreach (char c in s) Assert.IsTrue(font.HasCharacter(c), at + ": the font lacks " + c);
                    if (key.Key == "stuck") Assert.LessOrEqual(s.Count(c => c != ' '), 12, at); Assert.AreEqual(((StringTable)words.StringTables[0]).GetEntry(key.Id).Value.Contains("{0}"), s.Contains("{0}"), at);
                }
        }

        [Test]
        public void EveryWordTheGameAsksForExists()
        {
            var words = LocalizationEditorSettings.GetStringTableCollection(Language.Table).SharedData; var hud = AssetDatabase.LoadAssetAtPath<Hud>("Assets/_Project/Prefabs/UI/Hud.prefab"); var texts = hud.GetComponentsInChildren<LocalText>(true);
            Assert.Greater(texts.Length, 15); foreach (var t in texts) Assert.IsNotNull(words.GetEntry(t.Key), t.name + ": " + t.Key);
            foreach (var f in Directory.GetFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories)) foreach (Match m in Regex.Matches(File.ReadAllText(f), @"(?:Language\.Say|Hud\.ShowAgain|Refresh)\(""(\w+)""")) Assert.IsNotNull(words.GetEntry(m.Groups[1].Value), m.Value);
        }
    }
}
