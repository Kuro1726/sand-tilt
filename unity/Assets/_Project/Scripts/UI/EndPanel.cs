using System;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>
    /// The card after a round. It slides in where it hides nothing that matters: the picture stays in view after a win, the belt after a loss.
    /// After a loss a tab on top of it puts the card away, so the player can study the whole board and see what went wrong.
    /// Won: the new picture joins the album. Lost: the bucket the player needed looks sad, above the share of sand that is gone.
    /// </summary>
    public class EndPanel : MonoBehaviour
    {
        [Header("Parts")] public RectTransform Card; public GameObject WinPage, LosePage;
        [Header("Won")] public LocalText Title; public RectTransform[] Frames; public GameObject[] Pictures, Unknown; public RectTransform Rays;
        [Header("Lost")] public RectTransform Face; public Sprite[] SadFaces; public Image Bar; public Text Share; public Button Tab; public LocalText TabWords; public Image TabIcon; public Sprite EyeIcon, CardIcon;
        [Header("Buttons")] public RectTransform BigPlace; public RectTransform SmallPlace; public Button Big, Small; public LocalText BigWords; public Image BigIcon, SmallIcon; public Sprite NextIcon, RepeatIcon, LevelsIcon;

        const float Arrive = .42f, Stamp = .62f, TabShows = 4f;
        /// <summary>The card is put away and the whole board is in view.</summary>
        public bool Peeking { get; private set; }
        float clock, share, aside; int current; bool won, stamped; Sounds sounds; Action big, small;

        public void Bind(Sounds with)
        {
            sounds = with; Big.onClick.AddListener(() => { sounds.Cue("tap"); big(); }); Small.onClick.AddListener(() => { sounds.Cue("tap"); small(); }); Tab.onClick.AddListener(() => { sounds.Cue("tap"); Peek(!Peeking); }); Hide();
        }
        public void Hide() { Peeking = false; gameObject.SetActive(false); }

        void Peek(bool on) { Peeking = on; TabWords.Refresh(on ? "result" : "board"); TabIcon.sprite = on ? CardIcon : EyeIcon; TabIcon.transform.localRotation = Quaternion.Euler(0, 0, on ? -90f : 0f); }

        /// <summary>album: one bit for every level that has been won, this one included.</summary>
        public void Win(int level, int album, bool last, Action onward, Action replay, Action levels)
        {
            current = level; bool full = album == (1 << Pictures.Length) - 1; Title.Refresh(last && full ? "album" : "name" + (level + 1));
            for (int i = 0; i < Pictures.Length; i++) { bool has = (album >> i & 1) == 1 && i != level; Pictures[i].SetActive(has); Unknown[i].SetActive(!has); Frames[i].localScale = Vector3.one; }
            Rays.gameObject.SetActive(false); Rays.anchoredPosition = Frames[level].anchoredPosition;
            Open(true, last ? "replay" : "next", last ? RepeatIcon : NextIcon, last ? LevelsIcon : RepeatIcon, onward, last ? levels : replay);
        }

        /// <summary>colour: of the sand that blocks the round. cleared: the share of sand that left the picture.</summary>
        public void Lose(int colour, float cleared, Action again, Action levels)
        {
            share = cleared; Face.GetComponent<Image>().sprite = SadFaces[colour]; Open(false, "again", RepeatIcon, LevelsIcon, again, levels);
        }

        void Open(bool win, string words, Sprite icon, Sprite other, Action onBig, Action onSmall)
        {
            won = win; stamped = false; aside = 0f; Peek(false); Tab.gameObject.SetActive(!win); big = onBig; small = onSmall; clock = 0f; WinPage.SetActive(win); LosePage.SetActive(!win); BigWords.Refresh(words); BigIcon.sprite = icon; SmallIcon.sprite = other; gameObject.SetActive(true); Tick(0f);
        }

        public void Tick(float dt)
        {
            if (!gameObject.activeSelf) return; clock += dt;
            // Below the picture on a phone, beside it on a wide screen.
            var room = ((RectTransform)transform).rect; bool wide = room.width > room.height; float away = 1f - Ease.Pop(Mathf.Clamp01(clock / Arrive));
            Card.anchorMin = Card.anchorMax = wide ? new Vector2(1f, .5f) : new Vector2(.5f, 0f);
            aside = Mathf.MoveTowards(aside, Peeking ? 1f : 0f, dt / .26f); float low = TabShows - Card.rect.height / 2f - (wide ? room.height / 2f : 0f), s01 = Mathf.SmoothStep(0f, 1f, aside);
            Card.anchoredPosition = wide ? new Vector2(-Card.rect.width / 2f - 20f + away * 700f, Mathf.Lerp(-40f, low, s01)) : new Vector2(0f, Mathf.Lerp(Card.rect.height / 2f + 8f - away * 640f, low, s01));
            float one = Ease.Pop(Mathf.Clamp01((clock - .3f) / .26f)), two = Ease.Pop(Mathf.Clamp01((clock - .4f) / .26f)); float beat = clock % 2.4f; BigPlace.localScale = Vector3.one * one * (clock > 1.2f && beat < .36f ? 1f + .04f * Mathf.Sin(beat / .36f * Mathf.PI) : 1f); // a nudge now and then: letters that never stop growing look soft
            SmallPlace.localScale = Vector3.one * two;

            if (won)
            {
                if (!stamped && clock >= Stamp) { stamped = true; Pictures[current].SetActive(true); Unknown[current].SetActive(false); Rays.gameObject.SetActive(true); sounds.Cue("land"); sounds.Note(7); }
                if (!stamped) return; float since = clock - Stamp, drop = Mathf.Clamp01(since / .16f), settle = since - .16f;
                // Falls onto its place from close to the eye, then shivers a little.
                Frames[current].localScale = Vector3.one * (drop < 1f ? Mathf.Lerp(1.9f, 1f, drop * drop) : 1f - .12f * Mathf.Exp(-settle * 9f) * Mathf.Cos(settle * 26f) + .05f);
                Rays.localRotation = Quaternion.Euler(0, 0, -clock * 26f); Rays.localScale = Vector3.one * Mathf.Clamp01(settle / .3f);
            }
            else
            {
                float u = Ease.Out(Mathf.Clamp01((clock - .35f) / .7f)); Bar.fillAmount = share * u; string s = Mathf.FloorToInt(share * u * 100f) + "%"; if (Share.text != s) Share.text = s;
                float sigh = Mathf.Sin(clock * 2.2f), up = Ease.Pop(Mathf.Clamp01((clock - .22f) / .3f)); Face.localScale = new Vector3(1f + sigh * .015f, 1f - sigh * .025f, 1f) * up * (1f - s01);
            }
        }
    }
}
