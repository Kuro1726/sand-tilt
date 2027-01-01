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
                    if (key.Key == "stuck" || key.Key == "done") Assert.LessOrEqual(s.Count(c => c != ' '), 12, at); Assert.AreEqual(((StringTable)words.StringTables[0]).GetEntry(key.Id).Value.Contains("{0}"), s.Contains("{0}"), at);
                }
        }

        [Test]
        public void EveryWordTheGameAsksForExists()
        {
            var words = LocalizationEditorSettings.GetStringTableCollection(Language.Table).SharedData; var hud = AssetDatabase.LoadAssetAtPath<Hud>("Assets/_Project/Prefabs/UI/Hud.prefab"); var texts = hud.GetComponentsInChildren<LocalText>(true);
            Assert.Greater(texts.Length, 15); foreach (var t in texts) Assert.IsNotNull(words.GetEntry(t.Key), t.name + ": " + t.Key);
            foreach (var f in Directory.GetFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories)) foreach (Match m in Regex.Matches(File.ReadAllText(f), @"(?:Language\.Say|Open|Refresh)\(""(\w+)""")) Assert.IsNotNull(words.GetEntry(m.Groups[1].Value), m.Value);
        }

        [Test]
        public void ASheetWithAMistakeIsRefused()
        {
            const string head = "Key,English,Vietnamese\n", old = head + "level,Level {0},Màn {0}\nback,Back,Quay lại\n"; string Check(string s) => EditorTools.WordSheet.Check(s, old);
            Assert.IsNull(Check(old)); Assert.IsNull(Check("Key,Vietnamese,English\nlevel,Màn {0},Level {0}\nback,\"Quay lại, nhé\",Back\n"), "columns may trade places, and a comma may stand in quotes");
            StringAssert.Contains("Key", Check("<!DOCTYPE html>")); StringAssert.Contains("Vietnamese", Check("Key,English\nback,Back\n")); StringAssert.Contains("no word", Check(old + "next,Next,\n"));
            StringAssert.Contains("twice", Check(old + "back,Back,Về\n")); StringAssert.Contains("{0}", Check(head + "level,Level {0},Màn\nback,Back,Về\n")); StringAssert.Contains("gone", Check(head + "back,Back,Về\n"));
            Assert.AreEqual("https://docs.google.com/spreadsheets/d/abc-D_1/export?format=csv&gid=42", EditorTools.WordSheet.Address("https://docs.google.com/spreadsheets/d/abc-D_1/edit?gid=42#gid=42"));
        }
    }
}
