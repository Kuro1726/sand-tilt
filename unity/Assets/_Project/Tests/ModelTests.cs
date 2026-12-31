using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SandTilt.Tests
{
    public class ModelTests
    {
        // The only shapes made while playing are the open mouth and tongue of a bucket.
        [Test]
        public void EveryModelInThePrefabsIsAFile()
        {
            var p = AssetDatabase.LoadAssetAtPath<ToyPalette>("Assets/_Project/Settings/Palette.asset"); int seen = 0;
            foreach (var part in p.Buckets.Cast<Component>().Concat(new Component[] { p.Table, p.Wall, p.Key, p.Frame, p.IceBlock, p.Padlock }))
                foreach (var m in part.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (m.name == "Mouth" || m.name == "Tongue") continue; seen++;
                    StringAssert.StartsWith("Assets/_Project/Art/Models/", AssetDatabase.GetAssetPath(m.sharedMesh), part.name + "/" + m.name); Assert.IsNotNull(m.GetComponent<Renderer>().sharedMaterial, part.name + "/" + m.name);
                }
            Assert.Greater(seen, 100);
        }

        [Test]
        public void NoLevelAsksForMoreIceThanThePrefabHas()
        {
            var p = AssetDatabase.LoadAssetAtPath<ToyPalette>("Assets/_Project/Settings/Palette.asset");
            foreach (var level in Rules.Level.All.Concat(Rules.Level.Samples)) foreach (var b in new Rules.Game(level).InTray()) Assert.LessOrEqual(b.Ice, p.IceBlock.Crystals.Length, level.Name);
        }
    }
}
