using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Procedural sci-fi horror pixel art for Level 3 (Zona de Contacto):
    /// human industrial structures fused with ancient obsidian/violet alien architecture.
    /// </summary>
    public static class ContactZonePixelArt
    {
        private static readonly Color32 Obsidian = PixelColor.C(18, 20, 28);
        private static readonly Color32 Basalt = PixelColor.C(31, 35, 44);
        private static readonly Color32 BasaltLight = PixelColor.C(52, 58, 70);
        private static readonly Color32 Violet = PixelColor.C(138, 78, 212);
        private static readonly Color32 VioletBright = PixelColor.C(196, 128, 255);
        private static readonly Color32 Cyan = PixelColor.C(64, 198, 204);
        private static readonly Color32 CyanBright = PixelColor.C(146, 242, 236);
        private static readonly Color32 Amber = PixelColor.C(218, 168, 56);
        private static readonly Color32 Red = PixelColor.C(214, 58, 52);
        private static readonly Color32 Transparent = PixelColor.C(0, 0, 0, 0);

        public static PixelTexture Wall(int variant)
        {
            PixelTexture tex = new PixelTexture(64, 64);
            int v = Mathf.Abs(variant) % 4;
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 baseC = v == 0 ? PixelColor.C(36, 42, 48)
                        : v == 1 ? Basalt
                        : v == 2 ? PixelColor.C(44, 48, 52)
                        : Obsidian;
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 510 + v) % 19 - 9;
                    Color32 c = PixelColor.Scale(baseC, 1f + noise * 0.012f);

                    if (v == 0 || v == 2)
                    {
                        if (y % 16 == 0 || x % 32 == 0) c = PixelColor.Scale(c, 0.56f);
                        else if (y % 16 == 1 || x % 32 == 1) c = PixelColor.Scale(c, 1.14f);
                        if (v == 2 && y >= 42 && y <= 49)
                            c = (x + y) % 10 < 5 ? PixelColor.C(132, 96, 30) : PixelColor.C(24, 24, 28);
                        // Creeping alien obsidian veins
                        int vein = Mathf.RoundToInt(22f + Mathf.Sin(y * 0.22f + v) * 8f);
                        if (Mathf.Abs(x - vein) <= 1 || (v == 0 && Mathf.Abs(x - (50 - vein / 2)) == 0 && y > 18))
                        {
                            c = Obsidian;
                            if (y % 6 == 0) c = Violet;
                        }
                    }
                    else
                    {
                        // Ancient alien basalt / sanctum monolith wall
                        if (x % 16 == 0 || y % 32 == 0) c = PixelColor.C(12, 13, 20);
                        if (v == 1 && ((x == 16 || x == 48) && y >= 10 && y <= 54))
                            c = y % 4 == 0 ? CyanBright : Cyan;
                        if (v == 3 && ((x >= 22 && x <= 41 && (y == 20 || y == 44)) || ((x == 22 || x == 41) && y >= 20 && y <= 44)))
                            c = (x + y) % 3 == 0 ? VioletBright : Violet;
                        if (v == 3 && x >= 29 && x <= 34 && y >= 27 && y <= 37)
                            c = (x == 31 || y == 32) ? CyanBright : Violet;
                    }

                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Floor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(24, 28, 35);
                    int n = PixelColor.Hash(x >> 1, y >> 1, 611) % 15 - 7;
                    c = PixelColor.Scale(c, 1f + n * 0.014f);
                    if (x % 16 == 0 || y % 16 == 0) c = PixelColor.C(12, 14, 20);
                    else if (x % 16 == 1 || y % 16 == 1) c = PixelColor.Scale(c, 1.16f);
                    if (x >= 29 && x <= 34 && y % 16 >= 5 && y % 16 <= 10)
                        c = (x == 31 || x == 32) ? PixelColor.C(52, 92, 118) : PixelColor.C(32, 48, 62);
                    if ((x == 8 || x == 55) && y % 8 == 0)
                        c = PixelColor.C(72, 46, 108);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Ceiling()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(14, 16, 23);
                    if (x % 32 == 0 || y % 16 == 0) c = PixelColor.C(8, 10, 15);
                    if (y >= 26 && y <= 38 && x >= 10 && x <= 53 && y % 4 == 0)
                        c = PixelColor.C(28, 26, 42);
                    if (PixelColor.Hash(x, y, 773) % 241 == 0)
                        c = PixelColor.C(88, 134, 142);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Door()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(32, 37, 45);
                    if (x < 6 || x > 57 || y < 6 || y > 57)
                        c = (x + y) % 10 < 5 ? PixelColor.C(106, 62, 160) : Obsidian;
                    else if (x >= 10 && x <= 53 && y >= 10 && y <= 53)
                    {
                        c = PixelColor.C(42, 48, 56);
                        if (x == 31 || x == 32) c = Obsidian;
                        if (y == 10 || y == 53) c = BasaltLight;
                        // Glowing alien seal ring
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 32f));
                        if (d >= 9.5f && d <= 11.8f) c = Cyan;
                        if (d >= 4.2f && d <= 5.5f) c = VioletBright;
                    }
                    if (x >= 44 && x <= 48 && y >= 28 && y <= 34) c = Red;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Stela(int glyphIndex)
        {
            PixelTexture tex = new PixelTexture(36, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 36; x++)
                {
                    Color32 c = Transparent;
                    float taper = y > 50 ? (y - 50) * 0.45f : 0f;
                    if (x >= 5 + taper && x <= 30 - taper && y >= 2 && y <= 61)
                    {
                        c = Obsidian;
                        if (x == Mathf.CeilToInt(5 + taper) || x == Mathf.FloorToInt(30 - taper))
                            c = BasaltLight;
                        if (y >= 16 && y <= 44 && x >= 10 && x <= 25 && (x == 10 || x == 25 || y == 16 || y == 44))
                            c = PixelColor.C(58, 44, 88);
                    }
                    tex.Set(x, y, c);
                }
            }
            StampGlyph(tex, glyphIndex, 18, 30, glyphIndex % 2 == 0 ? CyanBright : VioletBright);
            return tex;
        }

        public static PixelTexture Resonator(bool active)
        {
            PixelTexture tex = new PixelTexture(32, 64);
            Color32 core = active ? CyanBright : Violet;
            Color32 rim = active ? VioletBright : PixelColor.C(64, 42, 92);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color32 c = Transparent;
                    if (y < 14 && x >= 7 && x <= 24)
                        c = (x == 7 || x == 24) ? BasaltLight : Basalt;
                    else if (y >= 14 && y <= 56)
                    {
                        float half = y < 38 ? 5f : Mathf.Max(1f, 5f - (y - 38) * 0.25f);
                        if (Mathf.Abs(x - 15.5f) <= half)
                            c = Mathf.Abs(x - 15.5f) <= 1.6f ? core : rim;
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture CentralStructure(bool active)
        {
            PixelTexture tex = new PixelTexture(64, 96);
            Color32 energy = active ? CyanBright : VioletBright;
            Color32 secondary = active ? Amber : Violet;
            for (int y = 0; y < 96; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = Transparent;
                    float taper = y > 72 ? (y - 72) * 0.8f : (y < 14 ? 0f : 4f);
                    if (x >= 8 + taper && x <= 55 - taper && y >= 2 && y <= 93)
                    {
                        c = Obsidian;
                        if (x <= 10 + taper || x >= 53 - taper) c = BasaltLight;
                        if (y % 12 == 0 && x >= 16 && x <= 47) c = secondary;
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 48f));
                        if (d < 13f && d > 9.5f) c = energy;
                        if (d < 5.5f) c = active ? CyanBright : PixelColor.C(112, 54, 178);
                        if (Mathf.Abs(x - 31.5f) <= 1.2f && y >= 14 && y <= 82 && (active || y % 3 != 0))
                            c = energy;
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture CrystalSample()
        {
            PixelTexture tex = new PixelTexture(24, 28);
            for (int y = 2; y < 26; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    Color32 c = Transparent;
                    if (y <= 6 && x >= 7 && x <= 16) c = Basalt;
                    else if (y > 6 && Mathf.Abs(x - 11.5f) <= Mathf.Max(1f, 4.5f - (y - 6) * 0.2f))
                        c = Mathf.Abs(x - 11.5f) <= 1.2f ? CyanBright : Cyan;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Rubble()
        {
            PixelTexture tex = new PixelTexture(48, 36);
            for (int y = 0; y < 36; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    Color32 c = Transparent;
                    int mound = Mathf.RoundToInt(18f + Mathf.Sin(x * 0.14f) * 8f + Mathf.Cos(x * 0.37f) * 4f);
                    if (y <= mound && x >= 2 && x <= 45)
                    {
                        int h = PixelColor.Hash(x >> 1, y >> 1, 882);
                        c = h % 3 == 0 ? BasaltLight : (h % 2 == 0 ? Basalt : Obsidian);
                        if (y == mound || (x + y) % 11 == 0) c = PixelColor.C(92, 74, 34);
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture MimicDisguised()
        {
            // Looks almost like a human research terminal, with subtle organic distortion and eye slit.
            PixelTexture tex = new PixelTexture(32, 48);
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color32 c = Transparent;
                    if (y < 6 && x >= 11 && x <= 20) c = PixelColor.C(34, 38, 46);
                    if (y >= 6 && y <= 10 && x >= 8 && x <= 23) c = PixelColor.C(45, 50, 58);
                    if (y >= 11 && y <= 36 && x >= 3 && x <= 28) c = PixelColor.C(52, 56, 64);
                    if (y >= 14 && y <= 31 && x >= 6 && x <= 25)
                    {
                        c = PixelColor.C(24, 38, 46);
                        if ((y == 18 || y == 26) && x >= 9 && x <= 22) c = Cyan;
                        if (y == 22 && (x == 12 || x == 19)) c = PixelColor.C(218, 84, 118); // subtle eye hint
                    }
                    if (y >= 33 && y <= 35 && x >= 18 && x <= 24) c = Violet;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture MimicRevealed()
        {
            // Tall eerie humanoid mimic with pale fractured visage, violet-red eyes and jagged limbs.
            PixelTexture tex = new PixelTexture(44, 68);
            for (int y = 0; y < 68; y++)
            {
                for (int x = 0; x < 44; x++)
                {
                    Color32 c = Transparent;
                    float sway = Mathf.Sin(y * 0.12f) * 1.5f;
                    // Torso / elongated silhouette
                    if (y >= 10 && y <= 46 && Mathf.Abs(x - (21.5f + sway)) <= (y > 30 ? 7f : 5.5f))
                    {
                        c = PixelColor.C(28, 24, 38);
                        if ((x + y) % 6 == 0) c = PixelColor.C(52, 38, 68);
                    }
                    // Jagged asymmetrical arms
                    if (y >= 18 && y <= 44 && (Mathf.Abs(x - (11f + y * 0.08f)) <= 1.6f || Mathf.Abs(x - (32f - y * 0.08f)) <= 1.6f))
                        c = PixelColor.C(40, 32, 54);
                    // Pale distorted mimic mask / head
                    if (y >= 47 && y <= 63 && Mathf.Abs(x - 21.5f) <= 6.5f)
                    {
                        c = PixelColor.C(148, 146, 158);
                        if (Mathf.Abs(x - 21.5f) >= 5.2f) c = PixelColor.C(78, 72, 92);
                    }
                    // Hollow glowing eyes & vertical split maw
                    if (y >= 54 && y <= 57 && (x == 18 || x == 19 || x == 24 || x == 25))
                        c = VioletBright;
                    if (y >= 55 && y <= 56 && (x == 19 || x == 24))
                        c = Red;
                    if (y >= 49 && y <= 52 && x >= 20 && x <= 23)
                        c = Obsidian;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static void StampGlyph(PixelTexture tex, int glyphIndex, int cx, int cy, Color32 color)
        {
            int g = ((glyphIndex % 4) + 4) % 4;
            for (int dy = -6; dy <= 6; dy++)
            {
                for (int dx = -6; dx <= 6; dx++)
                {
                    bool draw = false;
                    if (g == 0) // PULSO (Triangle)
                        draw = (dy == -5 && Mathf.Abs(dx) <= 5) || Mathf.Abs(Mathf.Abs(dx) - (5 - dy) * 0.5f) < 0.9f && dy >= -5 && dy <= 5;
                    else if (g == 1) // ORBITA (Circle + dot)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        draw = (d >= 4.0f && d <= 5.6f) || d <= 1.4f;
                    }
                    else if (g == 2) // ONDA (Double wave)
                    {
                        int wy1 = Mathf.RoundToInt(Mathf.Sin(dx * 0.65f) * 2.2f) + 2;
                        int wy2 = Mathf.RoundToInt(Mathf.Sin(dx * 0.65f) * 2.2f) - 2;
                        draw = Mathf.Abs(dy - wy1) <= 1 || Mathf.Abs(dy - wy2) <= 1;
                    }
                    else // NUCLEO (Star / diamond cross)
                    {
                        draw = (Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 6) || (Mathf.Abs(dy) <= 1 && Mathf.Abs(dx) <= 6)
                            || (Mathf.Abs(dx) == Mathf.Abs(dy) && Mathf.Abs(dx) <= 4);
                    }
                    if (draw) tex.Set(cx + dx, cy + dy, color);
                }
            }
        }
    }
}
