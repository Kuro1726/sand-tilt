using UnityEngine;
using UnityEngine.UI;

namespace SandTilt
{
    /// <summary>A text that follows the language. An icon in front of it moves along, because words differ in length.</summary>
    [RequireComponent(typeof(Text))]
    public class LocalText : MonoBehaviour
    {
        public string Key; [Tooltip("Fills {0}, such as the number of a level. 0: nothing to fill.")] public int Number; public RectTransform Icon;

        public void Refresh()
        {
            var t = GetComponent<Text>(); t.text = Number > 0 ? Language.Say(Key, Number) : Language.Say(Key);
            if (Icon != null) Icon.anchoredPosition = new Vector2(-t.preferredWidth / 2f - t.fontSize * .24f, Icon.anchoredPosition.y);
        }
        public void Refresh(string key) { Key = key; Refresh(); }
        public static void RefreshAll(Component under) { foreach (var t in under.GetComponentsInChildren<LocalText>(true)) t.Refresh(); }
    }
}
