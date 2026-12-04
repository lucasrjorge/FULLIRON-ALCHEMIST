using System;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public static class EffectAudio
    {
        const int SampleRate = 44100;
        static AudioClip click;
        static AudioClip explosion;
        static AudioClip wind;
        static AudioClip teleport;
        static AudioClip fire;
        static AudioClip whoosh;

        public static AudioClip Click()
        {
            if (click != null)
                return click;

            const float duration = 0.045f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];
            var random = new System.Random(17);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Exp(-t * 90f);
                float tone = Mathf.Sin(2f * Mathf.PI * 2200f * t);
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                samples[i] = (tone * 0.7f + noise * 0.3f) * envelope * 0.45f;
            }

            click = AudioClip.Create("GeigerClick", count, 1, SampleRate, false);
            click.SetData(samples, 0);
            return click;
        }

        public static AudioClip Explosion()
        {
            if (explosion != null)
                return explosion;

            const float duration = 2.4f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];
            var random = new System.Random(29);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float envelope = Mathf.Exp(-t * 2.2f);
                float rumble = Mathf.Sin(2f * Mathf.PI * (52f - t * 9f) * t);
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                samples[i] = (noise * 0.65f + rumble * 0.35f) * envelope * 0.8f;
            }

            explosion = AudioClip.Create("RadiationExplosion", count, 1, SampleRate, false);
            explosion.SetData(samples, 0);
            return explosion;
        }

        public static AudioClip Wind()
        {
            if (wind != null)
                return wind;

            const float duration = 2f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];
            var random = new System.Random(41);
            float low = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, noise, 0.035f);
                float envelope = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 0.7f * t);
                samples[i] = low * envelope * 0.5f;
            }

            wind = AudioClip.Create("HurricaneWind", count, 1, SampleRate, false);
            wind.SetData(samples, 0);
            return wind;
        }

        public static AudioClip Teleport()
        {
            if (teleport != null)
                return teleport;

            const float duration = 0.55f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float progress = t / duration;
                float frequency = Mathf.Lerp(1400f, 220f, progress);
                float envelope = Mathf.Sin(Mathf.PI * progress);
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * 0.4f;
            }

            teleport = AudioClip.Create("Teleport", count, 1, SampleRate, false);
            teleport.SetData(samples, 0);
            return teleport;
        }

        public static AudioClip Fire()
        {
            if (fire != null)
                return fire;

            const float duration = 2f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];
            var random = new System.Random(53);
            float low = 0f;

            for (int i = 0; i < count; i++)
            {
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, noise, 0.08f);
                float crackle = random.NextDouble() < 0.004 ? noise * 1.5f : 0f;
                samples[i] = (low * 0.35f + crackle) * 0.5f;
            }

            fire = AudioClip.Create("FireLoop", count, 1, SampleRate, false);
            fire.SetData(samples, 0);
            return fire;
        }

        public static AudioClip Whoosh()
        {
            if (whoosh != null)
                return whoosh;

            const float duration = 0.7f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            var samples = new float[count];
            var random = new System.Random(67);
            float low = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                low = Mathf.Lerp(low, noise, 0.12f);
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                samples[i] = low * envelope * 0.55f;
            }

            whoosh = AudioClip.Create("Whoosh", count, 1, SampleRate, false);
            whoosh.SetData(samples, 0);
            return whoosh;
        }
    }
}
