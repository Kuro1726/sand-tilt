using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SandTilt.EditorTools
{
    /// <summary>Creates the pipeline asset, materials and sample scene through the Unity editor API.</summary>
    public static class ProjectSetup
    {
        const string Root = "Assets/_Project/", SamplePath = Root + "Scenes/BucketSample.unity", GamePath = Root + "Scenes/Game.unity";

        [MenuItem("Sand Tilt/Rebuild scenes")]
        public static void Run()
        {
            foreach (var d in new[] { "Settings", "Materials", "Scenes" }) Directory.CreateDirectory(Root + d);
            AssetDatabase.Refresh();
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.companyName = "Kuro1726"; PlayerSettings.productName = "Sand Tilt";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.bundleVersion = "0.17"; PlayerSettings.Android.bundleVersionCode = 17;
            Pipeline(); AssetDatabase.ImportAsset(Root + "Art", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); Look();
            var palette = Palette(); ModelBaker.Bake(palette);
            Scene(palette, SamplePath); Scene(palette, GamePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(UiSetup.LoadingPath, true), new EditorBuildSettingsScene(GamePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("SETUP DONE");
        }

        static T Asset<T>(string path, System.Func<T> make) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = make(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static void Pipeline()
        {
            var renderer = Asset(Root + "Settings/Renderer.asset", () =>
            {
                var r = ScriptableObject.CreateInstance<UniversalRendererData>();
                ResourceReloader.ReloadAllNullIn(r, UniversalRenderPipelineAsset.packagePath);
                return r;
            });
            var urp = Asset(Root + "Settings/Pipeline.asset", () => UniversalRenderPipelineAsset.Create(renderer));
            var so = new SerializedObject(urp);
            so.FindProperty("m_MSAA").intValue = 4;
            so.FindProperty("m_SupportsHDR").boolValue = false;
            so.FindProperty("m_SoftShadowsSupported").boolValue = true;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
            so.FindProperty("m_ShadowDistance").floatValue = 62f;
            so.FindProperty("m_ShadowCascadeCount").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = urp;
            int keep = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = null; }
            QualitySettings.SetQualityLevel(keep, false);
        }

        /// <summary>The app icon, and a start-up screen in the colour of the loading screen so the two run into each other.</summary>
        static void Look()
        {
            Texture2D Icon(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/UI/" + n + ".png"); var android = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { Icon("icon") }, IconKind.Any);
            var shaped = PlayerSettings.GetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive); foreach (var i in shaped) i.SetTextures(Icon("icon_back"), Icon("icon_front")); PlayerSettings.SetPlatformIcons(android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, shaped);
            PlayerSettings.SplashScreen.backgroundColor = Hex("#54407f"); PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark; PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Static; PlayerSettings.SplashScreen.overlayOpacity = 0f; PlayerSettings.SplashScreen.blurBackgroundImage = false;
            var first = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI/loading_first.png"); if (first == null) return; PlayerSettings.SplashScreen.background = PlayerSettings.SplashScreen.backgroundPortrait = first;
            var all = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); all.FindProperty("androidSplashScreen").objectReferenceValue = first.texture; all.ApplyModifiedPropertiesWithoutUndo(); PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFill;
        }

        static Color Hex(string s) { ColorUtility.TryParseHtmlString(s, out var c); return c; }

        static Material Toy(string name, string hex, float gloss, float grain = 0f)
        {
            var m = Asset(Root + "Materials/" + name + ".mat", () => new Material(Shader.Find("SandTilt/Toy")));
            m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Gloss", gloss); m.SetFloat("_Grain", grain); EditorUtility.SetDirty(m);
            return m;
        }

        static SoundBank Bank()
        {
            AssetDatabase.ImportAsset(Root + "Audio", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            // A small audio buffer: a tap must be heard at once.
            var audio = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]); audio.FindProperty("m_DSPBufferSize").intValue = 512; audio.FindProperty("m_RequestedDSPBufferSize").intValue = 512; audio.ApplyModifiedPropertiesWithoutUndo();
            var bank = Asset(Root + "Settings/Sounds.asset", ScriptableObject.CreateInstance<SoundBank>);
            bank.Clips = System.Array.ConvertAll(AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "Audio" }), id => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(id)));
            EditorUtility.SetDirty(bank); return bank;
        }

        static Material Custom(string name, string shader) => Asset(Root + "Materials/" + name + ".mat", () => new Material(Shader.Find(shader)));

        static ToyPalette Palette()
        {
            var p = Asset(Root + "Settings/Palette.asset", ScriptableObject.CreateInstance<ToyPalette>);
            // The scenery stays pale and never uses a colour of the toys: only sand and buckets are bright.
            string[] names = { "Teal", "Yellow", "Red", "Purple" }, hex = { "#1fb3ba", "#ffc83d", "#ee4a33", "#8f5fdc" };
            p.Colors = new Color[4]; p.PlasticMaterials = new Material[4]; p.SandMaterials = new Material[4];
            for (int i = 0; i < 4; i++) { p.Colors[i] = Hex(hex[i]); p.PlasticMaterials[i] = Toy("Plastic " + names[i], hex[i], 1f); p.SandMaterials[i] = Toy("Sand " + names[i], hex[i], 0f, 1f); }
            p.Ink = Toy("Ink", "#1b1430", .12f); p.White = Toy("White", "#ffffff", .6f); p.Mouth = Toy("Mouth", "#5a1026", 0f); p.Tongue = Toy("Tongue", "#ff8d9b", 0f);
            p.Tray = Toy("Tray", "#e0bd86", .1f); p.Cell = Toy("Cell", "#e4f5f7", .1f); p.Cream = Toy("Cream", "#fff8e8", .5f);
            p.Belt = Toy("Belt", "#2f3f60", .3f); p.BeltPad = Toy("Belt pad", "#6f83ab", .3f); p.Tunnel = Toy("Tunnel", "#b98d5e", .7f); p.Grains = Toy("Grains", "#ffffff", 0f);
            p.Gold = Toy("Gold", "#ffc23d", 1f); p.Steel = Toy("Steel", "#d8cfee", 1f); p.IceEdge = Toy("Ice edge", "#3f8fc4", .4f); p.Ground = Toy("Ground", "#bfe4ec", 0f); p.Lamp = Toy("Lamp bar", "#2f3f60", .4f); p.Warning = Toy("Warning", "#ffb733", 0f);
            p.Ice = Custom("Ice", "SandTilt/Ice"); p.Picture = Custom("Picture", "SandTilt/SandPicture"); p.Picture.SetColor("_Back", Hex("#2b3550")); EditorUtility.SetDirty(p.Picture); p.Swirl = Custom("Swirl", "SandTilt/Swirl"); p.Outline = Custom("Outline", "SandTilt/Outline"); p.Outline.SetFloat("_Width", .015f); p.Outline.SetColor("_BaseColor", Hex("#26345a"));
            p.Ring = Custom("Ring", "SandTilt/Outline"); p.Ring.SetFloat("_Width", .075f); p.Ring.SetColor("_BaseColor", Hex("#ffffff")); p.RingEdge = Custom("Ring edge", "SandTilt/Outline"); p.RingEdge.SetFloat("_Width", .1f); p.RingEdge.SetColor("_BaseColor", Hex("#26345a"));
            EditorUtility.SetDirty(p);
            return p;
        }

        /// <summary>Builds the phone app. Args: -apk path</summary>
        public static void BuildApk()
        {
            var args = System.Environment.GetCommandLineArgs();
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            if (WordSheet.Link != "") { string problem = WordSheet.Pull(); Debug.Log("WORDS FROM SHEET " + (problem ?? "fine")); if (problem != null) Debug.LogWarning("The app is built with the words of the last pull: " + problem); }
            
            PlayerSettings.SetApplicationIdentifier(android, "io.github.kuro1726.sandtilt3d");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            // A smaller download: shared code for generic types, and library code the game never calls is left out.
            PlayerSettings.SetIl2CppCodeGeneration(android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize); PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Medium);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SplashScreen.showUnityLogo = true;
            var report = BuildPipeline.BuildPlayer(new[] { UiSetup.LoadingPath, GamePath }, args[System.Array.IndexOf(args, "-apk") + 1], BuildTarget.Android, BuildOptions.CompressWithLz4HC | (System.Array.IndexOf(args, "-debugBuild") >= 0 ? BuildOptions.Development : 0));
            Debug.Log("BUILD DONE " + report.summary.result + " " + report.summary.totalErrors + " errors");
        }

        static void Scene(ToyPalette palette, string path)
        {
            var hud = UiSetup.HudPrefab(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("#bfe4ec"); cam.fieldOfView = 20f; cam.nearClipPlane = 10f; cam.farClipPlane = 90f;
            cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var light = new GameObject("Key light", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional; light.color = Hex("#fff3e2"); light.intensity = .85f; light.shadows = LightShadows.Soft; light.shadowStrength = 1f;
            light.transform.rotation = Quaternion.Euler(56f, 32f, 0f);
            if (path == SamplePath) { var stage = new GameObject("Stage").AddComponent<BucketStage>(); stage.Palette = palette; stage.View = cam; }
            else { var game = new GameObject("Game").AddComponent<GameView>(); game.Palette = palette; game.View = cam; game.Bank = Bank(); game.HudPrefab = hud; new GameObject("Events", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule)); cam.nearClipPlane = 26f; } // the scene sits far away: a far near-plane keeps all shadow detail on it
            EditorSceneManager.SaveScene(scene, path);
        }
    }
}
