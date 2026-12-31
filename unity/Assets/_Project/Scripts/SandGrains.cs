using System;
using System.Collections.Generic;
using UnityEngine;

namespace SandTilt
{
    /// <summary>All loose grains, drawn as little cubes in one mesh and one draw call.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SandGrains : MonoBehaviour
    {
        struct Grain
        {
            public Vector3 P, V; public Quaternion R; public Vector3 Axis; public float Size, Age, Life, Floor; public Color C;
            public bool Homing; public Vector3 From; public Bucket Into; public Action Landed;
        }

        const int Max = 900;
        readonly List<Grain> grains = new List<Grain>(Max);
        Mesh mesh; Vector3[] verts, normals; Color[] colors;
        static readonly Vector3[] Sides = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        /// <summary>Called when a loose grain hits its floor.</summary>
        public Action Bounced;
        public int Count => grains.Count;
        public void Clear() => grains.Clear();

        void Build()
        {
            verts = new Vector3[Max * 24]; normals = new Vector3[Max * 24]; colors = new Color[Max * 24];
            var tris = new int[Max * 36]; int[] quad = { 0, 1, 2, 2, 1, 3 };
            for (int i = 0; i < Max * 6; i++) for (int k = 0; k < 6; k++) tris[i * 6 + k] = i * 4 + quad[k];
            mesh = new Mesh { name = "Grains", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic(); mesh.vertices = verts; mesh.normals = normals; mesh.colors = colors; mesh.triangles = tris;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static Color Shade(Color c) { c = c.linear * UnityEngine.Random.Range(.75f, 1.3f); c.a = 1f; return c; }

        /// <summary>A grain that falls from the picture and curves into a bucket.</summary>
        public void Pour(Vector3 from, Bucket into, Color color, Action landed, float size = .07f)
        {
            if (grains.Count >= Max) { landed?.Invoke(); return; }
            grains.Add(new Grain { P = from, From = from, R = UnityEngine.Random.rotation, Axis = UnityEngine.Random.onUnitSphere, Size = size, Life = UnityEngine.Random.Range(.3f, .42f), C = Shade(color), Homing = true, Into = into, Landed = landed });
        }

        public void Burst(Vector3 at, int count, Color color, float speed, float up, float size, float life, float floor)
        {
            for (int i = 0; i < count && grains.Count < Max; i++)
            {
                Vector3 d = UnityEngine.Random.onUnitSphere; d.y = Mathf.Abs(d.y);
                grains.Add(new Grain { P = at + d * UnityEngine.Random.Range(.1f, Mathf.Min(.5f, speed * .09f)), V = d * speed * UnityEngine.Random.Range(.35f, 1f) + Vector3.up * up, R = UnityEngine.Random.rotation, Axis = d, Size = size * UnityEngine.Random.Range(.7f, 1.2f), Life = life * UnityEngine.Random.Range(.7f, 1.2f), Floor = floor, C = Shade(color) });
            }
        }

        public void Tick(float dt)
        {
            if (mesh == null) Build();
            for (int i = grains.Count - 1; i >= 0; i--)
            {
                var g = grains[i]; g.Age += dt; g.R = Quaternion.AngleAxis(540f * dt, g.Axis) * g.R;
                if (g.Homing)
                {
                    float t = g.Age / g.Life; Vector3 to = g.Into.Position + Vector3.up * g.Into.SandLevel;
                    if (t >= 1f) { g.Landed?.Invoke(); RemoveAt(i); continue; }
                    // Falls faster and faster, and drifts to the middle of the bucket as it goes.
                    float side = Ease.Smooth(t); g.P = new Vector3(Mathf.Lerp(g.From.x, to.x + (g.From.x - to.x) * .35f, side), Mathf.Lerp(g.From.y, to.y, t * t), Mathf.Lerp(g.From.z, to.z, side));
                }
                else
                {
                    g.V.y -= 14f * dt; g.P += g.V * dt;
                    if (g.P.y < g.Floor + g.Size / 2f && g.V.y < 0f) { if (g.V.y < -1.5f) Bounced?.Invoke(); g.P.y = g.Floor + g.Size / 2f; g.V = new Vector3(g.V.x * .55f, -g.V.y * .35f, g.V.z * .55f); }
                    if (g.Age > g.Life) { RemoveAt(i); continue; }
                }
                grains[i] = g;
            }
            Draw();
        }

        void RemoveAt(int i) { grains[i] = grains[grains.Count - 1]; grains.RemoveAt(grains.Count - 1); }

        void Draw()
        {
            int v = 0;
            foreach (var g in grains)
            {
                float left = g.Homing ? 1f : Mathf.Clamp01((g.Life - g.Age) / .25f), h = g.Size / 2f * left;
                foreach (var side in Sides)
                {
                    Vector3 n = g.R * side, a = g.R * new Vector3(side.y, side.z, side.x) * h, b = Vector3.Cross(n, a), c = g.P + n * h;
                    verts[v] = c - a - b; verts[v + 1] = c + a - b; verts[v + 2] = c - a + b; verts[v + 3] = c + a + b;
                    for (int k = 0; k < 4; k++) { normals[v + k] = n; colors[v + k] = g.C; }
                    v += 4;
                }
            }
            for (int i = v; i < lastUsed; i++) verts[i] = Vector3.zero;
            lastUsed = v;
            mesh.vertices = verts; mesh.normals = normals; mesh.colors = colors;
        }
        int lastUsed;
    }
}
