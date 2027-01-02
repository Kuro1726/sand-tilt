using System.Collections.Generic;
using UnityEngine;

namespace SandTilt
{
    /// <summary>Plays the game's sounds, music and vibration. One cue name means one moment: its sound file and its pulse.</summary>
    public class Sounds
    {
        // Milliseconds, strength, pause.
        static readonly Dictionary<string, int[]> Pulses = new Dictionary<string, int[]>
        {
            ["start_land"] = new[] { 18, 130, 0 }, ["tap"] = new[] { 12, 95, 0 }, ["belt_full"] = new[] { 16, 130, 42, 16, 130, 0 },
            ["refuse_path"] = new[] { 14, 110, 0 }, ["refuse_ice"] = new[] { 14, 110, 0 }, ["refuse_lock"] = new[] { 14, 110, 0 }, ["wall"] = new[] { 10, 80, 0 }, ["land"] = new[] { 22, 175, 0 }, ["heart"] = new[] { 12, 90, 0 },
            ["lid"] = new[] { 28, 205, 0 }, ["burst"] = new[] { 26, 215, 0 }, ["burst_gold"] = new[] { 34, 255, 0 }, ["plink"] = new[] { 8, 26, 0 }, ["crack"] = new[] { 10, 90, 0 }, ["crack_last"] = new[] { 24, 190, 0 }, ["unlock"] = new[] { 18, 180, 0 },
            ["last_grain"] = new[] { 14, 90, 0 }, ["last_full"] = new[] { 12, 200, 0 }, ["lose"] = new[] { 90, 255, 30, 220, 255, 70, 120, 210, 0 }, ["win_start"] = new[] { 34, 255, 28, 16, 130, 0 },
            ["win_hit_0"] = new[] { 16, 130, 0 }, ["win_hit_1"] = new[] { 16, 155, 0 }, ["win_hit_2"] = new[] { 16, 180, 0 }, ["win_sun"] = new[] { 34, 255, 30, 18, 140, 0 }, ["win_boat"] = new[] { 12, 120, 0 }, ["poke_boat"] = new[] { 12, 110, 0 }, ["poke"] = new[] { 9, 70, 0 },
        };

        public readonly Haptics Haptics = new Haptics();
        /// <summary>Slow motion: everything sounds as if under water.</summary>
        public bool Muffled;
        public bool SoundOn { get; private set; } = true; public bool MusicOn { get; private set; } = true;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); readonly AudioSource shots, plinks, hiss, tune, busy, alarm, won; readonly AudioSource[] voices = new AudioSource[6]; readonly AudioLowPassFilter muffle; readonly bool live;
        // Semitones of a five-note scale, so any order of buckets sounds right.
        static readonly int[] Steps = { -5, -3, 0, 2, 4 }; int step = 2, voice;
        float flow, bright, lastPlink, lastNote; bool celebrating;

        /// <summary>live = false gives a silent copy for photo tests.</summary>
        public Sounds(Transform parent, SoundBank bank, bool live)
        {
            this.live = live && bank != null; if (!this.live) return; foreach (var c in bank.Clips) clips[c.name] = c;
            SoundOn = PlayerPrefs.GetInt("sound", 1) == 1; MusicOn = PlayerPrefs.GetInt("music", 1) == 1; Haptics.On = PlayerPrefs.GetInt("buzz", 1) == 1;
            var o = new GameObject("Sounds") { hideFlags = HideFlags.DontSave }; o.transform.SetParent(parent, false);
            AudioSource Source(string loop) { var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; if (loop != null) { s.clip = clips[loop]; s.loop = true; s.volume = 0f; } return s; }
            shots = Source(null); for (int i = 0; i < voices.Length; i++) voices[i] = Source(null); plinks = Source(null); hiss = Source("hiss"); hiss.Play(); tune = Source("music"); busy = Source("music_busy"); alarm = Source("music_alarm"); won = Source("music_win");
            muffle = o.AddComponent<AudioLowPassFilter>(); muffle.cutoffFrequency = 22000f; muffle.enabled = false;
        }

