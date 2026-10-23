using UnityEngine;

namespace YBR.Core
{
    /// <summary>Placeholder sounds synthesized at runtime so the graybox has audio cues before real SFX exist.</summary>
    public static class ProceduralSfx
    {
        const int k_SampleRate = 44100;

        /// <summary>Two short yips with a falling pitch.</summary>
        public static AudioClip CreateBark()
        {
            const float duration = 0.32f;
            var data = new float[(int)(duration * k_SampleRate)];
            AddYip(data, 0.00f, 0.11f, 950f, 520f);
            AddYip(data, 0.16f, 0.12f, 900f, 480f);
            return Build("Bark", data);
        }

        /// <summary>A soft two-note chime for completed objectives.</summary>
        public static AudioClip CreateChime()
        {
            const float duration = 1.2f;
            var data = new float[(int)(duration * k_SampleRate)];
            AddBell(data, 0.00f, 880f, 0.25f);
            AddBell(data, 0.12f, 1318.5f, 0.2f);
            return Build("Chime", data);
        }

        /// <summary>A seamless looping bed of low, gusting noise.</summary>
        public static AudioClip CreateWindLoop()
        {
            const float duration = 6f;
            int count = (int)(duration * k_SampleRate);
            var data = new float[count];
            var random = new System.Random(7);
            float low = 0f, lower = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += (white - low) * 0.02f;
                lower += (low - lower) * 0.05f;
                float t = (float)i / count;
                // Whole-number cycles over the clip keep the loop seamless.
                float gust = 0.6f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI * 2f) + 0.15f * Mathf.Sin(t * 2f * Mathf.PI * 5f + 1f);
                data[i] = (low * 2.5f + lower * 3f) * gust;
            }

            // Crossfade the ends so the filter's start-up does not click on wrap.
            int fade = k_SampleRate / 4;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                data[i] = data[i] * w + data[count - fade + i] * (1f - w);
            }

            return Build("WindLoop", data);
        }

        /// <summary>The house hitting the ground.</summary>
        public static AudioClip CreateThump()
        {
            const float duration = 1.4f;
            var data = new float[(int)(duration * k_SampleRate)];
            var random = new System.Random(3);
            float noise = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / k_SampleRate;
                float hz = Mathf.Lerp(70f, 38f, Mathf.Clamp01(t * 2f));
                noise += ((float)(random.NextDouble() * 2.0 - 1.0) - noise) * 0.08f;
                float envelope = Mathf.Exp(-t * 5f) * Mathf.Clamp01(t * 400f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * hz * t) * 0.8f + noise * 1.5f * Mathf.Exp(-t * 12f)) * envelope;
            }

            return Build("Thump", data);
        }

        static void AddYip(float[] data, float start, float length, float fromHz, float toHz)
        {
            int begin = (int)(start * k_SampleRate);
            int count = (int)(length * k_SampleRate);
            float phase = 0f;
            var random = new System.Random(begin);
            for (int i = 0; i < count && begin + i < data.Length; i++)
            {
                float t = (float)i / count;
                float hz = Mathf.Lerp(fromHz, toHz, t);
                phase += 2f * Mathf.PI * hz / k_SampleRate;
                float envelope = Mathf.Sin(Mathf.PI * t) * (1f - t * 0.5f);
                float tone = Mathf.Sin(phase) + 0.45f * Mathf.Sin(phase * 2f) + 0.2f * Mathf.Sin(phase * 3f);
                float noise = (float)(random.NextDouble() * 2.0 - 1.0) * 0.15f;
                data[begin + i] += (tone * 0.35f + noise) * envelope;
            }
        }

        static void AddBell(float[] data, float start, float hz, float gain)
        {
            int begin = (int)(start * k_SampleRate);
            for (int i = begin; i < data.Length; i++)
            {
                float t = (float)(i - begin) / k_SampleRate;
                float envelope = Mathf.Exp(-t * 4f) * Mathf.Clamp01(t * 200f);
                data[i] += gain * envelope * (Mathf.Sin(2f * Mathf.PI * hz * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * hz * t));
            }
        }

        static AudioClip Build(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, k_SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
