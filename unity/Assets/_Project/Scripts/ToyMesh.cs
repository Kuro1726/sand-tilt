using System.Collections.Generic;
using UnityEngine;

namespace SandTilt
{
    /// <summary>Builds the toy shapes in code: turned shapes (like clay on a wheel), tubes and rounded slabs.</summary>
    public static class ToyMesh
    {
        public struct Corner
        {
            public Vector2 P; public float Radius, Shade;
            public Corner(float r, float y, float radius, float shade = 1f) { P = new Vector2(r, y); Radius = radius; Shade = shade; }
        }

        struct Ring { public Vector2 P, N; public float Shade; }

        static readonly List<Vector3> verts = new List<Vector3>(), normals = new List<Vector3>();
        static readonly List<Color> colors = new List<Color>();
        static readonly List<int> tris = new List<int>();

        static void Begin() { verts.Clear(); normals.Clear(); colors.Clear(); tris.Clear(); }

        static Mesh End(string name, Mesh into = null)
        {
            var m = into != null ? into : new Mesh { name = name, hideFlags = HideFlags.DontSave };
            m.Clear(); m.SetVertices(verts); m.SetNormals(normals); m.SetColors(colors); m.SetTriangles(tris, 0); m.RecalculateBounds();
            return m;
        }

        static void Vert(Vector3 p, Vector3 n, float shade) { verts.Add(p); normals.Add(n); colors.Add(new Color(shade, shade, shade, 1f)); }

        // Adds a triangle and turns it to face the same way as its normals.
        static void Tri(int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (face.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) < 0f) { int t = b; b = c; c = t; }
            tris.Add(a); tris.Add(b); tris.Add(c);
        }

        static void Quads(int start, int rows, int columns)
        {
            for (int r = 0; r < rows - 1; r++)
                for (int c = 0; c < columns - 1; c++)
                {
                    int a = start + r * columns + c, b = a + columns;
                    Tri(a, a + 1, b); Tri(a + 1, b + 1, b);
                }
        }

