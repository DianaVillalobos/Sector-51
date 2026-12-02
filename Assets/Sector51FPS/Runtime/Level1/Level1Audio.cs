using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Minimal procedural audio for Level 1. It uses Unity's existing AudioSource/AudioClip
    /// pipeline and generates its samples in code; no audio assets or third-party systems.
    /// </summary>
    public sealed class Level1Audio : MonoBehaviour
    {
        private const int Rate = 22050;
        private AudioSource ambient;
        private AudioSource effects;

        public void Initialise(bool enabled)
        {
            if (!enabled || ambient != null)
                return;

            ambient = gameObject.AddComponent<AudioSource>();
            ambient.clip = CreateWind();
            ambient.loop = true;
            ambient.volume = 0.16f;
            ambient.playOnAwake = false;
            ambient.Play();

            effects = gameObject.AddComponent<AudioSource>();
            effects.loop = false;
            effects.volume = 0.28f;
        }

        public void Play(string cue)
        {
            if (effects == null)
                return;

            switch (cue)
            {
                case "radio": effects.PlayOneShot(CreateTone(0.5f, 620f, 0.18f, true)); break;
                case "alarm": effects.PlayOneShot(CreateTone(0.42f, 880f, 0.3f, false)); break;
                case "door": effects.PlayOneShot(CreateTone(0.28f, 130f, 0.24f, true)); break;
                case "pickup": effects.PlayOneShot(CreateTone(0.22f, 460f, 0.18f, false)); break;
                case "complete": effects.PlayOneShot(CreateTone(0.9f, 330f, 0.16f, false)); break;
                case "power": effects.PlayOneShot(CreateTone(1.1f, 190f, 0.12f, false)); break;
                case "puzzle": effects.PlayOneShot(CreateTone(0.35f, 740f, 0.08f, false)); break;
                case "error": effects.PlayOneShot(CreateTone(0.3f, 170f, 0.2f, true)); break;
            }
        }

        private static AudioClip CreateWind()
        {
            int length = Rate * 3;
            float[] data = new float[length];
            float low = 0f;
            for (int i = 0; i < length; i++)
            {
                float white = Mathf.PerlinNoise(i * 0.0021f, 0.3f) * 2f - 1f;
                low = Mathf.Lerp(low, white, 0.06f);
                float gust = 0.55f + 0.45f * Mathf.Sin(i / (float)Rate * Mathf.PI * 2f / 3f);
                data[i] = low * gust * 0.5f;
            }
            AudioClip clip = AudioClip.Create("sector51_wind", length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTone(float seconds, float frequency, float noise, bool descending)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            float[] data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float envelope = 1f - i / (float)length;
                float f = descending ? frequency * (1f - 0.5f * t / seconds) : frequency;
                float wave = Mathf.Sin(2f * Mathf.PI * f * t);
                float hiss = (Mathf.PerlinNoise(i * 0.07f, 1f) * 2f - 1f) * noise;
                data[i] = (wave * (1f - noise) + hiss) * envelope * 0.55f;
            }
            AudioClip clip = AudioClip.Create("sector51_cue", length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
