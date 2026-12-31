using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SandTilt.EditorTools
{
    /// <summary>Import settings for Art/UI. Buttons and frames get borders, so they stretch without bending their corners.</summary>
    class ArtImport : AssetPostprocessor
    {
        // left, bottom, right, top in pixels
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4> { ["btn_"] = new Vector4(62, 76, 62, 62), ["panel"] = new Vector4(114, 124, 114, 112), ["plate"] = new Vector4(68, 84, 68, 68), ["bar"] = new Vector4(36, 0, 36, 0), ["bar_mask"] = new Vector4(28, 0, 28, 0) };

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Project/Art/UI/")) return; string name = Path.GetFileNameWithoutExtension(assetPath); var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.spritePixelsPerUnit = 200; t.mipmapEnabled = false; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp;
            if (name == "loading_first") t.npotScale = TextureImporterNPOTScale.None;
            foreach (var b in Borders) if (name == b.Key || b.Key.EndsWith("_") && name.StartsWith(b.Key)) t.spriteBorder = b.Value;
            var s = new TextureImporterSettings(); t.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(s);
            t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_4x4 });
        }
    }
}
