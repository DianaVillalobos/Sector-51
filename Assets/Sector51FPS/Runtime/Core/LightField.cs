using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    public struct LightSample
    {
        public float Intensity;
        public float Warm;
        public float Cool;
        public float Amber;

        public LightSample(float intensity, float warm)
            : this(intensity, warm, 0f, 0f)
        {
        }

        public LightSample(float intensity, float warm, float cool, float amber)
        {
            Intensity = intensity;
            Warm = warm;
            Cool = cool;
            Amber = amber;
        }
    }

    /// <summary>
    /// Baked approximation of static emergency and CRT lights, sampled by the renderer.
    /// Keeps per-pixel lighting cheap and deterministic.
    /// </summary>
    public sealed class LightField
    {
        private readonly int width;
        private readonly int height;
        private readonly float[] intensity;
        private readonly float[] warm;
        private readonly float[] cool;
        private readonly float[] amber;

        public LightField(GridMap map, IReadOnlyList<LightSource> sources)
        {
            width = map.Width;
            height = map.Height;
            intensity = new float[width * height];
            warm = new float[width * height];
            cool = new float[width * height];
            amber = new float[width * height];
            Rebuild(sources);
        }

        /// <summary>Recalculates the baked light field after a power state change.</summary>
        public void Rebuild(IReadOnlyList<LightSource> sources)
        {
            for (int i = 0; i < intensity.Length; i++)
            {
                intensity[i] = 0f;
                warm[i] = 0f;
                cool[i] = 0f;
                amber[i] = 0f;
            }

            for (int i = 0; i < sources.Count; i++)
            {
                LightSource source = sources[i];
                if (source == null || source.Strength <= 0f)
                    continue;

                int minX = Mathf.Max(0, Mathf.FloorToInt(source.Position.x - source.Radius));
                int maxX = Mathf.Min(width - 1, Mathf.FloorToInt(source.Position.x + source.Radius));
                int minY = Mathf.Max(0, Mathf.FloorToInt(source.Position.y - source.Radius));
                int maxY = Mathf.Min(height - 1, Mathf.FloorToInt(source.Position.y + source.Radius));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        Vector2 center = new Vector2(x + 0.5f, y + 0.5f);
                        float distance = Vector2.Distance(center, source.Position);
                        if (distance >= source.Radius)
                            continue;

                        float falloff = 1f - distance / source.Radius;
                        float value = falloff * falloff * source.Strength;
                        int index = y * width + x;
                        intensity[index] += value;
                        if (source.Red)
                            warm[index] += value;
                        if (source.Cool)
                            cool[index] += value;
                        if (source.Amber)
                            amber[index] += value;
                    }
                }
            }

            for (int i = 0; i < intensity.Length; i++)
            {
                intensity[i] = Mathf.Clamp01(intensity[i]);
                warm[i] = Mathf.Clamp01(warm[i]);
                cool[i] = Mathf.Clamp01(cool[i]);
                amber[i] = Mathf.Clamp01(amber[i]);
            }
        }

        public LightSample Sample(float x, float y)
        {
            float fx = Mathf.Clamp(x, 0f, width - 0.001f);
            float fy = Mathf.Clamp(y, 0f, height - 0.001f);
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            int x1 = Mathf.Min(x0 + 1, width - 1);
            int y1 = Mathf.Min(y0 + 1, height - 1);
            float tx = fx - x0;
            float ty = fy - y0;

            float i00 = intensity[y0 * width + x0];
            float i10 = intensity[y0 * width + x1];
            float i01 = intensity[y1 * width + x0];
            float i11 = intensity[y1 * width + x1];
            float w00 = warm[y0 * width + x0];
            float w10 = warm[y0 * width + x1];
            float w01 = warm[y1 * width + x0];
            float w11 = warm[y1 * width + x1];
            float c00 = cool[y0 * width + x0];
            float c10 = cool[y0 * width + x1];
            float c01 = cool[y1 * width + x0];
            float c11 = cool[y1 * width + x1];
            float m00 = amber[y0 * width + x0];
            float m10 = amber[y0 * width + x1];
            float m01 = amber[y1 * width + x0];
            float m11 = amber[y1 * width + x1];

            float a = Mathf.Lerp(i00, i10, tx);
            float b = Mathf.Lerp(i01, i11, tx);
            float c = Mathf.Lerp(w00, w10, tx);
            float d = Mathf.Lerp(w01, w11, tx);
            float e = Mathf.Lerp(c00, c10, tx);
            float f = Mathf.Lerp(c01, c11, tx);
            float g = Mathf.Lerp(m00, m10, tx);
            float h = Mathf.Lerp(m01, m11, tx);
            return new LightSample(Mathf.Lerp(a, b, ty), Mathf.Lerp(c, d, ty),
                Mathf.Lerp(e, f, ty), Mathf.Lerp(g, h, ty));
        }
    }
}
