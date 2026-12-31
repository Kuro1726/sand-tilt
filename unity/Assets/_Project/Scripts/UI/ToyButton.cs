using UnityEngine;
using UnityEngine.EventSystems;

namespace SandTilt
{
    /// <summary>Makes a button feel like a thick plastic key: it squashes under the finger and springs back. Runs while the game is paused.</summary>
    public class ToyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("How far the key gives way under the finger.")] [Range(0f, .2f)] public float Give = .07f;
        Spring squash = new Spring(620, 21); bool held;

        public void OnPointerDown(PointerEventData e) => held = true;
        public void OnPointerUp(PointerEventData e) { if (held) squash.V += 2.2f; held = false; }
        public void OnPointerExit(PointerEventData e) => held = false;
        void OnDisable() { held = false; squash.X = squash.V = 0f; transform.localScale = Vector3.one; }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f); if (held) { squash.X = Mathf.Lerp(squash.X, -1f, 1f - Mathf.Exp(-dt * 40f)); squash.V = 0f; } else squash.Step(dt);
            var scale = new Vector3(1f + squash.X * Give * .6f, 1f + squash.X * Give, 1f); if (transform.localScale != scale) transform.localScale = scale;
        }
    }
}
