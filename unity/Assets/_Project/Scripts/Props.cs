using UnityEngine;

namespace SandTilt
{
    /// <summary>Puts things in the scene that belong to one round or one run, so they are never saved with it.</summary>
    public static class Props
    {
        public static Transform Node(string name, Transform parent, Vector3 at = default)
        {
            var t = new GameObject(name) { hideFlags = HideFlags.DontSave }.transform; t.SetParent(parent, false); t.localPosition = at; return t;
        }

        public static T Place<T>(T prefab, Transform parent, Vector3 at = default) where T : Component
        {
            var o = Object.Instantiate(prefab, parent, false); o.name = prefab.name; o.gameObject.hideFlags = HideFlags.DontSave; o.transform.localPosition = at; return o;
        }
    }
}
