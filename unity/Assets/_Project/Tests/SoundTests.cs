using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SandTilt.Tests
{
    public class SoundTests
    {
        static SoundBank Bank => AssetDatabase.LoadAssetAtPath<SoundBank>("Assets/_Project/Settings/Sounds.asset");

        [Test]
        public void EveryCueInTheCodeHasAFile()
        {
            var files = Bank.Clips.Select(c => c.name).ToList(); int seen = 0;
            foreach (var script in Directory.GetFiles("Assets/_Project/Scripts", "*.cs"))
                foreach (Match call in Regex.Matches(File.ReadAllText(script), "Cue\\((?!name|string)[^;]*?;"))
                    foreach (Match name in Regex.Matches(call.Value, "\"([a-z_0-9]+)\"")) { seen++; Assert.IsTrue(files.Any(f => name.Groups[1].Value.EndsWith("_") ? f.StartsWith(name.Groups[1].Value) : f == name.Groups[1].Value), name.Value); }
            Assert.Greater(seen, 25);
        }

        [Test]
        public void ShortSoundsAreReadyInMemoryAndMusicStaysSmall()
        {
            foreach (var c in Bank.Clips) Assert.AreEqual(c.name.StartsWith("music") ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, c.loadType, c.name);
        }
    }
}
