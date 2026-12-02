using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Low-resolution frame buffer. Origin is bottom-left, matching Texture2D.
    /// </summary>
    public sealed class FrameBuffer
    {
        public int Width { get; }
        public int Height { get; }
        public Color32[] Pixels { get; }

        private readonly Texture2D texture;

        public FrameBuffer(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color32[width * height];
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Sector51_FrameBuffer",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0
            };
            Clear(new Color32(4, 6, 10, 255));
            Apply();
        }

        public Texture2D Texture => texture;

        public void Clear(Color32 color)
        {
            for (int i = 0; i < Pixels.Length; i++)
                Pixels[i] = color;
        }

        public void Set(int x, int y, Color32 color)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return;
            Pixels[y * Width + x] = color;
        }

        public Color32 Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return new Color32(0, 0, 0, 255);
            return Pixels[y * Width + x];
        }

        public void FillRect(int x, int y, int width, int height, Color32 color)
        {
            int x1 = Mathf.Min(Width, x + width);
            int y1 = Mathf.Min(Height, y + height);
            for (int py = Mathf.Max(0, y); py < y1; py++)
            {
                int row = py * Width;
                for (int px = Mathf.Max(0, x); px < x1; px++)
                    Pixels[row + px] = color;
            }
        }

        public void FrameRect(int x, int y, int width, int height, Color32 color)
        {
            FillRect(x, y, width, 1, color);
            FillRect(x, y + height - 1, width, 1, color);
            FillRect(x, y, 1, height, color);
            FillRect(x + width - 1, y, 1, height, color);
        }

        public void Apply()
        {
            texture.SetPixels32(Pixels);
            texture.Apply(false, false);
        }
    }
}
