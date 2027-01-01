using System;
using System.IO;
using SandTilt.Rules;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SandTilt.EditorTools
{
    /// <summary>Plays the sample at 60 steps a second and photographs it. Args: -shots "name|w|h|t1,t2|presses" -out dir</summary>
    public static class Shots
    {
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i < 0 ? null : a[i + 1]; }

        // "3,9,20" or every frame of "0-300".
        static int[] Frames(string s)
        {
            var r = s.Split('-');
            if (r.Length < 2) return Array.ConvertAll(s.Split(','), int.Parse);
            int from = int.Parse(r[0]); var all = new int[int.Parse(r[1]) - from + 1];
            for (int i = 0; i < all.Length; i++) all[i] = from + i;
            return all;
        }

        public static void Run()
        {
            foreach (var job in Arg("-shots").Split(';'))
            {
                var p = job.Split('|'); int w = int.Parse(p[1]), h = int.Parse(p[2]);
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/BucketSample.unity");
                var stage = UnityEngine.Object.FindObjectOfType<BucketStage>(); stage.PlayAlone = false;
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                stage.View.targetTexture = rt; stage.View.aspect = w / (float)h; stage.Build();
                // Each press is "frame:bucket".
                var presses = p[4].Split(','); var frames = Frames(p[3]); int done = 0;
                for (int f = 0; done < frames.Length; f++)
                {
                    foreach (var x in presses) { var k = x.Split(':'); if (int.Parse(k[0]) == f) stage.Press(int.Parse(k[1])); }
                    stage.Tick(1f / 60f);
                    if (f != frames[done]) continue;
                    stage.View.Render(); RenderTexture.active = rt;
                    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                    File.WriteAllBytes(Path.Combine(Arg("-out"), p[0] + "_" + frames[done].ToString("0000") + ".png"), t.EncodeToPNG());
                    RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(t); done++;
                }
                stage.View.targetTexture = null;
            }
            Debug.Log("SHOTS DONE");
        }

        /// <summary>Photographs the loading screen. Args: -shots "name|w|h|frames"; the bar is full at frame 80.</summary>
        public static void Loading()
        {
            foreach (var job in Arg("-shots").Split(';'))
            {
                var p = job.Split('|'); int w = int.Parse(p[1]), h = int.Parse(p[2]); EditorSceneManager.OpenScene(UiSetup.LoadingPath); var l = UnityEngine.Object.FindObjectOfType<LoadingScreen>(); var cam = UnityEngine.Object.FindObjectOfType<Camera>();
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.aspect = w / (float)h; l.Canvas.renderMode = RenderMode.ScreenSpaceCamera; l.Canvas.worldCamera = cam; l.Canvas.planeDistance = 10f; Canvas.ForceUpdateCanvases(); cam.Render();
                var frames = Frames(p[3]); for (int f = 0; f <= frames[frames.Length - 1]; f++)
                {
                    l.Show(1f / 60f, Mathf.Clamp01(f / 80f)); if (Array.IndexOf(frames, f) < 0) continue; Canvas.ForceUpdateCanvases(); cam.Render(); RenderTexture.active = rt;
                    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes(Path.Combine(Arg("-out"), p[0] + "_" + f.ToString("00000") + ".png"), t.EncodeToPNG()); RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(t);
                }
                cam.targetTexture = null;
            }
            Debug.Log("SHOTS DONE");
        }

        // Tries other colours for one photo without saving them: "Ground=f0dcb8,Cell=ffffff".
        static System.Collections.Generic.List<(Material, string, Color)> Try(ToyPalette palette, string looks)
        {
            var before = new System.Collections.Generic.List<(Material, string, Color)>();
            foreach (var look in looks.Split(','))
            {
                var k = look.Split('='); ColorUtility.TryParseHtmlString("#" + k[1], out var c); var m = (Material)typeof(ToyPalette).GetField(k[0]).GetValue(palette); string slot = k[0] == "Picture" ? "_Back" : "_BaseColor"; before.Add((m, slot, m.GetColor(slot))); m.SetColor(slot, c);
            }
            return before;
        }

        /// <summary>Plays the real game and photographs it. Args: -shots "name|w|h|level|player|frames|colours to try". Players: careful, bump (any open bucket), none.</summary>
        public static void Play()
        {
            foreach (var job in Arg("-shots").Split(';'))
            {
                var p = job.Split('|'); int w = int.Parse(p[1]), h = int.Parse(p[2]);
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity"); var view = UnityEngine.Object.FindObjectOfType<GameView>();
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                view.View.targetTexture = rt; view.View.aspect = w / (float)h; view.LevelIndex = int.Parse(p[3]); view.Album = (1 << view.LevelIndex) - 1; UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.WaitForCompletion(); Language.Use(Arg("-language") ?? "en"); var before = p.Length > 6 ? Try(view.Palette, p[6]) : null; view.Build(); Canvas.ForceUpdateCanvases();
                // Besides frame numbers: "end+30" is 30 frames after the round is decided.
                var want = new System.Collections.Generic.List<string>(p[5].Split(',')); int end = -1, key = -1, limit = 60 * 200, taps = 0; Pail holder = null; foreach (var b in view.Game.InTray()) if (b.HasKey) holder = b;
                if (p[4] == "panel" || p[4] == "levels") { view.Hud.Panel.Show(); view.Hud.Panel.Turn(p[4] == "levels"); view.Hud.TickPanel(0f); }
                // "hole" pretends the phone has a camera hole; "off" shows the three switches turned off.
                if (p[4] == "hole") { view.TestInset = .045f; var safe = view.Hud.GetComponentInChildren<SafeArea>(); safe.enabled = false; var area = (RectTransform)safe.transform; area.anchorMin = Vector2.zero; area.anchorMax = new Vector2(1f, 1f - view.TestInset); area.offsetMin = area.offsetMax = Vector2.zero; }
                bool picked = false; if (p[4] == "off") { view.Hud.Panel.Show(); foreach (var t in view.Hud.Panel.GetComponentsInChildren<ToyToggle>()) t.Flip(false); }
                for (int f = 0; f < limit && want.Count > 0; f++)
                {
                    if (f % 45 == 40 && view.Game.State == GameState.Play)
                    {
                        Pail b = null; if (p[4] == "careful") b = CarefulPlayer.Choose(view.Game); else if (p[4] == "bump" || p[4] == "pick" || p[4] == "peek") { var c = view.Game.Choices(); if (c.Count > 0) b = c[taps++ * 7 % c.Count]; }
                        if (b != null) view.Press(b);
                    }
                    // "pick" loses a round and then opens the level page from the card.
                    if (p[4] == "pick" && end >= 0 && f == end + 200 && !picked) { picked = true; view.Hud.End.Small.onClick.Invoke(); }
                    // "peek" loses a round and then puts the card away.
                    if (p[4] == "peek" && end >= 0 && f == end + 200 && !picked) { picked = true; view.Hud.End.Tab.onClick.Invoke(); }
                    // "key+30" is 30 frames after the bucket with the key is full.
                    if (key < 0 && holder != null && holder.Count >= holder.Capacity) key = f;
                    string name = f.ToString(), after = end >= 0 ? "end+" + (f - end) : "", unlocked = key >= 0 ? "key+" + (f - key) : ""; bool photo = want.Contains(name) || want.Contains(after) || want.Contains(unlocked);
                    // Drawing the sand is slow here, so not every frame. The round holds still for a few frames after a hit and draws nothing then: a fresh picture must already be there.
                    view.Board.Paint = photo || f % 8 == 0; view.Tick(1f / 60f); view.Hud.TickPanel(1f / 60f); if (end < 0 && view.Game.State != GameState.Play) { end = f; Debug.Log($"ROUND DONE {p[0]} {view.Game.State} at {f / 60f:0.0}s"); }
                    if (!photo) continue; want.Remove(name); want.Remove(after); want.Remove(unlocked);
                    Canvas.ForceUpdateCanvases(); view.View.Render(); RenderTexture.active = rt;
                    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply();
                    File.WriteAllBytes(Path.Combine(Arg("-out"), p[0] + "_" + f.ToString("00000") + ".png"), t.EncodeToPNG()); RenderTexture.active = null; UnityEngine.Object.DestroyImmediate(t);
                }
                if (before != null) foreach (var (m, slot, c) in before) m.SetColor(slot, c);
                view.View.targetTexture = null;
            }
            Debug.Log("SHOTS DONE");
        }
    }
}
