using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>
    /// The first thing on screen. It opens on the same picture as the phone's start-up image: the whole gang jumping about on the beach. The name drops in, sand pours from it,
    /// and the bar shows how much of the Game scene is really loaded. It stays on top while the game builds its board; only when it lifts does the round begin.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        public Canvas Canvas; public CanvasGroup Cover, Foot; public RectTransform Scenery, Rays, Hero, Shadow, Logo; public RectTransform[] Grains, Friends, FriendShadows; public float[] Heights; public GameObject Laugh; public Image Bar, Painting; public Text Words, Version;
        [Tooltip("On a fast phone the bar still takes this long, or the screen would only flash.")] public float ShortestTime = 1.6f;

        /// <summary>True while the game is hidden behind this screen.</summary>
        public static bool Covering { get; private set; }
        float clock, share, cheer = -1f; string loading = "LOADING"; bool told; Spring squash = new Spring(260, 9);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => Covering = false;

        IEnumerator Start()
        {
            Application.targetFrameRate = 60; Covering = true;
            Application.backgroundLoadingPriority = ThreadPriority.High; // nobody is playing yet: spend more of each frame on setting up the scene, or slow phones wait long at a full bar
            DontDestroyOnLoad(gameObject); Version.text = "v" + Application.version; Show(0f, 0f); yield return null;
            // The words come first: a scene that waits for permission holds up everything queued behind it, on a phone also the words.
            for (float t = 0f; !Language.Ready && t < 10f; t += Time.unscaledDeltaTime) { yield return null; Show(Mathf.Min(Time.unscaledDeltaTime, 1f / 30f), 0f); }
            var load = SceneManager.LoadSceneAsync("Game"); load.allowSceneActivation = false; // Unity stops at 0.9 until we let the scene in
            while (share < 1f) { yield return null; float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); Show(dt, clock < .45f ? 0f : Mathf.MoveTowards(share, load.progress / .9f, dt / ShortestTime)); }
            for (float t = 0f; t < .55f; t += Time.unscaledDeltaTime) { yield return null; Show(Mathf.Min(Time.unscaledDeltaTime, 1f / 30f), 1f); } // the bucket jumps for joy
            load.allowSceneActivation = true; while (!load.isDone) yield return null; yield return null; yield return null;
            Covering = false; Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
            for (float t = 0f; t < 1f; t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f) / .34f) { Cover.alpha = 1f - t * t; Cover.transform.localScale = Vector3.one * (1f + .1f * t * t); yield return null; }
            Destroy(gameObject);
        }

        static float Scatter(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + 4.1f) * 43758.547f, 1f);

        public void Show(float dt, float toShare)
        {
            clock += dt; if (toShare >= 1f && share < 1f) cheer = clock; share = toShare; squash.Step(dt);
            Bar.fillAmount = Mathf.Lerp(.07f, 1f, share); if (!told && Application.isPlaying && Language.Ready) { told = true; loading = Language.Say("loading"); } string words = loading + new string('.', 1 + (int)(clock * 2.6f) % 3); if (Words.text != words) Words.text = words;
            float foot = Ease.Out((clock - .3f) / .3f); Foot.alpha = foot; ((RectTransform)Foot.transform).anchoredPosition = new Vector2(0f, -40f * (1f - foot));

            // The name falls from above and lands with a bounce; the bucket feels it.
            float fall = Mathf.Clamp01((clock - .12f) / .26f), landed = clock - .38f; Logo.gameObject.SetActive(clock > .12f);
            Logo.anchoredPosition = new Vector2(0f, 620f * (1f - fall * fall)); float shake = landed > 0f ? Mathf.Exp(-landed * 7f) * Mathf.Sin(landed * 26f) : 0f;
            Logo.localScale = new Vector3(1f + shake * .1f, 1f - shake * .14f, 1f); Logo.localRotation = Quaternion.Euler(0f, 0f, 1.1f * Mathf.Sin(clock * 1.9f) * Mathf.Clamp01(landed)); if (landed > 0f && landed - dt <= 0f) squash.V -= 1.5f;

            float hop = cheer < 0f ? -1f : (clock - cheer) / .42f, air = hop > 0f && hop < 1f ? Mathf.Sin(hop * Mathf.PI) : 0f; if (hop >= 1f && (clock - dt - cheer) / .42f < 1f) squash.V -= 2.4f;
            float breath = Mathf.Sin(clock * 3f) * .008f * Mathf.Clamp01(clock * 2f) + squash.X; Hero.anchoredPosition = new Vector2(0f, 34f * air); Hero.localScale = new Vector3(1f - breath - .03f * air, 1f + breath + .05f * air, 1f); Hero.localRotation = Quaternion.Euler(0f, 0f, 1.2f * Mathf.Sin(clock * 1.7f) * Mathf.Clamp01(clock * 2f));
            Shadow.localScale = Vector3.one * (1f - .22f * air); if (Laugh.activeSelf != cheer >= 0f) Laugh.SetActive(cheer >= 0f);
            // Each friend hops to its own beat, squashing as it lands. Heights is how high; the picture opens with them already in the air.
            for (int i = 0; i < Friends.Length; i++)
            {
                float beat = Mathf.Repeat(clock / (.74f + .1f * i) + .36f + .13f * i, 1f), up = 4f * beat * (1f - beat), push = Mathf.Max(0f, 1f - up * 5f), stretch = Mathf.Abs(1f - 2f * beat) * .05f * (1f - push); var f = Friends[i];
                f.anchoredPosition = new Vector2(0f, Heights[i] * up); f.localScale = new Vector3(1f + .09f * push - stretch, 1f - .12f * push + stretch, 1f); f.localRotation = Quaternion.Euler(0f, 0f, (i == 1 ? -1f : 1f) * (4f + 7f * Mathf.Sin(clock * 2.3f + i * 2f + 1f))); FriendShadows[i].localScale = Vector3.one * (1f - .4f * up);
            }

            Vector2 screen = ((RectTransform)Canvas.transform).rect.size, art = Painting.sprite.rect.size; Painting.rectTransform.sizeDelta = art * Mathf.Max(screen.x / art.x, screen.y / art.y); // fills the screen, cropped where it must be
            Scenery.localScale = Vector3.one * (1f + .03f * Ease.Smooth(clock / 4f)); Rays.localRotation = Quaternion.Euler(0f, 0f, clock * 6f);
            for (int i = 0; i < Grains.Length; i++)
            {
                float seed = Scatter(i), t = Mathf.Repeat(clock / Mathf.Lerp(.55f, .85f, seed) + Scatter(i + 50), 1f), side = Scatter(i + 90) * 2f - 1f; var g = Grains[i]; bool on = clock > .5f + .3f * seed && share < 1f; if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on);
                g.anchoredPosition = new Vector2(side * Mathf.Lerp(150f, 90f, t), Mathf.Lerp(120f, -80f, t * t)); g.localRotation = Quaternion.Euler(0f, 0f, t * 300f + i * 40f); g.localScale = Vector3.one * Mathf.Min(1f, Mathf.Min(t * 8f, (1f - t) * 8f));
            }
        }
    }
}
