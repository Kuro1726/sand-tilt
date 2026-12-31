using System;
using SandTilt.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>Everything flat on screen during a round. All parts are laid out in Prefabs/UI/Hud.prefab; this class only fills and moves them.</summary>
    public class Hud : MonoBehaviour
    {
        public Canvas Canvas; public Button Pause, Retry, Again; public PausePanel Panel; public Text[] Numbers; public LocalText LevelName; public RectTransform Stuck; public RectTransform[] StuckLetters;
        [Header("The big button after a round")] public LocalText AgainWords; public Image AgainIcon; public Sprite RepeatIcon, NextIcon;
        Camera view; Sounds sounds; float letterClock, againClock, frameTime = 1f / 60f; RectTransform root;

        /// <summary>The round stands still while the pause window is on screen.</summary>
        public bool Open => Panel.Holding;

        public void Bind(Camera camera, Sounds with, Action restart, Action onward, Action<int> choose)
        {
            view = camera; sounds = with; root = (RectTransform)transform; Canvas.renderMode = RenderMode.ScreenSpaceCamera; Canvas.worldCamera = camera; Canvas.planeDistance = camera.nearClipPlane + .5f;
            Panel.Bind(sounds, restart, choose, () => { Language.Next(); Translate(); }); Translate(); Pause.onClick.AddListener(() => { sounds.Cue("tap"); Panel.Show(); }); Retry.onClick.AddListener(() => { sounds.Cue("tap"); restart(); }); Again.onClick.AddListener(() => { sounds.Cue("tap"); onward(); }); Clear();
        }

        public void Mark(int level) { Panel.Mark(level); LevelName.Number = level + 1; LevelName.Refresh(); }
        /// <summary>The level number stays on the tab of the picture frame, wherever the frame goes.</summary>
        public void PlaceName(Vector3 tab) => ((RectTransform)LevelName.transform).anchoredPosition = OnCanvas(tab);
        /// <summary>The two corner buttons sit in one row with the tab, but never above the safe area.</summary>
        public void PlaceCorners(Vector3 tab)
        {
            foreach (var b in new[] { Pause, Retry }) { var t = (RectTransform)b.transform; float top = root.rect.height * (((RectTransform)t.parent).anchorMax.y - .5f); t.anchoredPosition = new Vector2(t.anchoredPosition.x, Mathf.Min(-52f, OnCanvas(tab).y - top)); }
        }
        /// <summary>Puts every word on screen in the chosen language. The big word after a loss falls in letter by letter, so each letter is its own text.</summary>
        void Translate()
        {
            LocalText.RefreshAll(this); string word = Language.Say("stuck"); var wide = new float[StuckLetters.Length]; int n = 0; float all = 0f, gap = 0f;
            foreach (char c in word) { if (c == ' ') { gap = 34f; continue; } var t = StuckLetters[n].GetComponent<Text>(); t.text = c.ToString(); wide[n] = t.preferredWidth + 3f; t.rectTransform.anchoredPosition = new Vector2(all + gap + wide[n] / 2f, 0f); all += gap + wide[n]; gap = 0f; n++; }
            for (int i = 0; i < StuckLetters.Length; i++) { StuckLetters[i].gameObject.SetActive(i < n); StuckLetters[i].anchoredPosition -= new Vector2(all / 2f, 0f); }
        }
        public void Clear() { Again.gameObject.SetActive(false); Stuck.gameObject.SetActive(false); }
        /// <summary>Shows the big button. words: next, again or replay.</summary>
        public void ShowAgain(string words) { AgainWords.Refresh(words); AgainIcon.sprite = words == "next" ? NextIcon : RepeatIcon; Again.gameObject.SetActive(true); againClock = 0f; }
        public void ShowStuck() { Stuck.gameObject.SetActive(true); letterClock = 0f; }

        Vector2 OnCanvas(Vector3 world) { var p = view.WorldToViewportPoint(world); return new Vector2((p.x - .5f) * root.rect.width, (p.y - .5f) * root.rect.height); }

        public void Number(int slot, bool on, float share, Vector3 under)
        {
            var t = Numbers[slot]; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return;
            string s = (share >= 1f ? 100 : Mathf.Min(99, Mathf.FloorToInt(share * 100f))) + "%"; // never 100% while a grain is missing
            if (t.text != s) t.text = s; t.rectTransform.anchoredPosition = OnCanvas(under);
        }

        /// <summary>Runs every frame, also while paused.</summary>
        public void TickPanel(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { if (Panel.Open) Panel.StepBack(); else Panel.Show(); }
            if (!Open) frameTime += (dt - frameTime) * .03f; else { string s = "v" + Application.version + "  ·  " + Language.Say("fps", Mathf.RoundToInt(1f / frameTime)); if (Panel.Footer.text != s) Panel.Footer.text = s; }
            Panel.Tick(Mathf.Min(dt, 1f / 30f));
        }

        public void Tick(float dt, Vector3 middleOfPicture)
        {
            letterClock += dt; againClock += dt;
            if (Stuck.gameObject.activeSelf)
            {
                Stuck.anchoredPosition = OnCanvas(middleOfPicture);
                for (int i = 0; i < StuckLetters.Length; i++) { float u = Mathf.Clamp01((letterClock - i * .05f) / .28f); StuckLetters[i].localScale = Vector3.one * Pop(u); StuckLetters[i].anchoredPosition = new Vector2(StuckLetters[i].anchoredPosition.x, (1f - u) * 80f); }
            }
            if (Again.gameObject.activeSelf) Again.transform.parent.localScale = Vector3.one * Pop(Mathf.Clamp01(againClock / .26f)) * (1f + .02f * Mathf.Sin(againClock * 4f));
        }
        static float Pop(float t) => 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);
    }
}
