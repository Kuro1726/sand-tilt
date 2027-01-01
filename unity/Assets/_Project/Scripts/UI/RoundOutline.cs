using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>An even outline around a text. Unity's own Outline draws four copies on the diagonals, which leaves notches on small letters; this one goes all the way round.</summary>
    public class RoundOutline : BaseMeshEffect
    {
        public Color32 Color = new Color32(0, 0, 0, 255); [Range(0f, 12f)] public float Width = 2.5f; [Range(6, 24)] public int Copies = 12;
        static readonly List<UIVertex> from = new List<UIVertex>(), to = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return; from.Clear(); to.Clear(); mesh.GetUIVertexStream(from);
            for (int i = 0; i < Copies; i++)
            {
                float a = i * Mathf.PI * 2f / Copies; var shift = new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * Width;
                foreach (var v in from) { var c = v; c.position += shift; var ink = Color; ink.a = (byte)(ink.a * v.color.a / 255); c.color = ink; to.Add(c); }
            }
            to.AddRange(from); mesh.Clear(); mesh.AddUIVertexTriangleStream(to);
        }
    }
}
