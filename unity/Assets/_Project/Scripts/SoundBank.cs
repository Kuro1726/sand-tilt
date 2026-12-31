using UnityEngine;

namespace SandTilt
{
    /// <summary>Every sound file in the Audio folder. Filled by the Rebuild scenes menu; a clip is asked for by its file name.</summary>
    public class SoundBank : ScriptableObject { public AudioClip[] Clips = { }; }
}
