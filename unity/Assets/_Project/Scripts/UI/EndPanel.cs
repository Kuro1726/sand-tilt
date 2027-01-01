using System;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>
    /// The card after a round. It slides in where it hides nothing that matters: the picture stays in view after a win, the belt after a loss.
    /// Won: the new picture joins the album. Lost: the bucket the player needed looks sad, above the share of sand that is gone.
    /// </summary>
    public class EndPanel : MonoBehaviour
    {
        [Header("Parts")] public RectTransform Card; public GameObject WinPage, LosePage;
        [Header("Won")] public LocalText Title; public RectTransform[] Frames; public GameObject[] Pictures, Unknown; public RectTransform Rays;
        [Header("Lost")] public RectTransform Face; public Sprite[] SadFaces; public Image Bar; public Text Share;
        [Header("Buttons")] public RectTransform BigPlace; public RectTransform SmallPlace; public Button Big, Small; public LocalText BigWords; public Image BigIcon, SmallIcon; public Sprite NextIcon, RepeatIcon, LevelsIcon;

        const float Arrive = .42f, Stamp = .62f;
        float clock, share; int current; bool won, stamped; Sounds sounds; Action big, small;

        public void Bind(Sounds with)
        {
            sounds = with; Big.onClick.AddListener(() => { sounds.Cue("tap"); big(); }); Small.onClick.AddListener(() => { sounds.Cue("tap"); small(); }); Hide();
        }
        public void Hide() => gameObject.SetActive(false);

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
            won = win; stamped = false; big = onBig; small = onSmall; clock = 0f; WinPage.SetActive(win); LosePage.SetActive(!win); BigWords.Refresh(words); BigIcon.sprite = icon; SmallIcon.sprite = other; gameObject.SetActive(true); Tick(0f);
        }

        public void Tick(float dt)
        {
            if (!gameObject.activeSelf) return; clock += dt;
            // Below the picture on a phone, beside it on a wide screen.
            var room = ((RectTransform)transform).rect; bool wide = room.width > room.height; float away = 1f - Ease.Pop(Mathf.Clamp01(clock / Arrive));
            Card.anchorMin = Card.anchorMax = wide ? new Vector2(1f, .5f) : new Vector2(.5f, 0f);
            Card.anchoredPosition = wide ? new Vector2(-Card.rect.width / 2f - 20f + away * 700f, -40f) : new Vector2(0f, Card.rect.height / 2f + 8f - away * 640f);
            float one = Ease.Pop(Mathf.Clamp01((clock - .3f) / .26f)), two = Ease.Pop(Mathf.Clamp01((clock - .4f) / .26f)); BigPlace.localScale = Vector3.one * one * (1f + .02f * Mathf.Sin(clock * 4f)); SmallPlace.localScale = Vector3.one * two;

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
                float sigh = Mathf.Sin(clock * 2.2f), up = Ease.Pop(Mathf.Clamp01((clock - .22f) / .3f)); Face.localScale = new Vector3(1f + sigh * .015f, 1f - sigh * .025f, 1f) * up;
            }
        }
    }
}
