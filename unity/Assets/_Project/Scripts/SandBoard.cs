using SandTilt.Rules;
using UnityEngine;

namespace SandTilt
{
    /// <summary>The framed picture. It shows the falling sand while playing and the living picture after a win.</summary>
    public class SandBoard
    {
        public const float Cell = .082f, Wide = Game.W * Cell, High = Game.H * Cell;
        const float Burst = .52f, Beat = .227f, Flight = .34f;
        /// <summary>Seconds after the burst when the three layers and finally the hero hit the frame.</summary>
        public static readonly float[] Hits = { Burst + Flight + .05f, Burst + Beat + Flight + .05f, Burst + 2 * Beat + Flight + .05f, Burst + 3 * Beat + .16f + Flight };

        public readonly Transform Root; public PictureLife Life = PictureLife.Still; public float WinClock = -1f;
        /// <summary>Photo tests turn painting off for the frames nobody sees.</summary>
        public bool Paint = true;
        readonly Material material, swirl; readonly Texture2D sand, picture; GameObject cloud; PicturePainter painter;
        readonly Color32[] sandPixels = new Color32[Game.W * Game.H], pixels = new Color32[PicturePainter.Width * PicturePainter.Height];
        readonly byte[] shades = new byte[Game.W * Game.H], shimmer = new byte[PicturePainter.Width * PicturePainter.Height];
        readonly Color32[] kinds = new Color32[5]; readonly Color32[] paints; readonly float[] late = new float[64 * 48];
        float lastPaint;

        static Color32 Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

        /// <summary>The colour of every paint code.</summary>
        public static Color32[] Paints(ToyPalette palette) => new Color32[] { default, palette.Of((ToyColor)0), Hex(0x86ece6), Hex(0x15868f), palette.Of((ToyColor)1), Hex(0xffeaa6), palette.Of((ToyColor)2), Hex(0xff9d87), palette.Of((ToyColor)3), Hex(0xa98bf0), Hex(0xfff3d6), Hex(0x3a1c4d) };

        public SandBoard(Transform parent, ToyPalette palette)
        {
            paints = Paints(palette); for (int k = 1; k < 5; k++) kinds[k] = palette.Of((ToyColor)(k - 1));
            Root = Props.Node("Picture", parent);
            sand = Texture(Game.W, Game.H); picture = Texture(PicturePainter.Width, PicturePainter.Height);
            material = new Material(palette.Picture) { hideFlags = HideFlags.DontSave }; swirl = new Material(palette.Swirl) { hideFlags = HideFlags.DontSave };
            Props.Place(palette.Frame, Root).Find("Sand").GetComponent<Renderer>().sharedMaterial = material;
        }

        static Texture2D Texture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };

