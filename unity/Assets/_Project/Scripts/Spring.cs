using UnityEngine;

namespace SandTilt
{
    /// <summary>A damped spring that rests at zero. Kick it by adding to <see cref="V"/>.</summary>
    public struct Spring
    {
        public float X, V;
        readonly float stiffness, damping;

        public Spring(float stiffness, float damping) { X = V = 0f; this.stiffness = stiffness; this.damping = damping; }

        public void Step(float dt)
        {
            // Four sub-steps keep stiff springs stable at 30 fps.
            for (int i = 0; i < 4; i++)
            {
                V += (-stiffness * X - damping * V) * dt / 4f;
                X += V * dt / 4f;
            }
        }
    }

    public static class Ease
    {
        public static float Out(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        /// <summary>Goes a little too far and settles at 1.</summary>
        public static float Pop(float t) => 1f + 2.7f * Mathf.Pow(t - 1f, 3f) + 1.7f * Mathf.Pow(t - 1f, 2f);
        public static float In(float t) { t = Mathf.Clamp01(t); return t * t * t; }
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
