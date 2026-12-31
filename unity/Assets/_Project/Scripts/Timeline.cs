using System;
using System.Collections;
using System.Collections.Generic;

namespace SandTilt
{
    /// <summary>Runs small animation scripts from our own clock, so slow motion, freezes and photo tests all work the same way.</summary>
    public class Timeline
    {
        readonly List<Stack<IEnumerator>> running = new List<Stack<IEnumerator>>();
        float delta;

        public void Run(IEnumerator script) { var s = new Stack<IEnumerator>(); s.Push(script); running.Add(s); }
        public void After(float seconds, Action then) => Run(Later(seconds, then));
        public void Clear() => running.Clear();

        public void Tick(float dt)
        {
            delta = dt; int count = running.Count;
            for (int i = 0; i < count && i < running.Count; i++) if (!Advance(running[i])) { running.RemoveAt(i); i--; count--; }
        }

        static bool Advance(Stack<IEnumerator> s)
        {
            while (s.Count > 0)
            {
                if (!s.Peek().MoveNext()) { s.Pop(); continue; }
                if (s.Peek().Current is IEnumerator inner) { s.Push(inner); continue; }
                return true;
            }
            return false;
        }

        public IEnumerator Over(float seconds, Action<float> step) { for (float t = 0f; t < seconds;) { t += delta; step(Math.Min(1f, t / seconds)); yield return null; } }
        public IEnumerator Wait(float seconds) { for (float t = delta; t < seconds; t += delta) yield return null; }
        IEnumerator Later(float seconds, Action then) { yield return Wait(seconds); then(); }
    }
}
