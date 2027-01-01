using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>A big word that falls in letter by letter, so every letter is its own text.</summary>
    public class LetterWord : MonoBehaviour
    {
        public string Key; public RectTransform[] Letters; [Tooltip("Units between two letters, and for a space.")] public float Gap = 3f, Space = 34f; [Tooltip("A smaller line that pops in under the letters. May be empty.")] public RectTransform Line;
        float clock;

        /// <summary>Spreads the word of the chosen language over the letters.</summary>
        public void Refresh()
        {
            string word = Language.Say(Key); var wide = new float[Letters.Length]; int n = 0; float all = 0f, gap = 0f;
            foreach (char c in word) { if (c == ' ') { gap = Space; continue; } var t = Letters[n].GetComponent<Text>(); t.text = c.ToString(); wide[n] = t.preferredWidth + Gap; t.rectTransform.anchoredPosition = new Vector2(all + gap + wide[n] / 2f, 0f); all += gap + wide[n]; gap = 0f; n++; }
            for (int i = 0; i < Letters.Length; i++) { Letters[i].gameObject.SetActive(i < n); Letters[i].anchoredPosition -= new Vector2(all / 2f, 0f); }
        }

        public void Show() { gameObject.SetActive(true); clock = 0f; Tick(0f); }
        public void Hide() => gameObject.SetActive(false);

        public void Tick(float dt)
        {
            if (!gameObject.activeSelf) return; clock += dt;
            if (Line != null) Line.localScale = Vector3.one * Ease.Pop(Mathf.Clamp01((clock - .45f) / .26f));
            for (int i = 0; i < Letters.Length; i++) { float u = Mathf.Clamp01((clock - i * .05f) / .28f); Letters[i].localScale = Vector3.one * Ease.Pop(u); Letters[i].anchoredPosition = new Vector2(Letters[i].anchoredPosition.x, (1f - u) * 80f); }
        }
    }
}
