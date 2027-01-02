using System;
using UnityEngine;

namespace SandTilt
{
    /// <summary>Phone vibration with adjustable strength. Each pulse is: milliseconds, strength 0-255, pause after.</summary>
    public class Haptics
    {
        public bool On = true;
        /// <summary>A bucket is in the air: only its tap and its landing may be felt, so weak pulses are left out.</summary>
        public bool Flying;
        float lastBig = -9f, lastSoft = -9f;

        /// <summary>Weak single pulses give way to strong ones, so a stream of sand never blurs a hit.</summary>
        public void Play(params int[] p)
        {
            if (!On || p.Length < 3) return; float now = Time.unscaledTime;
            if (p.Length == 3 && p[1] < 80) { if (Flying || now - lastBig < .17f || now - lastSoft < .09f) return; lastSoft = now; } else lastBig = now;
            int n = p.Length / 3; var ms = new long[1 + n * 2]; var power = new int[1 + n * 2];
            for (int i = 0; i < n; i++) { ms[1 + i * 2] = p[i * 3]; power[1 + i * 2] = Mathf.Clamp(p[i * 3 + 1], 1, 255); if (i < n - 1) ms[2 + i * 2] = p[i * 3 + 2]; }
            Send(ms, power);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject vibrator, game; AndroidJavaClass effects; bool tried;

        void Send(long[] ms, int[] power)
        {
            if (!tried) Find();
            if (vibrator == null) return;
            // An array of pulses and pauses, played once. Counted as game vibration, so it works even when touch feedback is off.
            using (var effect = effects.CallStatic<AndroidJavaObject>("createWaveform", Trim(ms), Trim(power), -1)) vibrator.Call("vibrate", effect, game);
        }

        // The pause after the last pulse is not played, so it is left out.
        static T[] Trim<T>(T[] a) { Array.Resize(ref a, a.Length - 1); return a; }

        void Find()
        {
            tried = true;
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION")) if (version.GetStatic<int>("SDK_INT") < 26) return; // older phones cannot set the strength
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    var found = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"); if (found == null || !found.Call<bool>("hasVibrator")) return;
                    effects = new AndroidJavaClass("android.os.VibrationEffect");
                    using (var b = new AndroidJavaObject("android.media.AudioAttributes$Builder")) { b.Call<AndroidJavaObject>("setUsage", 14).Dispose(); b.Call<AndroidJavaObject>("setContentType", 4).Dispose(); game = b.Call<AndroidJavaObject>("build"); }
                    vibrator = found;
                }
            }
            catch (Exception e) { Debug.LogWarning("No vibration: " + e.Message); }
        }

        /// <summary>Never called. Unity asks for the vibration permission only when it sees this call in the code, so the build must not strip it.</summary>
        [UnityEngine.Scripting.Preserve] public static void AskPermission() => Handheld.Vibrate();
#else
        void Send(long[] ms, int[] power) { }
#endif
    }
}
