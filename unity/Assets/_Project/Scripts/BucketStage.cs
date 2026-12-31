using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SandTilt
{
    /// <summary>
    /// The sample scene: four sleeping buckets, a belt, and the bottom edge of the sand picture.
    /// Tap once to wake a bucket, tap again to send it to the belt. Left alone, it plays by itself.
    /// </summary>
    public class BucketStage : MonoBehaviour
    {
        public ToyPalette Palette;
        public Camera View;
        public bool PlayAlone = true;

        const float BeltZ = 2.25f, BeltTop = .42f, PourY = 2.75f, PourZ = 2.75f, Pitch = 1.42f, CameraPitch = 42f;
        readonly Bucket[] buckets = new Bucket[4];
        readonly bool[] busy = new bool[4], ready = new bool[4];
        readonly List<Stack<IEnumerator>> running = new List<Stack<IEnumerator>>();
        Transform belt, picture; SandGrains grains;
        Spring sag = new Spring(330, 9), kickX = new Spring(260, 13), kickY = new Spring(260, 13);
        float delta, hold, idle; int next; Vector3 eye; Vector2 lastSize;

        void Awake() { Application.targetFrameRate = 60; if (buckets[0] == null) Build(); }
        void Update()
        {
            if (Input.GetMouseButtonDown(0)) Tap(Input.mousePosition);
            Tick(Mathf.Min(Time.deltaTime, 1f / 20f));
        }

        // ---- scenery
        Transform Slab(string name, Vector3 at, Vector3 size, float corner, float bevel, Material m, Transform parent = null)
        {
            var o = new GameObject(name) { hideFlags = HideFlags.DontSave }; o.transform.SetParent(parent != null ? parent : transform, false); o.transform.localPosition = at;
            o.AddComponent<MeshFilter>().sharedMesh = ToyMesh.Slab(name, size.x, size.z, size.y, corner, bevel); o.AddComponent<MeshRenderer>().sharedMaterial = m;
            return o.transform;
        }

        static float Column(int i) => (i - 1.5f) * Pitch;

        public void Build()
        {
            Random.InitState(7);
            Slab("Tray edge", new Vector3(0, -.32f, 0), new Vector3(Pitch * 4 + .5f, .3f, Pitch + .5f), .34f, .08f, Palette.Cream);
            Slab("Tray", new Vector3(0, -.16f, 0), new Vector3(Pitch * 4 + .26f, .15f, Pitch + .26f), .26f, .02f, Palette.Tray);
            for (int i = 0; i < 4; i++) Slab("Cell", new Vector3(Column(i), -.02f, 0), new Vector3(Pitch - .08f, .02f, Pitch - .08f), .2f, .01f, Palette.Cell);

            belt = new GameObject("Belt") { hideFlags = HideFlags.DontSave }.transform; belt.SetParent(transform, false); belt.localPosition = new Vector3(0, 0, BeltZ);
            Slab("Belt body", new Vector3(0, .1f, 0), new Vector3(6.9f, BeltTop - .12f, 1.25f), .1f, .06f, Palette.Belt, belt);
            for (int i = -5; i <= 5; i++) Slab("Pad", new Vector3(i * .66f, BeltTop - .03f, 0), new Vector3(.46f, .03f, 1.02f), .1f, .015f, Palette.BeltPad, belt);
            foreach (float s in new[] { -1f, 1f }) Slab("Tunnel", new Vector3(s * 3.45f, 0, BeltZ), new Vector3(.75f, 1.55f, 1.6f), .2f, .16f, Palette.Tunnel);

            picture = new GameObject("Picture") { hideFlags = HideFlags.DontSave }.transform; picture.SetParent(transform, false);
            picture.localPosition = new Vector3(0, PourY, PourZ); picture.localRotation = Quaternion.Euler(CameraPitch, 0, 0); // square to the camera
            grains = new GameObject("Grains", typeof(SandGrains)) { hideFlags = HideFlags.DontSave }.GetComponent<SandGrains>(); grains.transform.SetParent(transform, false);
            grains.GetComponent<MeshRenderer>().sharedMaterial = Palette.Grains;
            BuildPicture();

            for (int i = 0; i < 4; i++)
            {
                buckets[i] = Bucket.Create(transform, (ToyColor)i, Palette, i * 1.37f + .6f); buckets[i].gameObject.hideFlags = HideFlags.DontSave;
                buckets[i].Position = new Vector3(Column(i), 0, 0);
            }
            Tick(0f);
        }

        // The lowest rows of the sand picture, held by a cream frame. Same square grains as the web version.
        void BuildPicture()
        {
            Slab("Frame bottom", new Vector3(0, -.12f, .12f), new Vector3(5.66f, .26f, .5f), .1f, .07f, Palette.Cream, picture);
            foreach (float s in new[] { -1f, 1f }) Slab("Frame side", new Vector3(s * 2.72f, -.12f, .12f), new Vector3(.24f, 4.9f, .5f), .1f, .07f, Palette.Cream, picture);
            Slab("Frame top", new Vector3(0, 4.58f, .12f), new Vector3(5.66f, .26f, .5f), .1f, .07f, Palette.Cream, picture);
            const int w = 52, h = 44; const float z = .1f;
            var vs = new List<Vector3>(); var ns = new List<Vector3>(); var cs = new List<Color>(); var ts = new List<int>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float wave = 13f + 2f * Mathf.Sin(x * .17f) + Mathf.Sin(x * .41f), dune = 25f + 4f * Mathf.Sin(x * .09f + 1f);
                    var c = Palette.Of(y < wave ? ToyColor.Teal : y < dune ? ToyColor.Yellow : ToyColor.Purple).linear * Random.Range(.82f, 1.14f); c.a = 0f;
                    var p = new Vector3((x - w / 2f + .5f) * z, 0.14f + (y + .5f) * z, Random.Range(0f, .035f));
                    foreach (var n in new[] { Vector3.back, Vector3.up })
                    {
                        Vector3 a = Vector3.right * z / 2f, b = Vector3.Cross(n, a), o = p + n * z / 2f; int s = vs.Count;
                        vs.Add(o - a - b); vs.Add(o + a - b); vs.Add(o - a + b); vs.Add(o + a + b);
                        for (int k = 0; k < 4; k++) { ns.Add(n); cs.Add(c); }
                        ts.AddRange(new[] { s, s + 1, s + 2, s + 2, s + 1, s + 3 });
                    }
                }
            var mesh = new Mesh { name = "Picture", hideFlags = HideFlags.DontSave }; mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetColors(cs); mesh.SetTriangles(ts, 0); mesh.RecalculateBounds();
            var part = new GameObject("Sand") { hideFlags = HideFlags.DontSave }; part.transform.SetParent(picture, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh; part.AddComponent<MeshRenderer>().sharedMaterial = Palette.Grains;
        }

        // ---- running
        public void Tick(float dt)
        {
            if (hold > 0f) { hold -= dt; dt *= .05f; }
            delta = dt; idle += dt;
            if (PlayAlone && idle > 1.6f && running.Count == 0) { idle = .7f; if (!ready[next]) Press(next); else { Press(next); next = (next + 1) % 4; } }
            for (int i = running.Count - 1; i >= 0; i--) if (!Advance(running[i])) running.RemoveAt(i);
            sag.Step(dt); kickX.Step(dt); kickY.Step(dt); belt.localPosition = new Vector3(0, sag.X, BeltZ);

            Bucket star = null; for (int i = 0; i < 4; i++) if (busy[i] && ready[i]) star = buckets[i];
            foreach (var b in buckets)
            {
                b.LookAt = star != null && star != b ? star.Position + Vector3.up * .5f : new Vector3(b.Position.x * .6f, PourY, PourZ);
                b.Tick(dt);
            }
            grains.Tick(dt); Frame();
        }

        void Frame()
        {
            // Fit the whole tray by width on a phone, by height on a wide screen.
            float wide = Pitch * 4 + .95f, half = Mathf.Tan(View.fieldOfView * Mathf.Deg2Rad / 2f), away = Mathf.Max(wide / 2f / (half * View.aspect), 5.3f / half);
            View.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            View.transform.position = new Vector3(0f, 2.75f, 2.4f) - View.transform.forward * away + View.transform.right * kickX.X * .01f + View.transform.up * kickY.X * .01f;
        }

        static bool Advance(Stack<IEnumerator> s)
        {
            while (s.Count > 0) { if (!s.Peek().MoveNext()) { s.Pop(); continue; } if (s.Peek().Current is IEnumerator inner) { s.Push(inner); continue; } return true; }
            return false;
        }
        void Run(IEnumerator e) { var s = new Stack<IEnumerator>(); s.Push(e); running.Add(s); }
        IEnumerator Over(float seconds, System.Action<float> step) { for (float t = 0f; t < seconds;) { t += delta; step(Mathf.Clamp01(t / seconds)); yield return null; } }
        IEnumerator Wait(float seconds) { for (float t = 0f; t < seconds; t += delta) yield return null; }

        // ---- player
        public void Tap(Vector2 screen)
        {
            idle = -4f; int best = -1; float near = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = View.WorldToScreenPoint(new Vector3(Column(i), .45f, 0)), side = View.WorldToScreenPoint(new Vector3(Column(i) + Pitch / 2f, .45f, 0));
                float d = (p - screen).magnitude; if (d < near && d < (side - p).magnitude * 1.25f) { near = d; best = i; }
            }
            if (best >= 0) Press(best);
        }

        public void Press(int i)
        {
            if (busy[i]) return;
            if (!ready[i]) Run(WakeUp(i));
            else { foreach (bool b in busy) if (b) { Run(Refuse(i)); return; } Run(Journey(i)); }
        }

        IEnumerator Refuse(int i)
        {
            var b = buckets[i]; Vector3 home = b.Position; busy[i] = true;
            yield return Over(.34f, t => b.Position = home + Vector3.right * Mathf.Sin(t * Mathf.PI * 6f) * .12f * (1f - t));
            b.Position = home; busy[i] = false;
        }

        IEnumerator WakeUp(int i)
        {
            var b = buckets[i]; busy[i] = true; b.Squash.V += 4f;
            yield return Wait(.07f);
            yield return Over(.28f, t => { b.Turn = 1f - Ease.Smooth(t); b.Position.y = Mathf.Sin(t * Mathf.PI) * .42f; });
            b.Turn = 0f; b.Position.y = 0f; b.Squash.V += 6f; b.Swing.V += 10f; Dust(b.Position, 8, 0f);
            yield return Wait(.12f); ready[i] = true; busy[i] = false;
        }

        void Dust(Vector3 at, int n, float floor) => grains.Burst(at, n, new Color(.86f, .82f, .95f), 2.4f, .6f, .06f, .4f, floor);

        IEnumerator Journey(int i)
        {
            var b = buckets[i]; busy[i] = true; b.Squash.V += 6f; b.Swing.V -= 9f;
            for (int n = 0; n < 4; n++) if (Mathf.Abs(n - i) == 1) buckets[n].Squash.V += 2.5f;
            yield return Wait(.07f);
            Vector3 from = b.Position, to = new Vector3(Mathf.Clamp(from.x * .45f, -1.2f, 1.2f), BeltTop, BeltZ);
            yield return Over(.37f, t =>
            {
                b.Position = Vector3.Lerp(from, to, Ease.Smooth(t) * .35f + Ease.Out(t) * .65f) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.05f;
                b.Stretch = .24f * Mathf.Sin(t * Mathf.PI); b.Lean = (to.x < from.x ? .4f : -.4f) * Mathf.Sin(t * Mathf.PI);
            });
            b.Position = to; b.Stretch = b.Lean = 0f; b.Squash.V += 9f; b.Big.V += 3f; b.Swing.V += 14f; sag.V -= 2.6f; kickY.V -= 90f; Dust(to, 14, BeltTop); hold = .03f;
            yield return Wait(.25f);

            const int count = 150; int sent = 0, landed = 0; float clock = 0f; int step = 0; Color c = Palette.Of(b.Color);
            while (landed < count)
            {
                clock += delta;
                for (; sent < count && sent < clock / 1.65f * count; sent++)
                    grains.Pour(new Vector3(to.x + Random.Range(-.75f, .75f), PourY - .1f, PourZ - .2f), b, c, () => landed++);
                b.Position.y = BeltTop + sag.X; b.Fill = Mathf.MoveTowards(b.Fill, landed / (float)count, delta * 1.6f); b.Mood = Mathf.Max(.15f, b.Fill);
                b.Lean = Mathf.Sin(clock * 38f) * .012f * b.Fill;
                if ((int)(b.Fill * 10f) > step) { step = (int)(b.Fill * 10f); b.Big.V += .7f; b.Swing.V += 1.5f; }
                yield return null;
            }
            b.Fill = 1f; b.Lean = 0f; b.Mood = 1.2f;
            yield return Over(.34f, t => { b.Position.y = BeltTop + sag.X; });

            yield return Over(.13f, t => { b.Scale = 1f + .16f * Ease.Out(t); b.Glow = t; });
            yield return Over(.06f, t => b.Lid = Mathf.Max(.01f, Ease.In(t)));
            b.Lid = 1f; b.Squash.V += 11f; sag.V -= 2.2f; kickY.V -= 100f; hold = .05f; Vector3 up = b.Position;
            yield return Wait(.04f);
            yield return Over(.28f, t => { b.Position = up + Vector3.up * 1.35f * Ease.Out(t); b.Spin = Ease.In(t); b.Scale = 1.16f * (1f - .2f * t); b.Glow = 1f - t * .6f; });
            grains.Burst(b.Position + Vector3.up * .45f, 230, c, 5.2f, 2.2f, .1f, 1.1f, BeltTop); kickY.V += 130f; sag.V += 1.4f;

            // Comes back asleep in its own cell, so the sample can be played again.
            b.Scale = 0f; b.Fill = b.Lid = b.Glow = b.Spin = 0f; b.Mood = 0f; b.Turn = 1f; b.Position = new Vector3(Column(i), 0, 0); ready[i] = false;
            yield return Wait(.7f);
            yield return Over(.18f, t => b.Scale = Ease.Out(t)); b.Scale = 1f; b.Squash.V += 5f; busy[i] = false; idle = .4f;
        }
    }
}
