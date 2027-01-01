using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using SandTilt.Rules;

namespace SandTilt.Tests
{
    public class RulesTests
    {
        // The web prototype wrote web-trace.txt: every sample tray, played by a fixed recipe, with a fingerprint of the sand every 100 ticks.
        [Test]
        public void PlaysExactlyLikeTheWebPrototype()
        {
            var expected = File.ReadAllLines("Assets/_Project/Tests/web-trace.txt"); var actual = Trace().Split('\n');
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], i < actual.Length ? actual[i] : "(missing)", "line " + (i + 1));
        }

        static string Trace()
        {
            var o = new StringBuilder();
            for (int l = 0; l < Level.Samples.Length; l++)
                for (int style = 0; style < 2; style++)
                {
                    var g = new Game(Level.Samples[l]);
                    o.Append($"level {l} {string.Join(" ", g.InTray().Select(b => $"{b.Column}{b.Row}{b.Kind}x{b.Capacity}"))}\n");
                    while (g.State == GameState.Play && g.Tick < 9000)
                    {
                        if (g.Tick % 45 == 0)
                        {
                            Pail b; if (style == 0) b = CarefulPlayer.Choose(g); else { var c = g.Choices(); b = c.Count > 0 ? c[g.Tick / 45 * 7 % c.Count] : null; }
                            if (b != null) g.Tap(b);
                        }
                        g.Step(); g.Events.Clear();
                        if (g.Tick % 100 == 0) { uint h = 7; foreach (var k in g.Grid) h = unchecked(h * 31 + k); o.Append($"{g.Tick} {g.Left} {g.Used} {h}\n"); }
                    }
                    o.Append($"end {g.State.ToString().ToLowerInvariant()} {g.Tick} {g.Left}\n");
                }
            return o.ToString().TrimEnd('\n');
        }

        [Test]
        public void BucketsHoldExactlyAllTheSand()
        {
            foreach (var level in Level.All.Concat(Level.Samples)) Assert.AreEqual(Game.W * Game.H, new Game(level).InTray().Sum(b => b.Capacity), level.Name);
        }

        [Test]
        public void ACarefulPlayerWinsEveryLevel()
        {
            foreach (var level in Level.All)
            {
                // This player waits for every grain in reach, so a round may take a little over three minutes.
                var g = new Game(level); while (g.State == GameState.Play && g.Tick < 60 * 240) { if (g.Tick % 45 == 0) { var b = CarefulPlayer.Choose(g); if (b != null) g.Tap(b); } g.Step(); g.Events.Clear(); }
                Assert.AreEqual(GameState.Win, g.State, level.Name);
            }
        }

        [Test]
        public void LocksAndIceSitOnBuckets()
        {
            foreach (var level in Level.All)
            {
                var g = new Game(level); Assert.AreEqual(5, level.Map.Split('/').Length, level.Name + ": the tray has five rows, filled up with walls"); foreach (var i in level.Ice) Assert.IsNotNull(g.At(i.Column, i.Row), level.Name + " ice");
                if (level.Lock is Cell k) { Assert.IsNotNull(g.At(k.Column, k.Row), level.Name + " lock"); Assert.IsNotNull(g.At(level.Key.Value.Column, level.Key.Value.Row), level.Name + " key"); }
            }
        }

        [Test]
        public void ABucketOpensOnlyWithAFreeWayToTheTop()
        {
            var g = new Game(Level.Samples[0]); var inside = g.At(0, 1);
            Assert.AreEqual(Holding.Path, g.Held(inside)); Assert.AreEqual(TapResult.Held, g.Tap(inside));
            Assert.AreEqual(TapResult.Sent, g.Tap(g.At(0, 0))); Assert.AreEqual(Holding.Nothing, g.Held(inside));
            Assert.AreEqual(TapResult.Sent, g.Tap(inside)); Assert.AreEqual(Holding.Nothing, g.Held(g.At(1, 1)), "opens sideways too");
        }
    }
}
