using UnityEngine;

namespace SandTilt
{
    /// <summary>The ice around a bucket. One crystal for every bucket still to fill; cracks appear as it weakens.</summary>
    public class IceBlock : MonoBehaviour
    {
        [Tooltip("The most a level may ask for is the number of crystals here.")] public Transform[] Crystals; public GameObject[] Cracks; int max;

        public void Begin(int amount) { max = amount; Show(amount); }

        public void Show(int left)
        {
            for (int i = 0; i < Crystals.Length; i++) { Crystals[i].gameObject.SetActive(i < left); if (i >= left) continue; var q = Crystals[i].localPosition; q.x = (i - (left - 1) / 2f) * Mathf.Min(.22f, .8f / left); Crystals[i].localPosition = q; }
            int hurt = Mathf.CeilToInt((1f - left / (float)max) * Cracks.Length); for (int i = 0; i < Cracks.Length; i++) Cracks[i].SetActive(i < hurt);
        }
    }
}
