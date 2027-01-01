using System;
using SandTilt.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>Everything flat on screen during a round. All parts are laid out in Prefabs/UI/Hud.prefab; this class only fills and moves them.</summary>
    public class Hud : MonoBehaviour
    {
        public Canvas Canvas; public Button Pause, Retry; public PausePanel Panel; public EndPanel End; public Text[] Numbers; public LocalText LevelName, Why; public LetterWord Stuck, Done;
        Camera view; Sounds sounds; float frameTime = 1f / 60f; RectTransform root; Action again, next;

        /// <summary>The round stands still while the pause window is on screen.</summary>
        public bool Open => Panel.Holding;

        public void Bind(Camera camera, Sounds with, Action restart, Action onward, Action<int> choose)
        {
            view = camera; sounds = with; again = restart; next = onward; root = (RectTransform)transform; Canvas.renderMode = RenderMode.ScreenSpaceCamera; Canvas.worldCamera = camera; Canvas.planeDistance = camera.nearClipPlane + .5f;
            Panel.Bind(sounds, restart, choose, () => { Language.Next(); Translate(); }); Translate(); Pause.onClick.AddListener(() => { sounds.Cue("tap"); Panel.Show(); }); Retry.onClick.AddListener(() => { sounds.Cue("tap"); restart(); }); End.Bind(sounds); Clear();
        }

        public void Mark(int level) { Panel.Mark(level); LevelName.Number = level + 1; LevelName.Refresh(); }
        /// <summary>The level number stays on the tab of the picture frame, wherever the frame goes.</summary>
        public void PlaceName(Vector3 tab) => ((RectTransform)LevelName.transform).anchoredPosition = OnCanvas(tab);
        /// <summary>The two corner buttons sit in one row with the tab, but never above the safe area.</summary>
        public void PlaceCorners(Vector3 tab)
        {
            foreach (var b in new[] { Pause, Retry }) { var t = (RectTransform)b.transform; float top = root.rect.height * (((RectTransform)t.parent).anchorMax.y - .5f); t.anchoredPosition = new Vector2(t.anchoredPosition.x, Mathf.Min(-52f, OnCanvas(tab).y - top)); }
        }
        /// <summary>Puts every word on screen in the chosen language.</summary>
        void Translate() { LocalText.RefreshAll(this); Stuck.Refresh(); Done.Refresh(); }
        public void Clear() { End.Hide(); Stuck.Hide(); Done.Hide(); Retry.gameObject.SetActive(true); }
        /// <summary>full: the belt has no place left. Otherwise there is room, but every bucket is held.</summary>
        public void ShowStuck(bool full) { Why.Refresh(full ? "why_full" : "why_blocked"); Stuck.Show(); }
        public void ShowDone() => Done.Show();
        /// <summary>The cards have a button to start again, so the one in the corner leaves.</summary>
        public void ShowWin(int level, int album, bool last) { Retry.gameObject.SetActive(false); End.Win(level, album, last, next, again, Panel.ShowLevels); }
        public void ShowLoss(int colour, float cleared) { Retry.gameObject.SetActive(false); End.Lose(colour, cleared, again, Panel.ShowLevels); }

        Vector2 OnCanvas(Vector3 world) { var p = view.WorldToViewportPoint(world); return new Vector2((p.x - .5f) * root.rect.width, (p.y - .5f) * root.rect.height); }

        public void Number(int slot, bool on, float share, Vector3 under)
        {
            var t = Numbers[slot]; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return;
            string s = (share >= 1f ? 100 : Mathf.Min(99, Mathf.FloorToInt(share * 100f))) + "%"; // never 100% while a grain is missing
            if (t.text != s) t.text = s; float k = Canvas.scaleFactor; var at = OnCanvas(under) * k; t.rectTransform.anchoredPosition = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)) / k; // whole pixels keep the digits crisp while they ride the belt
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
            Stuck.Tick(dt); Done.Tick(dt); End.Tick(dt); ((RectTransform)Stuck.transform).anchoredPosition = OnCanvas(middleOfPicture); Stuck.transform.localScale = End.Peeking ? Vector3.zero : Vector3.one;
            // Above the picture, but never off the top of a low screen.
            ((RectTransform)Done.transform).anchoredPosition = new Vector2(0f, Mathf.Min(((RectTransform)LevelName.transform).anchoredPosition.y + 104f, root.rect.height / 2f - 150f));
        }
    }
}
