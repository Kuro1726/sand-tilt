using System;
using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>An on/off key. Off is pressed in, darker, and its icon is crossed out, so colour is never the only sign.</summary>
    public class ToyToggle : MonoBehaviour
    {
        public Button Button; public Image Face, Icon; public Text Label;
        public Sprite FaceOn, FaceOff, IconOn, IconOff; public Color InkOff = new Color(1f, 1f, 1f, .6f);
        bool on; Action<bool> changed;

        public void Bind(bool value, Action<bool> whenChanged) { on = value; changed = whenChanged; Button.onClick.AddListener(() => { on = !on; changed(on); Show(); }); Show(); }

        /// <summary>Shows a state without telling anyone.</summary>
        public void Flip(bool value) { on = value; Show(); }

        void Show()
        {
            Face.sprite = on ? FaceOn : FaceOff; Icon.sprite = on ? IconOn : IconOff; Icon.color = on ? Color.white : InkOff; Label.color = on ? Color.white : InkOff;
            Icon.rectTransform.anchoredPosition = new Vector2(0f, on ? 5f : 0f);
        }
    }
}
