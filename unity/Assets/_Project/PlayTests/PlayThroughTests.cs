using System.Collections;
using NUnit.Framework;
using SandTilt.Rules;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SandTilt.Tests
{
    public class PlayThroughTests
    {
        /// <summary>From the first screen into the game, then pause, carry on, and start again.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator LoadsThenPausesAndCarriesOn()
        {
            SceneManager.LoadScene("Loading"); yield return null; yield return null; Assert.IsTrue(LoadingScreen.Covering); float start = Time.realtimeSinceStartup; GameView view = null;
            while ((view == null || LoadingScreen.Covering) && Time.realtimeSinceStartup - start < 20f) { view = Object.FindObjectOfType<GameView>(); yield return null; }
            Assert.IsFalse(LoadingScreen.Covering); Debug.Log($"SOUND loading took {Time.realtimeSinceStartup - start:0.0}s"); yield return new WaitForSeconds(2f); Assert.IsNull(Object.FindObjectOfType<LoadingScreen>(), "loading screen left behind");
            view.Press(CarefulPlayer.Choose(view.Game)); yield return new WaitForSeconds(1.5f);
            var panel = view.Hud.Panel; view.Hud.Pause.onClick.Invoke(); yield return new WaitForSeconds(.5f); Assert.IsTrue(panel.gameObject.activeInHierarchy); double still = view.Game.Offset; int left = view.Game.Left;
            yield return new WaitForSeconds(1f); Assert.AreEqual(still, view.Game.Offset, "the belt moved while paused"); Assert.AreEqual(left, view.Game.Left);
            panel.Levels.onClick.Invoke(); Assert.IsTrue(panel.LevelPage.activeSelf); panel.StepBack(); Assert.IsTrue(panel.MainPage.activeSelf);
            panel.Resume.onClick.Invoke(); yield return new WaitForSeconds(1f); Assert.IsFalse(panel.gameObject.activeInHierarchy); Assert.AreNotEqual(still, view.Game.Offset, "the belt must move again");
            var before = view.Game; view.Hud.Pause.onClick.Invoke(); yield return new WaitForSeconds(.4f); panel.Restart.onClick.Invoke(); yield return new WaitForSeconds(.6f); Assert.AreNotSame(before, view.Game, "a new round");
            before = view.Game; view.Hud.Retry.onClick.Invoke(); yield return new WaitForSeconds(.3f); Assert.AreNotSame(before, view.Game, "the corner button starts a new round too");

            // The language key changes every word at once.
            string code = Language.Code, tab = view.Hud.LevelName.GetComponent<UnityEngine.UI.Text>().text; view.Hud.Pause.onClick.Invoke(); yield return new WaitForSeconds(.4f);
            panel.Tongue.onClick.Invoke(); yield return null; Assert.AreNotEqual(code, Language.Code); Assert.AreNotEqual(tab, view.Hud.LevelName.GetComponent<UnityEngine.UI.Text>().text); Assert.AreEqual(Language.Code, PlayerPrefs.GetString("language"));
            panel.Tongue.onClick.Invoke(); yield return null; Assert.AreEqual(code, Language.Code); Assert.AreEqual(tab, view.Hud.LevelName.GetComponent<UnityEngine.UI.Text>().text);
        }

        /// <summary>Loses a round and wins one at full speed, and uses the card that follows each.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator TheCardsAfterARoundLeadOn()
        {
            int level = PlayerPrefs.GetInt("level", 0), album = PlayerPrefs.GetInt("album", 0); PlayerPrefs.SetInt("level", 2); PlayerPrefs.SetInt("album", 0);
            try
            {
                SceneManager.LoadScene("Game"); yield return null; yield return null; var view = Object.FindObjectOfType<GameView>(); var end = view.Hud.End; int taps = 0;
                // Any open bucket: this loses level 3.
                Run(view, () => { var c = view.Game.Choices(); return c.Count > 0 ? c[taps++ * 7 % c.Count] : null; }); Assert.AreEqual(GameState.Lose, view.Game.State); Assert.IsTrue(end.gameObject.activeInHierarchy); Assert.IsTrue(end.LosePage.activeSelf);
                Assert.Greater(end.Bar.fillAmount, 0f); Assert.IsFalse(view.Hud.Retry.gameObject.activeSelf); Assert.AreEqual(0, view.Album);
                // The last bucket sent is ringed, where the player can see it, and one line says why the round ended.
                int rings = 0; foreach (var b in view.GetComponentsInChildren<Bucket>()) if (b.Ring) { rings++; Assert.Less(Mathf.Abs(b.Position.x), 2.9f, "hidden in the tunnel"); }
                Assert.AreEqual(1, rings); Assert.AreEqual(view.Game.Used == Game.Slots ? "why_full" : "why_blocked", view.Hud.Why.Key); Assert.IsTrue(view.Hud.Why.gameObject.activeInHierarchy);
                // The tab puts the card away to show the board, and brings it back.
                float up = end.Card.anchoredPosition.y; end.Tab.onClick.Invoke(); for (int f = 0; f < 60; f++) view.Tick(1f / 60f); Assert.IsTrue(end.Peeking); Assert.Less(end.Card.anchoredPosition.y, up - 300f); Assert.AreEqual(0f, view.Hud.Stuck.transform.localScale.x);
                end.Tab.onClick.Invoke(); for (int f = 0; f < 60; f++) view.Tick(1f / 60f); Assert.IsFalse(end.Peeking); Assert.AreEqual(up, end.Card.anchoredPosition.y, 1f); Assert.AreEqual(1f, view.Hud.Stuck.transform.localScale.x);
                end.Small.onClick.Invoke(); yield return new WaitForSeconds(.4f); Assert.IsTrue(view.Hud.Panel.LevelPage.activeInHierarchy); view.Hud.Panel.Back.onClick.Invoke(); yield return new WaitForSeconds(.4f);
                Assert.IsFalse(view.Hud.Open, "Back leads to the card"); Assert.IsTrue(end.gameObject.activeInHierarchy);
                var before = view.Game; end.Big.onClick.Invoke(); Assert.AreNotSame(before, view.Game); Assert.AreEqual(2, view.LevelIndex); Assert.IsFalse(end.gameObject.activeSelf); Assert.IsTrue(view.Hud.Retry.gameObject.activeSelf);

                end.gameObject.SetActive(false); view.Hud.Panel.Show(); view.Hud.Panel.LevelChoices[0].onClick.Invoke(); yield return new WaitForSeconds(.5f); Assert.AreEqual(0, view.LevelIndex);
                Run(view, () => CarefulPlayer.Choose(view.Game)); Assert.AreEqual(GameState.Win, view.Game.State); Assert.IsTrue(end.WinPage.activeInHierarchy); Assert.IsTrue(end.Pictures[0].activeSelf); Assert.IsFalse(end.Pictures[1].activeSelf); Assert.AreEqual(1, PlayerPrefs.GetInt("album"));
                end.Big.onClick.Invoke(); Assert.AreEqual(1, view.LevelIndex); Assert.AreEqual(GameState.Play, view.Game.State);
            }
            finally { PlayerPrefs.SetInt("level", level); PlayerPrefs.SetInt("album", album); PlayerPrefs.Save(); }
        }

        /// <summary>A new player sees a hand on level 1, and one line about ice, locks and buckets that are shut in.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator ANewPlayerIsShownWhatToDo()
        {
            string[] keys = { "level", "album", "told" }; var old = System.Array.ConvertAll(keys, k => PlayerPrefs.GetInt(k, 0)); foreach (var k in keys) PlayerPrefs.SetInt(k, 0);
            try
            {
                SceneManager.LoadScene("Game"); yield return null; yield return null; var view = Object.FindObjectOfType<GameView>(); var hud = view.Hud; void Wait(float s) { for (int f = 0; f < s * 60; f++) view.Tick(1f / 60f); }
                Wait(2.5f); Assert.IsTrue(hud.Hand.gameObject.activeSelf, "no hand"); view.Press(CarefulPlayer.Choose(view.Game)); Wait(.5f); Assert.IsFalse(hud.Hand.gameObject.activeSelf, "the hand must leave after a tap");
                bool ice = false, locked = false;
                for (int level = 1; level < Level.All.Length; level++)
                {
                    view.LevelIndex = level; int told = view.Told; view.Begin(true); var seen = new System.Collections.Generic.HashSet<string>(); for (int f = 0; f < 480; f++) { view.Tick(1f / 60f); if (hud.Tip.gameObject.activeSelf) seen.Add(hud.TipWords.Key); }
                    Assert.IsFalse(hud.Hand.gameObject.activeSelf, "the hand is for level 1"); bool hasIce = false, hasLock = false; foreach (var b in view.Game.InTray()) { hasIce |= b.Ice > 0; hasLock |= b.Locked; }
                    Assert.AreEqual(hasIce && (told & 1) == 0, seen.Contains("tip_ice"), "ice on level " + (level + 1)); Assert.AreEqual(hasLock && (told & 2) == 0, seen.Contains("tip_lock"), "lock on level " + (level + 1)); ice |= hasIce; locked |= hasLock;
                    foreach (var b in view.Game.InTray())
                    {
                        var why = view.Game.Held(b); if (why == Holding.Nothing) continue; view.Press(b); Assert.IsTrue(hud.Tip.gameObject.activeSelf); Assert.AreEqual(why == Holding.Ice ? "tip_ice" : why == Holding.Lock ? "tip_lock" : "tip_path", hud.TipWords.Key);
                    }
                    Wait(3f); Assert.IsFalse(hud.Tip.gameObject.activeSelf, "the line must leave");
                }
                Assert.IsTrue(ice && locked); Assert.AreEqual(3, PlayerPrefs.GetInt("told"));
            }
            finally { for (int i = 0; i < keys.Length; i++) PlayerPrefs.SetInt(keys[i], old[i]); PlayerPrefs.Save(); }
        }

        // Plays to the end without waiting for the clock, then lets the closing show run out.
        static void Run(GameView view, System.Func<Pail> choose)
        {
            for (int f = 0; f < 60 * 200 && view.Game.State == GameState.Play; f++) { if (f % 45 == 40) { var b = choose(); if (b != null) view.Press(b); } view.Board.Paint = f % 8 == 0; view.Tick(1f / 60f); }
            view.Board.Paint = true; for (int f = 0; f < 60 * 8; f++) view.Tick(1f / 60f);
        }

        /// <summary>A real Play Mode run: the computer plays, and we listen to what reaches the speaker. Any error in the console fails the test.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator TheGameMakesCleanSoundWhilePlaying()
        {
            SceneManager.LoadScene("Game"); yield return null; yield return null;
            var view = Object.FindObjectOfType<GameView>(); var heard = new float[1024]; float peak = 0f, start = Time.time, next = 0f; double power = 0; int n = 0, clipped = 0;
            while (Time.time - start < 20f)
            {
                if (Time.time > next) { next = Time.time + .75f; var b = CarefulPlayer.Choose(view.Game); if (b != null) view.Press(b); }
                AudioListener.GetOutputData(heard, 0); foreach (float x in heard) { peak = Mathf.Max(peak, Mathf.Abs(x)); power += x * x; n++; if (Mathf.Abs(x) >= .999f) clipped++; }
                yield return null;
            }
            Debug.Log($"SOUND peak {peak:0.00} rms {10 * System.Math.Log10(power / n):0.0} dB clipped {clipped} of {n}, sand left {view.Game.Left}");
            Assert.Less(view.Game.Left, Game.W * Game.H - 500, "sand was collected"); Assert.Greater(peak, .05f, "silent"); Assert.Less(clipped, n / 1000, "crackles");
        }
    }
}
