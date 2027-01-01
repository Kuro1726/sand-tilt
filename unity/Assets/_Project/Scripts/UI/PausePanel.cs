using System;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>The pause window: carry on, start again, switches, the language, and a second page to pick a level.</summary>
    public class PausePanel : MonoBehaviour
    {
        [Header("Parts")] public CanvasGroup Dim; public RectTransform Card, Sleeper; public RectTransform[] Snores; public LocalText Title; public Text Footer;
        public GameObject MainPage, LevelPage;
        [Header("Buttons")] public Button Resume; public Button Restart, Levels, Back, Tongue; public Button[] LevelChoices; public ToyToggle Sound, Music, Buzz;
        [Header("Look")] public Sprite Plain, Chosen;

        /// <summary>True from the first moment of opening until the window starts to close.</summary>
        public bool Open { get; private set; }
        /// <summary>The game waits a moment longer than the window, so the player sees the board before it moves.</summary>
        public bool Holding => Open || shown > 0f;
        float shown, clock, page; Action after; bool levelsOnly;

        public void Bind(Sounds sounds, Action restart, Action<int> choose, Action language)
        {
            void Press(Button b, Action act) => b.onClick.AddListener(() => { if (!Open) return; sounds.Cue("tap"); act(); });
            Press(Resume, () => Close()); Press(Restart, () => Close(restart)); Press(Levels, () => Turn(true)); Press(Back, StepBack); Press(Tongue, language);
            for (int i = 0; i < LevelChoices.Length; i++) { int n = i; Press(LevelChoices[i], () => Close(() => choose(n))); }
            Sound.Bind(sounds.SoundOn, on => { sounds.SetSound(on); sounds.Cue("tap"); }); Music.Bind(sounds.MusicOn, on => { sounds.SetMusic(on); sounds.Cue("tap"); }); Buzz.Bind(sounds.Haptics.On, on => { sounds.SetBuzz(on); sounds.Cue("tap"); });
            gameObject.SetActive(false);
        }

        public void Mark(int level) { for (int i = 0; i < LevelChoices.Length; i++) LevelChoices[i].image.sprite = i == level ? Chosen : Plain; }

        public void Show() { if (Open) return; Open = true; after = null; levelsOnly = false; clock = 0f; gameObject.SetActive(true); Turn(false); Tick(0f); }
        /// <summary>Only the level page, opened from the card after a round: Back returns to that card.</summary>
        public void ShowLevels() { if (Open) return; Show(); levelsOnly = true; Turn(true); }
        public void Close(Action then = null) { Open = false; after = then; }
        /// <summary>The Back key of the phone: from the level page to the first page, then back to the game.</summary>
        public void StepBack() { if (LevelPage.activeSelf && !levelsOnly) Turn(false); else Close(); }
        public void Turn(bool levels) { MainPage.SetActive(!levels); LevelPage.SetActive(levels); Title.Refresh(levels ? "levels" : "paused"); page = 0f; }

        public void Tick(float dt)
        {
            if (!gameObject.activeSelf) return; clock += dt; page += dt; shown = Mathf.Clamp01(shown + (Open ? dt / .24f : -dt / .14f));
            // In: grows a little too far and settles. Out: simply shrinks away.
            float pop = Open ? 1f + 2.7f * Mathf.Pow(shown - 1f, 3f) + 1.7f * Mathf.Pow(shown - 1f, 2f) : shown * shown; Card.localScale = Vector3.one * Mathf.Lerp(.72f, 1f, pop); Dim.alpha = shown;
            float turn = Mathf.Clamp01(page / .16f); var now = (RectTransform)(LevelPage.activeSelf ? LevelPage : MainPage).transform; now.localScale = Vector3.one * Mathf.Lerp(.94f, 1f, 1f - (1f - turn) * (1f - turn));
            float breath = Mathf.Sin(clock * 2.1f); Sleeper.localScale = new Vector3(1f + breath * .018f, 1f - breath * .025f, 1f);
            for (int i = 0; i < Snores.Length; i++)
            {
                float t = Mathf.Repeat(clock / 2.7f + i / (float)Snores.Length, 1f); var z = Snores[i]; z.anchoredPosition = new Vector2(78f + 52f * t + 9f * Mathf.Sin(t * 8f), 4f + 92f * t); z.localScale = Vector3.one * (.45f + .7f * t);
                z.GetComponent<Text>().color = new Color(1f, .95f, .82f, Mathf.Sin(t * Mathf.PI) * .9f);
            }
            if (!Open && shown <= 0f) { gameObject.SetActive(false); var then = after; after = null; then?.Invoke(); }
        }
    }
}
