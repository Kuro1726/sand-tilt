using SandTilt.Rules;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace SandTilt.EditorTools
{
    /// <summary>
    /// Lays out the menu prefabs and the Loading scene the first time. After that they are ordinary assets to edit by hand:
    /// they are only made again through the menu "Sand Tilt/Reset menus to the original layout".
    /// </summary>
    public static class UiSetup
    {
        const string Root = "Assets/_Project/", PanelPath = Root + "Prefabs/UI/PausePanel.prefab", EndPath = Root + "Prefabs/UI/EndPanel.prefab", HudPath = Root + "Prefabs/UI/Hud.prefab"; public const string LoadingPath = Root + "Scenes/Loading.unity";
        static readonly Color Cream = new Color32(0xff, 0xf4, 0xdc, 255), Ink = new Color32(0x3a, 0x22, 0x5e, 255), Edge = new Color32(0x24, 0x18, 0x40, 255);
        static Font font; static System.Collections.Generic.Dictionary<string, string> say;

        public static Hud HudPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<Hud>(HudPath) == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(LoadingPath) == null) Reset();
            return AssetDatabase.LoadAssetAtPath<Hud>(HudPath);
        }

        [MenuItem("Sand Tilt/Reset menus to the original layout")]
        public static void Reset()
        {
            LanguageSetup.Run(); say = LanguageSetup.First(); System.IO.Directory.CreateDirectory(Root + "Prefabs/UI"); font = AssetDatabase.LoadAssetAtPath<Font>(Root + "Fonts/Nunito-Black.ttf");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = MakePanel(); PrefabUtility.SaveAsPrefabAssetAndConnect(panel, PanelPath, InteractionMode.AutomatedAction); Object.DestroyImmediate(panel);
            var end = MakeEnd(); PrefabUtility.SaveAsPrefabAssetAndConnect(end, EndPath, InteractionMode.AutomatedAction); Object.DestroyImmediate(end);
            var hud = MakeHud(); PrefabUtility.SaveAsPrefabAsset(hud, HudPath); Object.DestroyImmediate(hud);
            MakeLoading(scene);
        }

        // ---- the pause window
        static GameObject MakePanel()
        {
            var root = Rect("PausePanel", null); Stretch(root); var p = root.gameObject.AddComponent<PausePanel>();
            var dim = Picture("Dim", root, null, Vector2.zero, Vector2.zero); Stretch(dim.rectTransform); dim.color = new Color32(0x17, 0x0c, 0x2e, 200); dim.raycastTarget = true; p.Dim = dim.gameObject.AddComponent<CanvasGroup>();
            var card = Rect("Card", root); card.sizeDelta = new Vector2(560, 748); card.anchoredPosition = new Vector2(0, -44); p.Card = card;
            var frame = Picture("Frame", card, "panel", Vector2.zero, Vector2.zero, true); Stretch(frame.rectTransform); frame.raycastTarget = true;

            p.Sleeper = Picture("Sleeping bucket", card, "bucket_yellow_asleep", new Vector2(0, 416), new Vector2(214, 214)).rectTransform; p.Sleeper.pivot = new Vector2(.5f, .18f); p.Sleeper.anchoredPosition = new Vector2(0, 392);
            var snores = Rect("Snores", card); snores.anchoredPosition = new Vector2(0, 470); p.Snores = new RectTransform[3];
            for (int i = 0; i < 3; i++) p.Snores[i] = Words("z", snores, "z", 44, Cream, Vector2.zero, new Vector2(60, 60)).rectTransform;
            var plate = Picture("Title plate", card, "plate", new Vector2(0, 340), new Vector2(392, 104), true); p.Title = Say("Title", plate.rectTransform, "paused", 48, Color.white, new Vector2(0, 5), new Vector2(360, 80), true);

            var main = Page("Main page", card); p.MainPage = main.gameObject;
            p.Resume = Key("Resume", main, "btn_orange", "resume", 46, Color.white, new Vector2(0, 206), new Vector2(424, 122), "ic_play");
            p.Restart = Key("Restart", main, "btn_blue", "restart", 40, Color.white, new Vector2(0, 80), new Vector2(424, 104), "ic_restart");
            p.Levels = Key("Levels", main, "btn_blue", "choose", 40, Color.white, new Vector2(0, -36), new Vector2(424, 104), "ic_tray");
            p.Sound = Toggle("Sound", main, -180, "sound", "ic_sound"); p.Music = Toggle("Music", main, -60, "music", "ic_music"); p.Buzz = Toggle("Vibration", main, 60, "vibration", "ic_buzz");
            var tongue = Rect("Language", main); tongue.anchoredPosition = new Vector2(180, -176); tongue.sizeDelta = new Vector2(118, 160); p.Tongue = Key("Key", tongue, "btn_teal", "code", 42, Color.white, Vector2.zero, new Vector2(112, 108)); Say("Label", tongue, "language", 23, Color.white, new Vector2(0, -76), new Vector2(120, 36));

            // Every level shows its own picture.
            var levels = Page("Level page", card); p.LevelPage = levels.gameObject; p.LevelChoices = new Button[Level.All.Length];
            for (int i = 0; i < p.LevelChoices.Length; i++)
            {
                var b = p.LevelChoices[i] = Key("Level " + (i + 1), levels, "btn_blue", null, 0, Color.white, new Vector2(0, 194 - i * 152), new Vector2(448, 144)); var face = (RectTransform)b.transform;
                var edge = Picture("Picture frame", face, null, new Vector2(-133, 5), new Vector2(150, 114)); edge.color = Cream; Picture("Picture", edge.rectTransform, LevelPicture(i), Vector2.zero, new Vector2(140, 105));
                Say("Number", face, "level", 38, Color.white, new Vector2(78, 26), new Vector2(250, 50)).Number = i + 1; Say("Name", face, "name" + (i + 1), 26, new Color(1f, 1f, 1f, .85f), new Vector2(78, -18), new Vector2(250, 40));
            }
            p.Back = Key("Back", levels, "btn_cream", "back", 34, Ink, new Vector2(0, -262), new Vector2(270, 88), "ic_back"); p.Footer = Words("Version", root, "", 22, new Color(1, 1, 1, .55f), new Vector2(0, -452), new Vector2(500, 34));
            p.Plain = Art("btn_blue"); p.Chosen = Art("btn_orange"); levels.gameObject.SetActive(false); return root.gameObject;
        }

        // The finished picture of a level, saved as a small image.
        static string LevelPicture(int level)
        {
            string name = "level_" + (level + 1), path = Root + "Art/UI/" + name + ".png"; var paints = SandBoard.Paints(AssetDatabase.LoadAssetAtPath<ToyPalette>(Root + "Settings/Palette.asset")); const int w = PicturePainter.Width, h = PicturePainter.Height;
            var t = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false); for (int y = 0; y < h * 2; y++) for (int x = 0; x < w * 2; x++) t.SetPixel(x, h * 2 - 1 - y, paints[Level.All[level].Picture.Paint(x / 2, y / 2, PictureLife.Still)]);
            t.Apply(); System.IO.File.WriteAllBytes(path, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); return name;
        }

        static RectTransform Page(string name, RectTransform card) { var r = Rect(name, card); r.sizeDelta = new Vector2(500, 660); return r; }

        static ToyToggle Toggle(string name, RectTransform parent, float x, string words, string icon)
        {
            var holder = Rect(name, parent); holder.anchoredPosition = new Vector2(x, -176); holder.sizeDelta = new Vector2(118, 160); var b = Key("Key", holder, "btn_teal", null, 0, Color.white, Vector2.zero, new Vector2(112, 108), icon);
            var t = holder.gameObject.AddComponent<ToyToggle>(); t.Button = b; t.Face = b.image; t.Icon = b.transform.Find("Icon").GetComponent<Image>(); t.Icon.rectTransform.sizeDelta = new Vector2(62, 62); t.Icon.rectTransform.anchoredPosition = new Vector2(0, 5);
            t.Label = Say("Label", holder, words, 23, Color.white, new Vector2(0, -76), new Vector2(120, 36)).GetComponent<Text>(); t.FaceOn = Art("btn_teal"); t.FaceOff = Art("btn_off"); t.IconOn = Art(icon); t.IconOff = Art(icon + "_off"); return t;
        }

        static LetterWord Falling(string name, RectTransform parent, string key, int size, Color color, Color edge)
        {
            var w = Rect(name, parent).gameObject.AddComponent<LetterWord>(); w.Key = key; w.Letters = new RectTransform[12];
            for (int i = 0; i < w.Letters.Length; i++) { var t = Words("Letter " + (i + 1), (RectTransform)w.transform, "", size, color, Vector2.zero, new Vector2(150, 160), true, 6f); t.GetComponent<RoundOutline>().Color = edge; w.Letters[i] = t.rectTransform; }
            w.gameObject.SetActive(false); return w;
        }

        // ---- the card after a round
        static GameObject MakeEnd()
        {
            var root = Rect("EndPanel", null); Stretch(root); var p = root.gameObject.AddComponent<EndPanel>();
            var card = Rect("Card", root); card.sizeDelta = new Vector2(600, 396); p.Card = card; var frame = Picture("Frame", card, "panel", Vector2.zero, Vector2.zero, true); Stretch(frame.rectTransform); frame.raycastTarget = true;

            // Won: the album, with the new picture falling into its place.
            var win = Rect("Win page", card); win.sizeDelta = card.sizeDelta; p.WinPage = win.gameObject; int n = Level.All.Length; p.Frames = new RectTransform[n]; p.Pictures = new GameObject[n]; p.Unknown = new GameObject[n];
            var light = Rect("Light", win); light.sizeDelta = new Vector2(538, 336); light.gameObject.AddComponent<RectMask2D>(); p.Rays = Picture("Sunbeams", light, "rays", Vector2.zero, new Vector2(330, 330)).rectTransform; p.Rays.GetComponent<Image>().color = new Color(1f, .9f, .55f, .55f);
            for (int i = 0; i < n; i++)
            {
                var edge = Picture("Frame " + (i + 1), win, null, new Vector2((i - (n - 1) / 2f) * 168f, 56), new Vector2(150, 114)); edge.color = Cream; p.Frames[i] = edge.rectTransform;
                var empty = Picture("Unknown", edge.rectTransform, null, Vector2.zero, new Vector2(140, 105)); empty.color = new Color32(0x24, 0x4c, 0x78, 255); p.Unknown[i] = empty.gameObject; Words("Mark", empty.rectTransform, "?", 54, new Color(1f, 1f, 1f, .4f), new Vector2(0, 3), new Vector2(80, 80));
                p.Pictures[i] = Picture("Picture", edge.rectTransform, "level_" + (i + 1), Vector2.zero, new Vector2(140, 105)).gameObject;
            }
            var plate = Picture("Title plate", win, "plate", new Vector2(0, 166), new Vector2(380, 84), true); p.Title = Say("Title", plate.rectTransform, "name1", 36, Color.white, new Vector2(0, 5), new Vector2(360, 60), true);

            // Lost: a sad bucket sits on the edge of the card.
            var lose = Rect("Lose page", card); lose.sizeDelta = card.sizeDelta; p.LosePage = lose.gameObject;
            p.Face = Picture("Sad bucket", lose, "bucket_teal_sad", Vector2.zero, new Vector2(230, 230)).rectTransform; p.Face.pivot = new Vector2(.5f, .18f); p.Face.anchoredPosition = new Vector2(0, 168);
            p.SadFaces = new Sprite[4]; for (int i = 0; i < 4; i++) p.SadFaces[i] = Art("bucket_" + ((ToyColor)i).ToString().ToLower() + "_sad");
            var label = Say("Label", lose, "cleared", 34, Color.white, new Vector2(-70, 86), new Vector2(320, 50)); label.GetComponent<Text>().alignment = TextAnchor.MiddleLeft; p.Share = Words("Share", lose, "0%", 44, new Color32(0xff, 0xd2, 0x4d, 255), new Vector2(150, 88), new Vector2(160, 60)); p.Share.alignment = TextAnchor.MiddleRight;
            Picture("Bar", lose, "bar", new Vector2(0, 30), new Vector2(476, 50), true); var hole = Picture("Bar hole", lose, "bar_mask", new Vector2(0, 30), new Vector2(460, 34), true); hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            p.Bar = Picture("Sand", hole.rectTransform, "bar_sand", Vector2.zero, new Vector2(460, 34)); p.Bar.type = Image.Type.Filled; p.Bar.fillMethod = Image.FillMethod.Horizontal; p.Bar.fillAmount = 0f;

            p.Tab = Key("Board tab", card, "btn_cream", "board", 27, Ink, new Vector2(184, 226), new Vector2(220, 104), "ic_eye"); p.Tab.transform.SetAsFirstSibling(); p.TabWords = p.Tab.transform.Find("Label").GetComponent<LocalText>(); p.TabIcon = p.Tab.transform.Find("Icon").GetComponent<Image>(); p.EyeIcon = Art("ic_eye"); p.CardIcon = Art("ic_back");
            foreach (var part in new[] { p.TabWords.transform, p.TabIcon.transform }) ((RectTransform)part).anchoredPosition += new Vector2(0, 9);
            p.BigPlace = Rect("Big button", card); p.BigPlace.anchoredPosition = new Vector2(62, -92); p.Big = Key("Key", p.BigPlace, "btn_orange", "next", 42, Color.white, Vector2.zero, new Vector2(352, 116), "ic_play"); p.BigWords = p.Big.transform.Find("Label").GetComponent<LocalText>(); p.BigIcon = p.Big.transform.Find("Icon").GetComponent<Image>();
            p.SmallPlace = Rect("Small button", card); p.SmallPlace.anchoredPosition = new Vector2(-184, -92); p.Small = Key("Key", p.SmallPlace, "btn_cream", null, 0, Ink, Vector2.zero, new Vector2(116, 116), "ic_restart"); p.SmallIcon = p.Small.transform.Find("Icon").GetComponent<Image>();
            p.NextIcon = Art("ic_play"); p.RepeatIcon = Art("ic_restart"); p.LevelsIcon = Art("ic_tray"); lose.gameObject.SetActive(false); return root.gameObject;
        }

        // ---- the screen during a round
        static GameObject MakeHud()
        {
            var root = CanvasRoot("Hud", out var canvas); var h = root.gameObject.AddComponent<Hud>(); h.Canvas = canvas; canvas.pixelPerfect = true;
            h.Numbers = new Text[Game.Slots]; for (int i = 0; i < Game.Slots; i++) h.Numbers[i] = Words("Percent " + (i + 1), root, "", 31, Color.white, Vector2.zero, new Vector2(110, 40), true);
            h.LevelName = Say("Level", root, "level", 31, Ink, Vector2.zero, new Vector2(200, 50));
            // The big word after a loss falls in letter by letter, so every letter is its own part. LetterWord fills them in.
            h.Stuck = Falling("Stuck", root, "stuck", 94, new Color32(0xff, 0xe6, 0xd6, 255), new Color32(0x5a, 0x14, 0x20, 255));
            var why = Picture("Why", (RectTransform)h.Stuck.transform, "bar", new Vector2(0, -98), new Vector2(424, 66), true); h.Why = Say("Words", why.rectTransform, "why_full", 30, Color.white, new Vector2(0, 1), new Vector2(400, 50)); h.Stuck.Line = why.rectTransform;
            h.Done = Falling("Done", root, "done", 82, new Color32(0xff, 0xd2, 0x4d, 255), Edge);

            // Help for a new player: a hand that taps, and one line about a bucket that cannot go yet.
            h.Hand = Picture("Hand", root, "hand", Vector2.zero, new Vector2(104, 123)).rectTransform; h.Hand.pivot = new Vector2(.34f, .95f); h.Hand.gameObject.SetActive(false);
            h.Tip = Picture("Tip", root, "bar", Vector2.zero, new Vector2(424, 62), true).rectTransform; h.TipWords = Say("Words", h.Tip, "tip_ice", 28, Color.white, new Vector2(0, 1), new Vector2(400, 50)); h.Tip.gameObject.SetActive(false);

            var safe = Rect("Safe area", root); Stretch(safe); safe.gameObject.AddComponent<SafeArea>();
            // Start again on the left, pause on the right.
            Button Corner(string name, string icon, float side)
            {
                var b = Key(name, safe, "btn_cream", null, 0, Ink, new Vector2(-104 * side, -52), new Vector2(76, 76), icon); var t = (RectTransform)b.transform; t.anchorMin = t.anchorMax = new Vector2(side > 0 ? 1 : 0, 1);
                var i = (RectTransform)t.Find("Icon"); i.anchoredPosition = new Vector2(0, 3); i.sizeDelta = new Vector2(40, 40); return b;
            }
            h.Pause = Corner("Pause", "ic_pause", 1f); h.Retry = Corner("Retry", "ic_restart", -1f);
            var end = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EndPath), safe); Stretch((RectTransform)end.transform); h.End = end.GetComponent<EndPanel>();
            var panel = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath), root); Stretch((RectTransform)panel.transform); h.Panel = panel.GetComponent<PausePanel>(); return root.gameObject;
        }

        // ---- the first screen
        static void MakeLoading(UnityEngine.SceneManagement.Scene scene)
        {
            var cam = new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); cam.tag = "MainCamera"; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(0x54, 0x40, 0x7f, 255); cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            var root = CanvasRoot("Loading screen", out var canvas); canvas.sortingOrder = 100; var l = root.gameObject.AddComponent<LoadingScreen>(); l.Canvas = canvas;
            var on = Rect("Cover", root); Stretch(on); l.Cover = on.gameObject.AddComponent<CanvasGroup>();
            // The painting always fills the screen; on a wide screen its top and bottom are cropped.
            l.Scenery = Rect("Scenery", on); Stretch(l.Scenery); var back = Picture("Painting", l.Scenery, "loading_beach", Vector2.zero, Vector2.zero); back.raycastTarget = true; l.Painting = back;
            // Name, bucket and bar sit at a share of the height, so a tall phone spreads them out instead of leaving a gap.
            var top = At("Name place", on, .815f); var middle = At("Bucket place", on, .467f); var bottom = At("Bar place", on, .098f);
            l.Rays = Picture("Sunbeams", middle, "rays", new Vector2(0, 60), new Vector2(1500, 1500)).rectTransform; l.Rays.GetComponent<Image>().color = new Color(1f, .95f, .8f, .2f);
            Picture("Light", middle, "glow", new Vector2(0, 40), new Vector2(1050, 1000)).color = new Color32(0xff, 0xf0, 0xc8, 150);
            // The gang, far ones first: sprite, place of the feet, size, height of the hop.
            (string art, Vector2 feet, float size, float hop)[] gang = { ("friend_yellow", new Vector2(-222, 52), 276, 96), ("friend_teal", new Vector2(208, -122), 338, 150), ("friend_coral", new Vector2(208, -372), 372, 46) };
            l.Friends = new RectTransform[3]; l.FriendShadows = new RectTransform[3]; l.Heights = new float[3]; RectTransform coral = null;
            for (int i = 0; i < 3; i++)
            {
                var g = gang[i]; var spot = Rect(g.art, middle); spot.anchoredPosition = g.feet; spot.sizeDelta = Vector2.zero; if (i == 2) coral = spot; l.Heights[i] = g.hop;
                l.FriendShadows[i] = Picture("Shadow", spot, "glow", new Vector2(0, 2), new Vector2(g.size * 1.05f, g.size * .27f)).rectTransform; l.FriendShadows[i].GetComponent<Image>().color = new Color32(0x5a, 0x24, 0x1c, 235);
                var f = Picture("Body", spot, g.art, Vector2.zero, new Vector2(g.size, g.size)).rectTransform; f.pivot = new Vector2(.5f, .08f); f.anchoredPosition = Vector2.zero; l.Friends[i] = f;
            }
            l.Shadow = Picture("Shadow", middle, "glow", new Vector2(-110, -318), new Vector2(660, 180)).rectTransform; l.Shadow.GetComponent<Image>().color = new Color32(0x5a, 0x24, 0x1c, 255);
            Picture("Contact", l.Shadow, "glow", new Vector2(0, -12), new Vector2(500, 90)).color = new Color32(0x4a, 0x1a, 0x18, 255);
            l.Hero = Picture("Hero", middle, "hero", Vector2.zero, new Vector2(580, 580)).rectTransform; l.Hero.pivot = new Vector2(.5f, .08f); l.Hero.sizeDelta = new Vector2(580, 580); l.Hero.GetComponent<Image>().preserveAspect = true; var stand = At("Feet", middle, .5f); stand.anchoredPosition = new Vector2(-110, -322); l.Hero.SetParent(stand, false); coral.SetAsLastSibling();
            var laugh = Picture("Laughing", l.Hero, "hero_laugh", Vector2.zero, Vector2.zero); Stretch(laugh.rectTransform); laugh.preserveAspect = true; l.Laugh = laugh.gameObject; l.Laugh.SetActive(false);
            Color[] sand = { new Color32(0x1f, 0xb3, 0xba, 255), new Color32(0xff, 0xc8, 0x3d, 255), new Color32(0xee, 0x4a, 0x33, 255) }; l.Grains = new RectTransform[34]; var pour = Rect("Pouring sand", middle); pour.anchoredPosition = new Vector2(0, 300);
            for (int i = 0; i < l.Grains.Length; i++) { var g = Picture("Grain", pour, null, Vector2.zero, Vector2.one * (8 + i % 4 * 2)); g.color = sand[i % 3]; l.Grains[i] = g.rectTransform; }
            l.Logo = Rect("Logo", top); Picture("Name", l.Logo, "logo", Vector2.zero, new Vector2(488, 414));
            top.SetAsLastSibling(); // the sand comes out from behind the name
            l.Foot = Rect("Foot", bottom).gameObject.AddComponent<CanvasGroup>(); var foot = (RectTransform)l.Foot.transform; l.Words = Words("Words", foot, "LOADING...", 36, Color.white, new Vector2(0, 54), new Vector2(400, 50), true, 3f);
            Picture("Bar", foot, "bar", Vector2.zero, new Vector2(460, 48), true); var hole = Picture("Bar hole", foot, "bar_mask", Vector2.zero, new Vector2(444, 32), true); hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            l.Bar = Picture("Sand", hole.rectTransform, "bar_sand", Vector2.zero, new Vector2(444, 32)); l.Bar.type = Image.Type.Filled; l.Bar.fillMethod = Image.FillMethod.Horizontal; l.Bar.fillAmount = .07f; l.Version = Words("Version", foot, "", 22, Color.white, new Vector2(0, -50), new Vector2(200, 30), true, 2f);
            EditorSceneManager.SaveScene(scene, LoadingPath);
        }

        // ---- building blocks
        static Sprite Art(string name) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI/" + name + ".png"); if (s == null) Debug.LogError("Exception: missing picture " + name); return s; }
        static RectTransform Rect(string name, Transform parent) { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.gameObject.layer = 5; if (parent != null) r.SetParent(parent, false); return r; }
        static RectTransform At(string name, RectTransform parent, float height) { var r = Rect(name, parent); r.anchorMin = r.anchorMax = new Vector2(.5f, height); r.sizeDelta = Vector2.zero; return r; }
        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        static RectTransform CanvasRoot(string name, out Canvas canvas)
        {
            var o = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); o.layer = 5; canvas = o.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = o.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(720, 1280); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; return (RectTransform)o.transform;
        }

        static Image Picture(string name, RectTransform parent, string art, Vector2 at, Vector2 size, bool sliced = false)
        {
            var i = Rect(name, parent).gameObject.AddComponent<Image>(); i.rectTransform.anchoredPosition = at; i.rectTransform.sizeDelta = size; if (art != null) i.sprite = Art(art); if (sliced) i.type = Image.Type.Sliced; i.raycastTarget = false; return i;
        }

        static Text Words(string name, RectTransform parent, string s, int size, Color color, Vector2 at, Vector2 box, bool outline = false, float edge = 2.5f)
        {
            var t = Rect(name, parent).gameObject.AddComponent<Text>(); t.rectTransform.anchoredPosition = at; t.rectTransform.sizeDelta = box; t.font = font; t.fontSize = size; t.text = s; t.color = color; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline) { var o = t.gameObject.AddComponent<RoundOutline>(); o.Color = Edge; o.Width = edge * 1.25f; o.Copies = edge > 5f ? 20 : 12; } return t;
        }

        /// <summary>A text in the language of the player. key: a row of Languages/words.csv.</summary>
        static LocalText Say(string name, RectTransform parent, string key, int size, Color color, Vector2 at, Vector2 box, bool outline = false) { var t = Words(name, parent, say[key], size, color, at, box, outline).gameObject.AddComponent<LocalText>(); t.Key = key; return t; }

        static Button Key(string name, RectTransform parent, string art, string words, int size, Color ink, Vector2 at, Vector2 box, string icon = null)
        {
            var face = Picture(name, parent, art, at, box, true); face.raycastTarget = true; var b = face.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.navigation = new Navigation { mode = Navigation.Mode.None }; face.gameObject.AddComponent<ToyButton>(); float wide = 0f; LocalText local = null;
            if (words != null)
            {
                local = Say("Label", face.rectTransform, words, size, ink, new Vector2(0, 5), box); var t = local.GetComponent<Text>(); var soft = t.gameObject.AddComponent<Shadow>(); soft.effectColor = ink == Ink ? new Color(1, 1, 1, .6f) : new Color(.12f, .04f, .25f, .45f); soft.effectDistance = new Vector2(0, -3); wide = t.preferredWidth;
                if (icon != null) t.rectTransform.anchoredPosition = new Vector2(size * .62f, 5);
            }
            if (icon != null) { float s = words != null ? size * 1.15f : 60; var i = Picture("Icon", face.rectTransform, icon, new Vector2(words != null ? -wide / 2 - size * .24f : 0, 5), new Vector2(s, s)); i.color = ink; if (local != null) local.Icon = i.rectTransform; }
            return b;
        }
    }
}
