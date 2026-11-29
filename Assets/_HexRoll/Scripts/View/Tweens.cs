using System;
using System.Collections;
using UnityEngine;

namespace HexRoll.View
{
    /// <summary>Harici paket gerektirmeyen küçük animasyon yardımcıları.</summary>
    public static class Tweens
    {
        public static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
        public static float EaseInOutCubic(float x) => x < 0.5f ? 4f * x * x * x : 1f - Mathf.Pow(-2f * x + 2f, 3f) / 2f;

        public static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        public static float EaseOutBounce(float x)
        {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;
            if (x < 1f / d1) return n1 * x * x;
            if (x < 2f / d1) return n1 * (x -= 1.5f / d1) * x + 0.75f;
            if (x < 2.5f / d1) return n1 * (x -= 2.25f / d1) * x + 0.9375f;
            return n1 * (x -= 2.625f / d1) * x + 0.984375f;
        }

        /// <summary>0'dan 1'e giden t değeriyle her karede callback çağırır.</summary>
        public static IEnumerator Run(float duration, Action<float> step)
        {
            if (duration <= 0f)
            {
                step(1f);
                yield break;
            }
            float time = 0f;
            while (time < duration)
            {
                step(Mathf.Clamp01(time / duration));
                time += Time.deltaTime;
                yield return null;
            }
            step(1f);
        }
    }
}
