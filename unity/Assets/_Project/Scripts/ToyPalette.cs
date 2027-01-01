using UnityEngine;

namespace SandTilt
{
    public enum ToyColor { Teal, Yellow, Red, Purple }

    /// <summary>Every colour, material and model in one asset, so the look can be tuned in one place.</summary>
    public class ToyPalette : ScriptableObject
    {
        public Color[] Colors;
        public Material[] PlasticMaterials, SandMaterials;
        public Material Ink, White, Mouth, Tongue, Tray, Cell, Cream, Belt, BeltPad, Tunnel, Grains, Gold, Steel, Ice, IceEdge, Ground, Lamp, Warning, Picture, Swirl, Outline, Ring, RingEdge;
        [Header("Models")] public Bucket[] Buckets; public Table Table; public Transform Wall, Key, Frame; public IceBlock IceBlock; public Padlock Padlock;

        public Material Plastic(ToyColor c) => PlasticMaterials[(int)c];
        public Material Sand(ToyColor c) => SandMaterials[(int)c];
        public Color Of(ToyColor c) => Colors[(int)c];
    }
}
