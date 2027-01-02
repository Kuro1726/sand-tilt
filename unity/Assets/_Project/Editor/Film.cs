using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using SandTilt.Rules;
using UnityEditor.SceneManagement;
using UnityEngine;
using Random = UnityEngine.Random;

namespace SandTilt.EditorTools
{
    /// <summary>
    /// Films the real game at 60 frames a second, without dropping any. Args: -film "name|w|h|level|player|seed|frames between taps|from-to,from-to;..." -out dir.
    /// Next to every film goes name.txt: what was heard, touched and poured on which frame, so the sound can be mixed in exact time. Without ranges only the text is written.
    /// </summary>
    public static class Film
    {
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i < 0 ? null : a[i + 1]; }

        public static void Run()
        {
            foreach (var job in Arg("-film").Split(';')) Shoot(job.Split('|'), Arg("-out"));
            UnityEngine.Debug.Log("FILM DONE");
        }

        static void Shoot(string[] p, string folder)
        {
            string name = p[0]; int w = int.Parse(p[1]), h = int.Parse(p[2]), level = int.Parse(p[3]), seed = int.Parse(p[5]), pause = int.Parse(p[6]);
            var ranges = new List<(int From, int To)>(); if (p[7] != "") foreach (var r in p[7].Split(',')) { var k = r.Split('-'); ranges.Add((int.Parse(k[0]), int.Parse(k[1]))); }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity"); var view = UnityEngine.Object.FindObjectOfType<GameView>();
            var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; var photo = new Texture2D(w, h, TextureFormat.RGB24, false);
            view.View.targetTexture = target; view.View.aspect = w / (float)h; view.LevelIndex = level; view.Album = (1 << level) - 1 | 1; view.Told = 3;
            UnityEngine.Localization.Settings.LocalizationSettings.InitializationOperation.WaitForCompletion(); Language.Use("en");
            Random.InitState(seed); int f = 0, end = -1, used = -1, taps = 0, last = ranges.Count > 0 ? ranges[ranges.Count - 1].To : 60 * 200;
            using (var log = new StreamWriter(Path.Combine(folder, name + ".txt")))
            {
                string N(float x) => x.ToString("0.###", CultureInfo.InvariantCulture);
                Sounds.Heard = (cue, volume, pitch) => log.WriteLine($"{f} cue {cue} {N(volume)} {N(pitch)}"); Sounds.Poured = share => log.WriteLine($"{f} grain {N(share)}");
                view.Build(); Canvas.ForceUpdateCanvases(); Process film = null; Stream pipe = null; int part = -1;
                for (; f <= last && (ranges.Count > 0 || end < 0 || f < end + 480); f++)
                {
                    if (f % pause == pause - 1 && view.Game.State == GameState.Play)
                    {
                        Pail b = null; if (p[4] == "careful") b = CarefulPlayer.Choose(view.Game); else { var c = view.Game.Choices(); if (c.Count > 0) b = c[taps++ * 7 % c.Count]; }
                        if (b != null) { Vector3 at = view.View.WorldToViewportPoint(new Vector3((b.Column - 2) * 1.3f, .35f, (2 - b.Row) * 1.34f)); log.WriteLine($"{f} touch {N(at.x)} {N(1f - at.y)}"); view.Press(b); }
                    }
                    int now = ranges.FindIndex(r => f >= r.From && f <= r.To);
                    view.Board.Paint = now >= 0 || f % 8 == 0; view.Tick(1f / 60f); view.Hud.TickPanel(1f / 60f);
                    if (view.Game.Used != used) { used = view.Game.Used; log.WriteLine($"{f} used {used}"); }
                    if (end < 0 && view.Game.State != GameState.Play) { end = f; log.WriteLine($"{f} end {view.Game.State}"); }
                    if (now != part)
                    {
                        if (film != null) { pipe.Close(); film.WaitForExit(); film = null; } part = now;
                        if (now >= 0)
                        {
                            string file = Path.Combine(folder, $"{name}_{ranges[now].From}.mp4");
                            film = Process.Start(new ProcessStartInfo("ffmpeg", $"-v error -y -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r 60 -i - -vf vflip,scale=out_color_matrix=bt709:out_range=tv -c:v libx264 -preset veryfast -crf 12 -g 15 -pix_fmt yuv420p -colorspace bt709 -color_primaries bt709 -color_trc bt709 \"{file}\"") { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true }); pipe = film.StandardInput.BaseStream;
                        }
                    }
                    if (film == null) continue;
                    Canvas.ForceUpdateCanvases(); view.View.Render(); RenderTexture.active = target; photo.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = null;
                    var raw = photo.GetRawTextureData(); pipe.Write(raw, 0, w * h * 3);
                }
                if (film != null) { pipe.Close(); film.WaitForExit(); }
            }
            Sounds.Heard = null; Sounds.Poured = null; view.View.targetTexture = null; UnityEngine.Object.DestroyImmediate(photo); UnityEngine.Debug.Log($"FILM {name} DONE at frame {f}, round over at {end}");
        }
    }
}