        public void SetSound(bool on) { SoundOn = on; PlayerPrefs.SetInt("sound", on ? 1 : 0); PlayerPrefs.Save(); }
        public void SetMusic(bool on) { MusicOn = on; PlayerPrefs.SetInt("music", on ? 1 : 0); PlayerPrefs.Save(); }
        public void SetBuzz(bool on) { Haptics.On = on; PlayerPrefs.SetInt("buzz", on ? 1 : 0); PlayerPrefs.Save(); if (on) Haptics.Play(20, 180, 0); }

        public void Cue(string name, float volume = 1f)
        {
            if (!live) return; if (Pulses.TryGetValue(name, out var pulse)) Haptics.Play(pulse);
            if (SoundOn) shots.PlayOneShot(clips[name], volume);
        }

        /// <summary>A pitch for the next bucket, never the same twice in a row.</summary>
        public float NextPitch() { step = (step + Random.Range(1, Steps.Length)) % Steps.Length; return Mathf.Pow(2f, Steps[step] / 12f); }

        /// <summary>A cue at another pitch. A source has one pitch for all it plays, so these take turns on sources of their own.</summary>
        public void Cue(string name, float volume, float pitch)
        {
            if (!live) return; if (Pulses.TryGetValue(name, out var pulse)) Haptics.Play(pulse); if (!SoundOn) return;
            var s = voices[voice = (voice + 1) % voices.Length]; s.pitch = pitch; s.PlayOneShot(clips[name], volume);
        }

        public void Note(int step, float volume = 1f) => Cue("note_" + Mathf.Clamp(step, 0, 9), volume);

        /// <summary>One grain drops into a bucket. The hiss swells with the flow; every tenth of the way up is one note higher.</summary>
        public void Grain(float share, int newStep)
        {
            if (!live) return; flow += .05f; bright = Mathf.Max(bright, share); Haptics.Play(8, 24 + Mathf.RoundToInt(50f * share), 0);
            if (newStep > 0 && Time.unscaledTime - lastNote > .035f) { lastNote = Time.unscaledTime; Note(newStep - 1, (.1f + .01f * newStep) / .18f); }
        }

        /// <summary>A loose grain hits the belt.</summary>
        public void Plink()
        {
            if (!live || Time.unscaledTime - lastPlink < .05f) return; lastPlink = Time.unscaledTime; Haptics.Play(Pulses["plink"]);
            if (SoundOn) { plinks.pitch = Random.Range(.63f, 1.37f); plinks.PlayOneShot(clips["plink"], .33f); }
        }

        // The three layers start on the same sample, so switching one on is always in time.
        public void RestartMusic()
        {
            flow = bright = 0f; Muffled = celebrating = false; if (!live) return; won.Stop(); double at = AudioSettings.dspTime + .15;
            foreach (var s in new[] { tune, busy, alarm }) { s.Stop(); s.volume = 0f; s.PlayScheduled(at); }
        }
        public void Celebrate() { if (!live) return; celebrating = true; tune.Stop(); busy.Stop(); alarm.Stop(); won.volume = 1f; won.Play(); }

        /// <summary>quiet: no music now (panel open, round lost, picture not finished yet).</summary>
        public void Tick(float dt, int used, bool quiet, bool paused)
        {
            if (!live) return; flow *= Mathf.Exp(-dt * 9f); bright *= Mathf.Exp(-dt * 3f); float pull = 1f - Mathf.Exp(-dt / .05f), full = !MusicOn || paused ? 0f : celebrating ? 1f : quiet ? 0f : Muffled ? .5f : flow > .1f ? .8f : 1f;
            void To(AudioSource s, float v) => s.volume += (v - s.volume) * pull;
            To(tune, full); To(busy, used >= 4 ? full : 0f); To(alarm, used >= 5 ? full : 0f); To(won, celebrating ? full : 0f);
            To(hiss, SoundOn && !paused ? .375f * Mathf.Pow(Mathf.Min(4f, flow), .7f) : 0f); hiss.pitch = Mathf.Lerp(.7f, 1.6f, bright);
            float cut = Muffled ? 650f : 22000f; if (Muffled) muffle.enabled = true; if (!muffle.enabled) return;
            muffle.cutoffFrequency += (cut - muffle.cutoffFrequency) * (1f - Mathf.Exp(-dt / (Muffled ? .08f : .02f))); if (!Muffled && muffle.cutoffFrequency > 21000f) muffle.enabled = false;
        }
    }
}
