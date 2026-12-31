using UnityEngine;

namespace SandTilt
{
    /// <summary>Keeps its children clear of the camera hole and the rounded corners of the phone.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect last;
        void OnEnable() => Fit();
        void Update() { if (Screen.safeArea != last) Fit(); }

        void Fit()
        {
            last = Screen.safeArea; if (Screen.width < 1 || Screen.height < 1) return; var t = (RectTransform)transform;
            t.anchorMin = new Vector2(last.xMin / Screen.width, last.yMin / Screen.height); t.anchorMax = new Vector2(last.xMax / Screen.width, last.yMax / Screen.height); t.offsetMin = t.offsetMax = Vector2.zero;
        }
    }
}