        GameObject BuildCloud()
        {
            const int w = 64, h = 48; float s = Wide / w; var sides = new[] { Vector3.back, Vector3.forward, Vector3.up, Vector3.down, Vector3.left, Vector3.right }; int n = w * h * 24, v = 0, t = 0;
            var corner = new Vector3[n]; var normal = new Vector3[n]; var color = new Color[n]; var home = new Vector3[n]; var seed = new Vector3[n]; var tris = new int[w * h * 36];
            var rnd = new System.Random(5);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int code = painter.Paint(x * 2 + 1, y * 2 + 1, PictureLife.Still); Color c = ((Color)paints[code]).linear * (.85f + .3f * (float)rnd.NextDouble());
                    var at = new Vector3((x + .5f) * s - Wide / 2f, High / 2f - (y + .5f) * s, -.03f); var r = new Vector3(painter.Layer(x * 2 + 1, y * 2 + 1, code), late[y * w + x] = (float)rnd.NextDouble(), (float)rnd.NextDouble());
                    foreach (var d in sides)
                    {
                        Vector3 a = new Vector3(d.y, d.z, d.x) * s / 2f, b = Vector3.Cross(d, a), o = d * s / 2f;
                        for (int k = 0; k < 4; k++) { corner[v + k] = o + (k % 2 == 0 ? -a : a) + (k < 2 ? -b : b); normal[v + k] = d; color[v + k] = c; home[v + k] = at; seed[v + k] = r; }
                        tris[t++] = v; tris[t++] = v + 1; tris[t++] = v + 2; tris[t++] = v + 2; tris[t++] = v + 1; tris[t++] = v + 3; v += 4;
                    }
                }
            var m = new Mesh { name = "Swirl", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = corner, normals = normal, colors = color };
            m.SetUVs(0, home); m.SetUVs(1, seed); m.triangles = tris; m.bounds = new Bounds(Vector3.zero, Vector3.one * 40f);
            var holder = Props.Node("Swirl", Root).gameObject; holder.AddComponent<MeshFilter>().sharedMesh = m; var show = holder.AddComponent<MeshRenderer>(); show.sharedMaterial = swirl; show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return holder;
        }

        public void Begin(Game game)
        {
            if (painter != game.Level.Picture) { if (cloud != null) Drop(cloud); painter = game.Level.Picture; cloud = BuildCloud(); } cloud.SetActive(false);
            WinClock = -1f; Life = PictureLife.Still; material.mainTexture = sand;
            for (int i = 0; i < shades.Length; i++) shades[i] = (byte)Random.Range(0, 44); for (int i = 0; i < shimmer.Length; i++) shimmer[i] = (byte)Random.Range(0, 26);
            game.Moved = (from, to) => shades[to] = shades[from];
        }

        static void Drop(GameObject o) { var m = o.GetComponent<MeshFilter>().sharedMesh; if (Application.isPlaying) { Object.Destroy(m); Object.Destroy(o); } else { Object.DestroyImmediate(m); Object.DestroyImmediate(o); } }

        static byte Clamp(float v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v);
        static Color32 Shade(Color32 c, float add, float times = 1f) => new Color32(Clamp((c.r + add) * times), Clamp((c.g + add) * times), Clamp((c.b + add) * times), 255);

        /// <summary>drop: how far each column still hangs above its place, in rows. blocking: colours that lost the game, lit up while the rest goes dark.</summary>
        public void ShowSand(Game game, int[] drop, int blocking, float blockClock)
        {
            if (!Paint) return;
            float pulse = blocking == 0 ? 0f : .5f + .5f * Mathf.Sin(blockClock * 9f - 1.5f), fade = Mathf.Min(1f, blockClock * 4f);
            for (int y = 0; y < Game.H; y++)
                for (int x = 0; x < Game.W; x++)
                {
                    int row = y + (drop == null ? 0 : drop[x]), i = row * Game.W + x, o = (Game.H - 1 - y) * Game.W + x, k = row < Game.H ? game.Grid[i] : 0;
                    if (k == 0) { sandPixels[o] = default; continue; }
                    bool stuck = (blocking >> k & 1) == 1;
                    sandPixels[o] = Shade(kinds[k], shades[i] - 22 + (stuck ? 70f * pulse * fade : 0f), blocking == 0 || stuck ? 1f : 1f - .68f * fade);
                }
            sand.SetPixels32(sandPixels); sand.Apply(false);
        }

        public void BeginWin(Vector3 burst)
        {
            WinClock = 0f; lastPaint = -1f; Life = new PictureLife { Face = true }; material.mainTexture = picture; cloud.SetActive(true); swirl.SetVector("_From", Root.InverseTransformPoint(burst));
        }

        public void TickWin(float dt)
        {
            WinClock += dt; Life.Time += dt; swirl.SetFloat("_Clock", WinClock); bool done = WinClock > Hits[3]; if (done && cloud.activeSelf) cloud.SetActive(false);
            if (!Paint || WinClock - lastPaint < 1f / 32f) return; lastPaint = WinClock; // the finished picture moves gently: 30 pictures a second are enough
            for (int y = 0, i = 0; y < PicturePainter.Height; y++)
                for (int x = 0; x < PicturePainter.Width; x++, i++)
                {
                    int o = (PicturePainter.Height - 1 - y) * PicturePainter.Width + x; int code;
                    if (done) code = painter.Paint(x, y, Life);
                    else
                    {
                        // A place fills in when its grain lands. The hero and its friend are left out until their own moment.
                        int hx = x / 2 * 2 + 1, hy = y / 2 * 2 + 1, home = painter.Paint(hx, hy, PictureLife.Still); float land = Burst + painter.Layer(hx, hy, home) * Beat + late[y / 2 * 64 + x / 2] * .05f + Flight;
                        if (WinClock < land) { pixels[o] = default; continue; } code = painter.Paint(x, y, Life);
                    }
                    pixels[o] = Shade(paints[code], shimmer[i] - 13);
                }
            picture.SetPixels32(pixels); picture.Apply(false);
        }

        /// <summary>A point of the 128 x 96 picture, in the world.</summary>
        public Vector3 PointOf(float x, float y) => Root.TransformPoint(new Vector3((x / PicturePainter.Width - .5f) * Wide, (.5f - y / PicturePainter.Height) * High, -.1f));
    }
}
