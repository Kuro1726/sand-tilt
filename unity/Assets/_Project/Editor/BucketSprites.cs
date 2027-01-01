using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace SandTilt.EditorTools
{
    /// <summary>Photographs the 3D buckets of the game into see-through pictures for the menus, so menu and game always match.</summary>
    public static class BucketSprites
    {
        const int Size = 512; const string Folder = "Assets/_Project/Art/UI/";

        [MenuItem("Sand Tilt/Bake bucket pictures")]
        public static void Run()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity"); Directory.CreateDirectory(Folder);
            var palette = AssetDatabase.LoadAssetAtPath<ToyPalette>("Assets/_Project/Settings/Palette.asset"); var cam = Object.FindObjectOfType<Camera>();
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt; cam.aspect = 1f; cam.backgroundColor = Color.clear; cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            cam.transform.rotation = Quaternion.Euler(34f, 0, 0); cam.transform.position = new Vector3(0, .5f, 0) - cam.transform.forward * 40f; cam.fieldOfView = 2.75f;
            foreach (ToyColor color in System.Enum.GetValues(typeof(ToyColor)))
                foreach (string mood in new[] { "asleep", "awake", "sad" })
                {
                    bool awake = mood != "asleep"; var b = Bucket.Create(null, color, palette, 0f); b.Scale = 1f; b.Turn = awake ? 0f : 1f; b.Fill = mood == "awake" ? .9f : 0f; b.Mood = mood == "awake" ? 1f : mood == "sad" ? -1f : 0f; b.LookAt = cam.transform.position;
                    for (int i = 0; i < 90; i++) b.Tick(1f / 60f);
                    cam.Render(); RenderTexture.active = rt; var t = new Texture2D(Size, Size, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0); var c = t.GetPixels();
                    // Edge pixels were mixed with the empty background: divide that out, or they get a dark rim.
                    for (int i = 0; i < c.Length; i++) if (c[i].a > 0f) { float a = c[i].a; var l = c[i].linear; c[i] = new Color(Mathf.Min(1, l.r / a), Mathf.Min(1, l.g / a), Mathf.Min(1, l.b / a), a).gamma; c[i].a = a; }
                    t.SetPixels(c); File.WriteAllBytes(Folder + "bucket_" + color.ToString().ToLower() + "_" + mood + ".png", t.EncodeToPNG()); RenderTexture.active = null; Object.DestroyImmediate(t); Object.DestroyImmediate(b.gameObject);
                }
            cam.targetTexture = null; AssetDatabase.Refresh(); Debug.Log("SHOTS DONE");
        }
    }
}
