using UnityEngine;

namespace Sector51.FPS
{
    public sealed class PixelTexture
    {
        public int Width { get; }
        public int Height { get; }
        public Color32[] Pixels { get; }

        public PixelTexture(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color32[width * height];
        }

        public void Set(int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return;
            Pixels[y * Width + x] = color;
        }

        public Color32 Sample(int x, int y)
        {
            x = ((x % Width) + Width) % Width;
            y = ((y % Height) + Height) % Height;
            return Pixels[y * Width + x];
        }
    }

    public static class PixelColor
    {
        public static Color32 C(byte r, byte g, byte b, byte a = 255)
        {
            return new Color32(r, g, b, a);
        }

        public static Color32 Mix(Color32 a, Color32 b, float t)
        {
            if (t <= 0f) return a;
            if (t >= 1f) return b;
            int weight = (int)(t * 256f);
            return new Color32(
                (byte)(a.r + ((b.r - a.r) * weight >> 8)),
                (byte)(a.g + ((b.g - a.g) * weight >> 8)),
                (byte)(a.b + ((b.b - a.b) * weight >> 8)),
                (byte)(a.a + ((b.a - a.a) * weight >> 8)));
        }

        public static Color32 Scale(Color32 c, float value)
        {
            if (value < 0f) value = 0f;
            else if (value > 2f) value = 2f;
            int r = (int)(c.r * value + 0.5f);
            int g = (int)(c.g * value + 0.5f);
            int b = (int)(c.b * value + 0.5f);
            return new Color32(
                r < 0 ? (byte)0 : r > 255 ? (byte)255 : (byte)r,
                g < 0 ? (byte)0 : g > 255 ? (byte)255 : (byte)g,
                b < 0 ? (byte)0 : b > 255 ? (byte)255 : (byte)b,
                c.a);
        }

        // Q8 fixed-point helpers used by the hot rendering loops.
        public static Color32 ScaleQ8(Color32 c, int scale)
        {
            return new Color32(
                ByteQ8(c.r, scale),
                ByteQ8(c.g, scale),
                ByteQ8(c.b, scale),
                c.a);
        }

        public static Color32 MixQ8(Color32 a, Color32 b, int weight)
        {
            if (weight <= 0) return a;
            if (weight >= 256) return b;
            return new Color32(
                (byte)(a.r + ((b.r - a.r) * weight >> 8)),
                (byte)(a.g + ((b.g - a.g) * weight >> 8)),
                (byte)(a.b + ((b.b - a.b) * weight >> 8)),
                (byte)(a.a + ((b.a - a.a) * weight >> 8)));
        }

        private static byte ByteQ8(byte value, int scale)
        {
            int result = (value * scale + 128) >> 8;
            return result < 0 ? (byte)0 : result > 255 ? (byte)255 : (byte)result;
        }

        public static int Hash(int x, int y, int salt = 0)
        {
            unchecked
            {
                int h = unchecked(x * 374761393 + y * 668265263 + salt * -2048144777);
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }
    }
}