        /// <summary>Turns an outline around the Y axis. Each corner is rounded by its own radius.</summary>
        public static Mesh Lathe(string name, Corner[] outline, int sides = 48, int cornerSteps = 6)
        {
            var rings = new List<Ring>();
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 p = outline[i].P;
                Vector2 before = i > 0 ? (p - outline[i - 1].P).normalized : Vector2.zero;
                Vector2 after = i < outline.Length - 1 ? (outline[i + 1].P - p).normalized : Vector2.zero;
                Vector2 n0 = new Vector2(before.y, -before.x), n1 = new Vector2(after.y, -after.x);
                if (i == 0) { rings.Add(new Ring { P = p, N = n1, Shade = outline[i].Shade }); continue; }
                if (i == outline.Length - 1) { rings.Add(new Ring { P = p, N = n0, Shade = outline[i].Shade }); continue; }
                float turn = Vector2.SignedAngle(before, after), side = Mathf.Sign(turn), radius = outline[i].Radius;
                float back = radius * Mathf.Tan(Mathf.Abs(turn) * Mathf.Deg2Rad / 2f);
                Vector2 centre = p - before * back - side * radius * n0;
                for (int s = 0; s <= cornerSteps; s++)
                {
                    Vector2 n = Quaternion.Euler(0, 0, turn * s / cornerSteps) * n0;
                    rings.Add(new Ring { P = centre + side * radius * n, N = n, Shade = outline[i].Shade });
                }
            }
            Begin();
            foreach (var ring in rings)
                for (int s = 0; s <= sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, x = Mathf.Sin(a), z = -Mathf.Cos(a);
                    Vert(new Vector3(x * ring.P.x, ring.P.y, z * ring.P.x), new Vector3(x * ring.N.x, ring.N.y, z * ring.N.x), ring.Shade);
                }
            Quads(0, rings.Count, sides + 1);
            return End(name);
        }

        public static Mesh Ball(string name, int sides = 24, int rows = 12)
        {
            Begin();
            for (int r = 0; r <= rows; r++)
                for (int s = 0; s <= sides; s++)
                {
                    float b = -Mathf.PI / 2f + Mathf.PI * r / rows, a = s * Mathf.PI * 2f / sides;
                    var n = new Vector3(Mathf.Cos(b) * Mathf.Sin(a), Mathf.Sin(b), -Mathf.Cos(b) * Mathf.Cos(a));
                    Vert(n, n, 1f);
                }
            Quads(0, rows + 1, sides + 1);
            return End(name);
        }

        /// <summary>A round tube along a path, with rounded ends.</summary>
        public static Mesh Tube(string name, IList<Vector3> path, float radius, int sides = 12)
        {
            Begin();
            const int caps = 4;
            int count = path.Count, rows = 0;
            Vector3 side = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 along = (path[Mathf.Min(i + 1, count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) side = Vector3.Cross(along, Mathf.Abs(along.y) < .9f ? Vector3.up : Vector3.right);
                side = Vector3.ProjectOnPlane(side, along).normalized;
                Vector3 up = Vector3.Cross(along, side);
                int steps = i == 0 || i == count - 1 ? caps : 0;
                for (int k = 0; k <= steps; k++)
                {
                    float b = steps == 0 ? 0f : i == 0 ? -Mathf.PI / 2f * (1f - k / (float)caps) : Mathf.PI / 2f * k / caps;
                    for (int s = 0; s <= sides; s++)
                    {
                        float a = s * Mathf.PI * 2f / sides;
                        Vector3 n = (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * Mathf.Cos(b) + along * Mathf.Sin(b);
                        Vert(path[i] + n * radius, n, 1f);
                    }
                    rows++;
                }
            }
            Quads(0, rows, sides + 1);
            return End(name);
        }

        /// <summary>A flat patch between an upper and a lower line, used for the open mouth.</summary>
        public static Mesh Patch(Mesh into, IList<Vector3> upper, IList<Vector3> lower, Vector3 normal)
        {
            Begin();
            foreach (var line in new[] { upper, lower }) foreach (var p in line) Vert(p, normal, 1f);
            Quads(0, 2, upper.Count);
            return End("Patch", into);
        }

        /// <summary>Joins meshes into one and paints each part, so they cost a single draw call.</summary>
        public static Mesh Join(string name, params (Mesh mesh, Matrix4x4 place, Color color)[] parts)
        {
            Begin();
            foreach (var part in parts)
            {
                int start = verts.Count; Color tint = part.color.linear; var turn = part.place.inverse.transpose; var c = part.mesh.colors;
                foreach (var v in part.mesh.vertices) verts.Add(part.place.MultiplyPoint3x4(v));
                foreach (var n in part.mesh.normals) normals.Add(turn.MultiplyVector(n).normalized);
                foreach (var k in c) colors.Add(new Color(k.r * tint.r, k.g * tint.g, k.b * tint.b, 1f));
                foreach (int t in part.mesh.triangles) tris.Add(start + t);
            }
            return End(name);
        }

        /// <summary>A slab with rounded corners and a soft top edge. It stands on y = 0.</summary>
        public static Mesh Slab(string name, float width, float depth, float height, float corner, float bevel)
        {
            const int arc = 8, bevels = 5;
            Begin();
            int columns = 4 * (arc + 1) + 1;
            for (int row = 0; row <= bevels + 1; row++)
            {
                float b = row == 0 ? 0f : (row - 1) * Mathf.PI / 2f / bevels;
                float inset = bevel * (1f - Mathf.Cos(b)), y = row == 0 ? 0f : height - bevel + bevel * Mathf.Sin(b);
                for (int c = 0; c < columns; c++)
                {
                    int i = c % (columns - 1), quarter = i / (arc + 1);
                    float a = (quarter + (i % (arc + 1)) / (float)arc) * Mathf.PI / 2f;
                    float sx = quarter == 0 || quarter == 3 ? 1f : -1f, sz = quarter < 2 ? 1f : -1f;
                    var flat = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 p = new Vector3(sx * (width / 2f - corner), y, sz * (depth / 2f - corner)) + flat * (corner - inset);
                    Vert(p, flat * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b), 1f);
                }
            }
            Quads(0, bevels + 2, columns);
            int centre = verts.Count, last = centre - columns;
            Vert(new Vector3(0f, height, 0f), Vector3.up, 1f);
            for (int c = 0; c < columns - 1; c++) Tri(centre, last + c, last + c + 1);
            return End(name);
        }
    }
}
