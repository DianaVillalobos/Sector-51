using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Procedural pixel art for Level 1. Keeps the same 64x64 wall / 2D billboard pipeline as
    /// the test chamber; no 3D meshes and no external art are used.
    /// </summary>
    public static class DesertPixelArt
    {
        private static readonly Color32 Sand = PixelColor.C(104, 78, 50);
        private static readonly Color32 SandLight = PixelColor.C(139, 106, 68);
        private static readonly Color32 SandDark = PixelColor.C(63, 48, 34);
        private static readonly Color32 Steel = PixelColor.C(64, 72, 71);
        private static readonly Color32 SteelLight = PixelColor.C(99, 108, 102);
        private static readonly Color32 SteelDark = PixelColor.C(24, 29, 30);
        private static readonly Color32 Rust = PixelColor.C(126, 64, 35);
        private static readonly Color32 Red = PixelColor.C(214, 51, 42);
        private static readonly Color32 Green = PixelColor.C(96, 220, 160);
        private static readonly Color32 Amber = PixelColor.C(219, 179, 58);
        private static readonly Color32 Cool = PixelColor.C(92, 142, 190);
        private static readonly Color32 Transparent = PixelColor.C(0, 0, 0, 0);

        public static PixelTexture Wall(int variant)
        {
            PixelTexture tex = new PixelTexture(64, 64);
            switch (variant % 6)
            {
                case 0: Sandstone(tex); break;
                case 1: Fence(tex); break;
                case 2: Container(tex); break;
                case 3: Concrete(tex); break;
                case 4: WallArrow(tex); break;
                default: WallSector(tex); break;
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
                    int grain = PixelColor.Hash(x >> 1, y >> 1, 701) % 23 - 11;
                    Color32 c = PixelColor.Scale(Sand, 1f + grain * 0.013f);
                    int ripple = (y * 3 + x) % 19;
                    if (ripple < 2) c = PixelColor.Scale(c, 1.16f);
                    else if (ripple == 3) c = PixelColor.Scale(c, 0.78f);
                    if (PixelColor.Hash(x, y, 55) % 149 == 0)
                        c = PixelColor.C(151, 133, 104); // small pebble
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture TracksFloor()
        {
            PixelTexture tex = Floor();
            // Vehicle ruts and a trail of boot prints crossing the sand.
            for (int x = 0; x < 64; x++)
            {
                int wobble = Mathf.RoundToInt(Mathf.Sin(x * 0.19f) * 2f);
                tex.Set(x, 18 + wobble, PixelColor.Scale(Sand, 0.68f));
                tex.Set(x, 20 + wobble, PixelColor.Scale(Sand, 0.74f));
                tex.Set(x, 44 + wobble, PixelColor.Scale(Sand, 0.7f));
                tex.Set(x, 46 + wobble, PixelColor.Scale(Sand, 0.76f));
                if (x % 11 < 2)
                {
                    tex.Set(x, 31 + wobble, PixelColor.Scale(Sand, 0.62f));
                    tex.Set(x + 1, 33 + wobble, PixelColor.Scale(Sand, 0.66f));
                }
            }
            return tex;
        }

        public static PixelTexture ConcreteFloor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int grain = PixelColor.Hash(x >> 1, y >> 1, 911) % 17 - 8;
                    Color32 c = PixelColor.Scale(PixelColor.C(83, 84, 78), 1f + grain * 0.012f);
                    if (y % 16 == 0 || x % 16 == 0) c = PixelColor.C(49, 51, 48);
                    else if (y % 16 == 1 || x % 16 == 1) c = PixelColor.Scale(c, 1.12f);
                    if (PixelColor.Hash(x, y, 233) % 173 == 0) c = PixelColor.C(42, 44, 42);
                    if (PixelColor.Hash(x, y, 811) % 317 == 0) c = PixelColor.C(111, 102, 77);
                    tex.Set(x, y, c);
                }
            }
            // Hairline cracks.
            for (int i = 0; i < 3; i++)
            {
                int cx = 8 + i * 19;
                for (int y = 6; y < 58; y++)
                {
                    int x = cx + Mathf.RoundToInt(Mathf.Sin(y * 0.21f + i) * 4f);
                    tex.Set(x, y, PixelColor.C(38, 40, 39));
                }
            }
            return tex;
        }

        public static PixelTexture InteriorFloor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int grain = PixelColor.Hash(x >> 1, y >> 1, 1201) % 13 - 6;
                    Color32 c = PixelColor.Scale(PixelColor.C(47, 55, 58), 1f + grain * 0.014f);
                    if (x % 16 == 0 || y % 16 == 0) c = PixelColor.C(22, 27, 30);
                    if (x % 16 == 2 || y % 16 == 2) c = PixelColor.C(67, 77, 80);
                    bool rivet = (x % 16 == 5 || x % 16 == 13) && (y % 16 == 5 || y % 16 == 13);
                    if (rivet) c = PixelColor.C(104, 112, 110);
                    if (y >= 28 && y <= 34 && (x + y) % 18 < 4) c = PixelColor.C(116, 93, 33);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture ArrowFloor(int direction)
        {
            PixelTexture tex = ConcreteFloor();
            PaintArrow(tex, direction, PixelColor.C(214, 191, 108), PixelColor.C(88, 74, 38));
            return tex;
        }

        public static PixelTexture HazardFloor()
        {
            PixelTexture tex = ConcreteFloor();
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    if (y < 9 || y > 54 || x < 6 || x > 57)
                    {
                        bool yellow = ((x + y) / 5) % 2 == 0;
                        tex.Set(x, y, yellow ? PixelColor.C(184, 154, 41) : PixelColor.C(36, 34, 29));
                    }
                }
            }
            return tex;
        }

        public static PixelTexture CrackedFloor()
        {
            PixelTexture tex = Floor();
            for (int i = 0; i < 5; i++)
            {
                int cx = 7 + i * 11;
                for (int y = 4; y < 62; y++)
                {
                    int x = cx + Mathf.RoundToInt(Mathf.Sin(y * 0.17f + i * 1.7f) * 5f);
                    if ((y + i) % 7 == 0)
                    {
                        tex.Set(x, y, PixelColor.C(42, 33, 26));
                        tex.Set(x + 1, y, PixelColor.C(56, 43, 32));
                    }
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
                    int haze = PixelColor.Hash(x >> 3, y >> 3, 91) % 7;
                    Color32 c = PixelColor.C((byte)(8 + haze), (byte)(12 + haze), (byte)(24 + haze * 2));
                    if (PixelColor.Hash(x, y, 17) % 211 == 0)
                        c = PixelColor.C(170, 184, 198); // star
                    tex.Set(x, y, c);
                }
            }
            // Thin cloud bands and a distant moon glow.
            for (int x = 0; x < 64; x++)
            {
                int band = Mathf.RoundToInt(12f + Mathf.Sin(x * 0.11f) * 3f);
                for (int t = 0; t < 4; t++)
                    tex.Set(x, band + t, PixelColor.C(19, 25, 41));
            }
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(48f, 44f));
                    if (d < 9f)
                        tex.Set(x, y, PixelColor.Mix(tex.Sample(x, y), PixelColor.C(130, 146, 166), (1f - d / 9f) * 0.45f));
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
                    Color32 c = x < 6 || x > 57 || y < 6 || y > 57 ? SteelDark : Steel;
                    if (x >= 10 && x <= 53 && y >= 9 && y <= 54)
                    {
                        c = PixelColor.C(74, 81, 80);
                        if (x % 9 == 0) c = SteelDark;
                        if (y == 20 || y == 42) c = SteelLight;
                    }
                    if (y >= 5 && y <= 9 && (x + y) % 10 < 5) c = PixelColor.C(178, 137, 38);
                    if (y >= 54 && y <= 58 && (x + y) % 10 >= 5) c = PixelColor.C(178, 137, 38);
                    if (x >= 43 && x <= 50 && y >= 25 && y <= 35) c = Red;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Emergency()
        {
            PixelTexture tex = Wall(3);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 46f));
                    if (d < 18f)
                        tex.Set(x, y, PixelColor.Mix(tex.Sample(x, y), PixelColor.C(110, 22, 20), (1f - d / 18f) * 0.55f));
                    if (x >= 25 && x <= 39 && y >= 40 && y <= 53)
                    {
                        Color32 lamp = x < 27 || x > 37 || y < 42 || y > 51
                            ? PixelColor.C(92, 22, 20) : Red;
                        if (y >= 45 && y <= 48 && x >= 29 && x <= 35) lamp = PixelColor.C(255, 158, 112);
                        tex.Set(x, y, lamp);
                    }
                }
            }
            return tex;
        }

        public static PixelTexture ScreenWall()
        {
            PixelTexture tex = Wall(3);
            Rect(tex, 10, 17, 44, 32, SteelDark);
            Rect(tex, 13, 20, 38, 26, PixelColor.C(13, 46, 42));
            for (int i = 0; i < 3; i++)
                Rect(tex, 17, 23 + i * 6, 27 - i * 3, 2, Green);
            Rect(tex, 45, 51, 8, 6, Red);
            return tex;
        }

        public static PixelTexture Antenna()
        {
            PixelTexture tex = new PixelTexture(48, 112);
            for (int y = 8; y < 108; y++)
            {
                int half = Mathf.RoundToInt(9f - y * 0.055f);
                for (int x = 0; x < 48; x++)
                {
                    Color32 c = Transparent;
                    if (Mathf.Abs(x - 24) <= 1) c = SteelLight;
                    else if (y % 8 < 2 && (Mathf.Abs(x - (24 - half)) <= 1 || Mathf.Abs(x - (24 + half)) <= 1)) c = Steel;
                    else if (y % 8 == 3 && Mathf.Abs(x - 24) < half) c = PixelColor.C(71, 78, 75);
                    else if (y % 8 == 7 && (x + y) % 5 == 0) c = SteelDark;
                    tex.Set(x, y, c);
                }
            }
            Rect(tex, 6, 4, 36, 5, SteelDark);
            Rect(tex, 12, 74, 24, 12, PixelColor.C(84, 92, 86));
            Rect(tex, 16, 77, 16, 6, PixelColor.C(36, 44, 47));
            Rect(tex, 21, 105, 6, 6, Red);
            tex.Set(23, 108, PixelColor.C(255, 176, 130));
            return tex;
        }

        public static PixelTexture Cactus()
        {
            PixelTexture tex = new PixelTexture(28, 60);
            for (int y = 4; y < 58; y++)
            {
                for (int x = 0; x < 28; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 11 && x <= 16) c = PixelColor.C(57, 82, 54);
                    if ((y >= 22 && y <= 41 && x >= 5 && x <= 10) ||
                        (y >= 30 && y <= 49 && x >= 17 && x <= 22)) c = PixelColor.C(63, 87, 57);
                    if (c.a > 0 && (x == 11 || x == 17)) c = PixelColor.C(35, 56, 39);
                    if (c.a > 0 && (y + x) % 9 == 0) c = PixelColor.C(96, 94, 58);
                    tex.Set(x, y, c);
                }
            }
            Rect(tex, 8, 2, 12, 3, SandDark);
            return tex;
        }

        public static PixelTexture Rock()
        {
            PixelTexture tex = new PixelTexture(40, 44);
            for (int y = 0; y < 44; y++)
            {
                for (int x = 0; x < 40; x++)
                {
                    float dx = (x - 20f) / 18f;
                    float dy = (y - 17f) / 17f;
                    if (dx * dx + dy * dy > 1f) continue;
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 313) % 19 - 9;
                    Color32 c = PixelColor.Scale(PixelColor.C(91, 77, 59), 1f + noise * 0.012f);
                    if (y > 26 && (x + y) % 7 < 3) c = PixelColor.Scale(c, 0.75f);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture SmallRock()
        {
            PixelTexture tex = new PixelTexture(26, 20);
            for (int y = 0; y < 20; y++)
            {
                for (int x = 0; x < 26; x++)
                {
                    float dx = (x - 13f) / 12f;
                    float dy = (y - 8f) / 8f;
                    if (dx * dx + dy * dy > 1f) continue;
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 515) % 15 - 7;
                    Color32 c = PixelColor.Scale(PixelColor.C(100, 84, 63), 1f + noise * 0.014f);
                    if (y > 11) c = PixelColor.Scale(c, 0.72f);
                    if (PixelColor.Hash(x, y, 9) % 23 == 0) c = PixelColor.C(62, 54, 42);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture LargeRock()
        {
            PixelTexture tex = new PixelTexture(60, 46);
            for (int y = 0; y < 46; y++)
            {
                for (int x = 0; x < 60; x++)
                {
                    float dx = (x - 30f) / 27f;
                    float dy = (y - 19f) / 18f;
                    if (dx * dx + dy * dy > 1f) continue;
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 717) % 21 - 10;
                    Color32 c = PixelColor.Scale(PixelColor.C(86, 73, 55), 1f + noise * 0.011f);
                    if ((x + y) % 13 < 2) c = PixelColor.Scale(c, 0.68f);
                    if (y > 30) c = PixelColor.Scale(c, 0.78f);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Dune()
        {
            PixelTexture tex = new PixelTexture(96, 22);
            for (int y = 0; y < 22; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    float ridge = 8f + Mathf.Sin(x * 0.11f) * 5f;
                    if (y > ridge) continue;
                    float light = 0.72f + 0.35f * (y / ridge);
                    Color32 c = PixelColor.Scale(Sand, light);
                    if ((x + y) % 17 < 2) c = PixelColor.Scale(c, 1.1f);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Wreck()
        {
            PixelTexture tex = new PixelTexture(96, 56);
            for (int y = 0; y < 56; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    Color32 c = Transparent;
                    if (y >= 14 && y <= 32 && x >= 8 && x <= 88) c = PixelColor.C(58, 66, 55);
                    if (y >= 22 && y <= 37 && x >= 28 && x <= 70) c = PixelColor.C(45, 55, 50);
                    if (y >= 33 && y <= 41 && x >= 12 && x <= 86) c = SteelDark;
                    if (y >= 11 && y <= 15 && x >= 34 && x <= 60) c = PixelColor.C(68, 76, 63);
                    if (x == 20 || x == 77)
                    {
                        if (y >= 5 && y <= 19) c = SteelDark; // wheels / axle
                        if (y >= 8 && y <= 16 && (x == 20 || x == 77)) c = PixelColor.C(18, 20, 20);
                    }
                    if (PixelColor.Hash(x, y, 91) % 47 == 0 && c.a > 0) c = Rust;
                    if (y >= 29 && y <= 31 && x >= 46 && x <= 64) c = PixelColor.C(154, 126, 38);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Jeep()
        {
            PixelTexture tex = new PixelTexture(64, 40);
            for (int y = 0; y < 40; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = Transparent;
                    if (y >= 10 && y <= 25 && x >= 4 && x <= 59) c = PixelColor.C(72, 83, 61);
                    if (y >= 17 && y <= 28 && x >= 18 && x <= 48) c = PixelColor.C(57, 67, 55);
                    if (y >= 24 && y <= 29 && x >= 8 && x <= 57) c = SteelDark;
                    if (y >= 12 && y <= 17 && x >= 27 && x <= 44) c = PixelColor.C(35, 45, 44);
                    if (x >= 10 && x <= 17 && y >= 5 && y <= 13) c = PixelColor.C(18, 20, 20);
                    if (x >= 47 && x <= 54 && y >= 5 && y <= 13) c = PixelColor.C(18, 20, 20);
                    if (y >= 25 && y <= 27 && x >= 30 && x <= 40) c = Amber;
                    if (PixelColor.Hash(x, y, 411) % 37 == 0 && c.a > 0) c = Rust;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Truck()
        {
            PixelTexture tex = new PixelTexture(96, 52);
            for (int y = 0; y < 52; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    Color32 c = Transparent;
                    if (y >= 14 && y <= 33 && x >= 6 && x <= 88) c = PixelColor.C(65, 76, 58);
                    if (y >= 27 && y <= 38 && x >= 10 && x <= 86) c = SteelDark;
                    if (y >= 18 && y <= 30 && x >= 12 && x <= 58) c = PixelColor.C(49, 61, 50);
                    if (y >= 16 && y <= 34 && x >= 62 && x <= 86) c = PixelColor.C(58, 70, 58);
                    if (y >= 22 && y <= 28 && x >= 67 && x <= 80) c = PixelColor.C(28, 38, 40);
                    for (int wheel = 0; wheel < 3; wheel++)
                    {
                        int wx = 20 + wheel * 25;
                        if (x >= wx - 4 && x <= wx + 4 && y >= 6 && y <= 15) c = PixelColor.C(16, 18, 18);
                        if (x >= wx - 1 && x <= wx + 1 && y >= 8 && y <= 12) c = PixelColor.C(74, 70, 55);
                    }
                    if (y >= 29 && y <= 31 && x >= 30 && x <= 52) c = Amber;
                    if (PixelColor.Hash(x, y, 914) % 41 == 0 && c.a > 0) c = Rust;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Barrel()
        {
            PixelTexture tex = new PixelTexture(20, 34);
            for (int y = 0; y < 34; y++)
            {
                for (int x = 0; x < 20; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 2 && x <= 17 && y >= 1 && y <= 32)
                    {
                        c = PixelColor.C(96, 74, 42);
                        if (x == 2 || x == 17 || y == 1 || y == 32) c = SteelDark;
                        if (y == 8 || y == 24) c = PixelColor.C(58, 48, 33);
                        if (y >= 13 && y <= 20 && (x + y) % 7 < 3) c = Amber;
                        if (PixelColor.Hash(x, y, 55) % 37 == 0) c = Rust;
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Sandbags()
        {
            PixelTexture tex = new PixelTexture(46, 20);
            for (int y = 0; y < 20; y++)
            {
                for (int x = 0; x < 46; x++)
                {
                    Color32 c = Transparent;
                    int row = y / 7;
                    int offset = row % 2 == 0 ? 0 : 6;
                    if (y >= 1 && y <= 18 && x >= offset && x <= 40 + offset)
                    {
                        bool seam = ((x + offset) % 12 < 2) || y % 7 == 0;
                        c = seam ? PixelColor.C(83, 71, 49) : PixelColor.C(125, 108, 76);
                        if (y % 7 == 1) c = PixelColor.C(145, 126, 88);
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Floodlight()
        {
            PixelTexture tex = new PixelTexture(24, 78);
            for (int y = 0; y < 78; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    Color32 c = Transparent;
                    if (Mathf.Abs(x - 12) <= 1 && y < 62) c = SteelDark;
                    if (y >= 56 && y <= 72 && x >= 5 && x <= 18)
                    {
                        c = PixelColor.C(84, 90, 83);
                        if (y >= 59 && y <= 68 && x >= 8 && x <= 15) c = PixelColor.C(247, 221, 145);
                    }
                    if (y >= 72 && y <= 76 && x >= 9 && x <= 14) c = Amber;
                    if (y >= 12 && y <= 17 && x >= 9 && x <= 14) c = PixelColor.C(48, 52, 50);
                    if (y < 2 && x >= 7 && x <= 16) c = SteelDark;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Generator()
        {
            PixelTexture tex = new PixelTexture(68, 54);
            for (int y = 0; y < 54; y++)
            {
                for (int x = 0; x < 68; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 4 && x <= 63 && y >= 6 && y <= 45)
                    {
                        c = PixelColor.C(67, 75, 60);
                        if (x == 4 || x == 63 || y == 6 || y == 45) c = SteelDark;
                        if (y >= 12 && y <= 26 && x >= 46 && x <= 59)
                        {
                            c = PixelColor.C(28, 32, 31);
                            if ((x + y) % 4 < 2) c = PixelColor.C(81, 89, 72);
                        }
                        if (y >= 30 && y <= 38 && x >= 10 && x <= 26) c = PixelColor.C(32, 38, 37);
                        if (y >= 33 && y <= 35 && x >= 13 && x <= 23) c = Green;
                        if (y >= 30 && y <= 38 && x >= 31 && x <= 39) c = PixelColor.C(117, 40, 33);
                        if (y >= 30 && y <= 38 && x >= 41 && x <= 49 && (x + y) % 3 < 2) c = Amber;
                        if (y >= 40 && y <= 43 && (x + y) % 10 < 5) c = Amber;
                        if (PixelColor.Hash(x, y, 173) % 53 == 0) c = Rust;
                    }
                    if (x >= 8 && x <= 59 && y >= 45 && y <= 50) c = SteelDark;
                    if (x >= 10 && x <= 16 && y < 6) c = PixelColor.C(42, 44, 41);
                    if (x >= 52 && x <= 58 && y < 6) c = PixelColor.C(42, 44, 41);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Cable()
        {
            PixelTexture tex = new PixelTexture(26, 10);
            for (int y = 0; y < 10; y++)
            {
                for (int x = 0; x < 26; x++)
                {
                    Color32 c = Transparent;
                    int sag = Mathf.RoundToInt(Mathf.Abs(x - 13) * 0.14f);
                    if (y >= 2 + sag && y <= 4 + sag)
                    {
                        c = y == 3 + sag ? PixelColor.C(230, 191, 66) : PixelColor.C(112, 88, 30);
                    }
                    if (x < 2 || x > 23) c = PixelColor.C(38, 41, 39);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture CableBox()
        {
            PixelTexture tex = new PixelTexture(30, 34);
            for (int y = 0; y < 34; y++)
            {
                for (int x = 0; x < 30; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 3 && x <= 26 && y >= 4 && y <= 30)
                    {
                        c = PixelColor.C(55, 65, 62);
                        if (x == 3 || x == 26 || y == 4 || y == 30) c = SteelDark;
                        if (y >= 9 && y <= 13 && x >= 8 && x <= 21) c = PixelColor.C(30, 34, 33);
                        if (y >= 18 && y <= 20 && x >= 8 && x <= 18) c = Amber;
                        if (x >= 20 && x <= 23 && y == 25) c = Green;
                    }
                    if (y < 4 && (x == 8 || x == 21)) c = PixelColor.C(126, 95, 36);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture DoorLamp(bool green)
        {
            PixelTexture tex = new PixelTexture(22, 18);
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 22; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 2 && x <= 19 && y >= 2 && y <= 15)
                    {
                        c = SteelDark;
                        if (x >= 5 && x <= 16 && y >= 5 && y <= 12)
                            c = green ? PixelColor.C(98, 232, 160) : PixelColor.C(235, 66, 52);
                        if (x >= 8 && x <= 12 && y >= 7 && y <= 10)
                            c = green ? PixelColor.C(214, 255, 224) : PixelColor.C(255, 178, 130);
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture BrokenCamera()
        {
            PixelTexture tex = new PixelTexture(30, 26);
            for (int y = 0; y < 26; y++)
            {
                for (int x = 0; x < 30; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 7 && x <= 21 && y >= 6 && y <= 16) c = Steel;
                    if (x >= 20 && x <= 27 && y >= 8 && y <= 14) c = SteelDark;
                    if (x >= 24 && x <= 27 && y >= 9 && y <= 13) c = PixelColor.C(18, 21, 22);
                    if ((x == 10 || x == 15) && y >= 17 && y <= 22) c = PixelColor.C(60, 68, 66);
                    if (x >= 11 && x <= 14 && y >= 21 && y <= 24) c = Red;
                    if (PixelColor.Hash(x, y, 61) % 31 == 0) c = Rust;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Toolbox()
        {
            PixelTexture tex = new PixelTexture(26, 18);
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 26; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 2 && x <= 23 && y >= 3 && y <= 15)
                    {
                        c = PixelColor.C(120, 72, 38);
                        if (x == 2 || x == 23 || y == 3 || y == 15) c = SteelDark;
                        if (y >= 7 && y <= 8 && x >= 7 && x <= 18) c = PixelColor.C(160, 104, 52);
                    }
                    if (y >= 13 && y <= 16 && (x == 9 || x == 16)) c = SteelDark;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture FencePost()
        {
            PixelTexture tex = new PixelTexture(14, 48);
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 14; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 4 && x <= 9 && y >= 2 && y <= 45)
                    {
                        c = PixelColor.C(71, 79, 76);
                        if (x == 4 || x == 9) c = SteelDark;
                    }
                    if (y >= 46 && y <= 47 && (x == 5 || x == 8)) c = Rust;
                    if (y == 8 && x >= 2 && x <= 11) c = PixelColor.C(46, 54, 53);
                    if (y == 30 && x >= 2 && x <= 11) c = PixelColor.C(46, 54, 53);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture LabelSign(string line1, string line2, Color32 accent)
        {
            PixelTexture tex = new PixelTexture(128, 54);
            for (int y = 0; y < 54; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    Color32 c = PixelColor.C(34, 41, 39);
                    if (x < 3 || x > 124 || y < 3 || y > 50) c = SteelDark;
                    if (x == 4 || x == 123 || y == 4 || y == 49) c = PixelColor.C(82, 91, 83);
                    if (PixelColor.Hash(x, y, 667) % 137 == 0) c = Rust;
                    tex.Set(x, y, c);
                }
            }
            Rect(tex, 6, 43, 116, 5, accent);
            for (int x = 6; x <= 121; x += 8)
                tex.Set(x, 44, PixelColor.Scale(accent, 1.35f));
            string secondLine = null;
            string firstLine = line1;
            if (PixelFont.Measure(line1, 1) > 112)
                SplitSignLine(line1, out firstLine, out secondLine);

            if (string.IsNullOrEmpty(secondLine))
            {
                PixelFont.DrawCentered(tex, firstLine, 64, 28, 1, PixelColor.C(226, 219, 190));
                if (!string.IsNullOrEmpty(line2))
                    PixelFont.DrawCentered(tex, line2, 64, 12, 1, accent);
            }
            else
            {
                PixelFont.DrawCentered(tex, firstLine, 64, 33, 1, PixelColor.C(226, 219, 190));
                PixelFont.DrawCentered(tex, secondLine, 64, 22, 1, PixelColor.C(226, 219, 190));
                if (!string.IsNullOrEmpty(line2))
                    PixelFont.DrawCentered(tex, line2, 64, 10, 1, accent);
            }
            tex.Set(7, 46, PixelColor.C(173, 170, 148));
            tex.Set(120, 46, PixelColor.C(173, 170, 148));
            return tex;
        }

        private static void SplitSignLine(string text, out string first, out string second)
        {
            first = "";
            second = "";
            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = first.Length == 0 ? words[i] : first + " " + words[i];
                if (first.Length > 0 && PixelFont.Measure(candidate, 1) > 112)
                {
                    second = words[i];
                    for (int j = i + 1; j < words.Length; j++)
                        second += " " + words[j];
                    break;
                }
                first = candidate;
            }
        }

        public static PixelTexture BunkerExit()
        {
            PixelTexture tex = new PixelTexture(52, 68);
            for (int y = 0; y < 68; y++)
            {
                for (int x = 0; x < 52; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 5 && x <= 46 && y >= 6 && y <= 62)
                    {
                        c = PixelColor.C(38, 43, 45);
                        if ((x + y) % 16 < 2) c = SteelDark;
                        int step = (y - 6) / 6;
                        if (step >= 0 && step <= 8 && y % 6 < 2) c = SteelLight;
                    }
                    if (x >= 8 && x <= 43 && y >= 8 && y <= 14) c = PixelColor.C(10, 28, 26);
                    if (x >= 14 && x <= 37 && y >= 10 && y <= 12) c = Green;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Watchtower()
        {
            PixelTexture tex = new PixelTexture(48, 108);
            for (int y = 0; y < 108; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    Color32 c = Transparent;
                    float half = Mathf.Lerp(7f, 15f, y / 62f);
                    bool leg = Mathf.Abs(x - (24 - half)) <= 1.5f || Mathf.Abs(x - (24 + half)) <= 1.5f;
                    if (leg && y >= 4 && y <= 62) c = SteelLight;
                    if (y >= 12 && y <= 58 && y % 11 < 2 && Mathf.Abs(x - 24) < half) c = Steel;
                    if (y >= 58 && y <= 63 && x >= 9 && x <= 39) c = SteelDark;
                    if (y >= 63 && y <= 84 && x >= 8 && x <= 40)
                    {
                        c = PixelColor.C(58, 65, 59);
                        if (x == 8 || x == 40 || y == 63 || y == 84) c = SteelDark;
                        if (y >= 68 && y <= 78 && x >= 12 && x <= 24) c = PixelColor.C(24, 32, 33);
                        if (y >= 69 && y <= 71 && x >= 14 && x <= 22) c = PixelColor.C(196, 161, 60);
                        if (y >= 72 && y <= 74 && x >= 14 && x <= 20) c = PixelColor.C(88, 140, 126);
                    }
                    if (y >= 84 && y <= 93 && x >= 5 && x <= 43)
                    {
                        int inset = Mathf.Abs(x - 24);
                        if (inset < 20 - (y - 84)) c = PixelColor.C(70, 67, 53);
                    }
                    if (y >= 95 && y <= 101 && x >= 20 && x <= 28) c = PixelColor.C(54, 58, 53);
                    if (y >= 99 && y <= 103 && x >= 22 && x <= 26) c = Amber;
                    if (y == 104 && x >= 21 && x <= 27) c = PixelColor.C(255, 221, 142);
                    if (y >= 5 && y <= 8 && x >= 15 && x <= 33) c = SteelDark;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture SecurityCamera()
        {
            PixelTexture tex = new PixelTexture(32, 24);
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 3 && x <= 8 && y >= 12 && y <= 16) c = SteelDark;
                    if (x >= 8 && x <= 20 && y >= 8 && y <= 19)
                    {
                        c = PixelColor.C(75, 81, 78);
                        if (y == 8 || y == 19) c = SteelDark;
                    }
                    if (x >= 20 && x <= 28 && y >= 10 && y <= 17)
                    {
                        c = SteelDark;
                        if (x >= 23 && x <= 27 && y >= 11 && y <= 16) c = PixelColor.C(24, 37, 43);
                        if (x >= 24 && x <= 26 && y >= 12 && y <= 15) c = PixelColor.C(82, 132, 154);
                    }
                    if (x >= 10 && x <= 12 && y >= 20 && y <= 23) c = Red;
                    if (x >= 14 && x <= 18 && y >= 3 && y <= 7) c = SteelLight;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture Sign()
        {
            return LabelSign("SECTOR 51", "ACCESO RESTRINGIDO", Amber);
        }

        public static PixelTexture Document()
        {
            PixelTexture tex = new PixelTexture(26, 20);
            for (int y = 0; y < 20; y++)
            {
                for (int x = 0; x < 26; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 3 && x <= 22 && y >= 2 && y <= 17)
                    {
                        c = PixelColor.C(198, 190, 156);
                        if (x == 3 || x == 22 || y == 2 || y == 17) c = PixelColor.C(120, 114, 91);
                        if ((y == 6 || y == 9 || y == 12) && x >= 6 && x <= 19) c = PixelColor.C(73, 76, 67);
                        if (y == 15 && x >= 6 && x <= 12) c = PixelColor.C(148, 48, 39);
                    }
                    if (y == 18 && x >= 8 && x <= 18) c = PixelColor.C(91, 84, 66);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture AlarmBeacon()
        {
            PixelTexture tex = new PixelTexture(16, 30);
            for (int y = 0; y < 30; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 6 && x <= 9 && y <= 12) c = SteelDark;
                    if (y >= 12 && y <= 15 && x >= 3 && x <= 12) c = Steel;
                    if (y >= 15 && y <= 26 && x >= 4 && x <= 11)
                    {
                        c = PixelColor.C(167, 42, 35);
                        if (y >= 17 && y <= 24 && x >= 6 && x <= 9) c = Red;
                        if (y >= 19 && y <= 22 && x >= 7 && x <= 8) c = PixelColor.C(255, 174, 120);
                    }
                    if (y >= 26 && y <= 28 && x >= 5 && x <= 10) c = SteelDark;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture GuideBeacon()
        {
            PixelTexture tex = new PixelTexture(16, 24);
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 7 && x <= 8 && y <= 13) c = PixelColor.C(49, 55, 53);
                    if (y >= 13 && y <= 15 && x >= 3 && x <= 12) c = Steel;
                    if (y >= 15 && y <= 21 && x >= 4 && x <= 11)
                    {
                        c = PixelColor.C(27, 60, 68);
                        if (y >= 17 && y <= 19 && x >= 6 && x <= 9) c = PixelColor.C(112, 230, 226);
                        if (y == 20 && x >= 7 && x <= 8) c = PixelColor.C(210, 255, 250);
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture PaintedArrow(int direction)
        {
            PixelTexture tex = new PixelTexture(64, 64);
            PaintArrow(tex, direction, PixelColor.C(187, 157, 58), PixelColor.C(51, 43, 30));
            // Scuffed paint.
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = tex.Sample(x, y);
                    if (c.a > 0 && PixelColor.Hash(x, y, 431) % 17 == 0)
                        tex.Set(x, y, PixelColor.C(0, 0, 0, 0));
                }
            }
            return tex;
        }

        public static PixelTexture TrackDecal()
        {
            PixelTexture tex = new PixelTexture(96, 34);
            for (int y = 0; y < 34; y++)
            {
                for (int x = 0; x < 96; x++)
                {
                    Color32 c = Transparent;
                    int wobble = Mathf.RoundToInt(Mathf.Sin(x * 0.11f) * 2f);
                    int a = 8 + wobble;
                    int b = 24 + wobble;
                    if ((y >= a && y <= a + 2) || (y >= b && y <= b + 2))
                    {
                        c = PixelColor.C(45, 36, 26, 150);
                        if ((x % 7) < 3) c = PixelColor.C(35, 29, 22, 110);
                    }
                    if ((y >= a + 4 && y <= a + 5) || (y >= b - 2 && y <= b - 1))
                        c = PixelColor.C(63, 50, 35, 70);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture GeneratorLit()
        {
            PixelTexture tex = Generator();
            Rect(tex, 13, 33, 10, 3, PixelColor.C(212, 255, 220));
            Rect(tex, 32, 31, 6, 6, Green);
            Rect(tex, 42, 31, 7, 6, Amber);
            for (int y = 12; y <= 26; y++)
                for (int x = 46; x <= 59; x++)
                    if ((x + y) % 4 < 2)
                        tex.Set(x, y, PixelColor.C(117, 150, 116));
            for (int y = 40; y <= 43; y++)
                for (int x = 5; x <= 63; x++)
                    if ((x + y) % 10 < 5)
                        tex.Set(x, y, PixelColor.C(245, 206, 78));
            return tex;
        }

        private static void Sandstone(PixelTexture tex)
        {
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int band = y / 9;
                    Color32 c = PixelColor.Scale(band % 2 == 0 ? Sand : SandLight,
                        1f + (PixelColor.Hash(x >> 2, y >> 2, 13) % 15 - 7) * 0.012f);
                    if (y % 9 == 0 || y % 9 == 1) c = PixelColor.Scale(c, 0.67f);
                    if (PixelColor.Hash(x, y, 77) % 173 == 0) c = SandDark;
                    tex.Set(x, y, c);
                }
            }
        }

        private static void Fence(PixelTexture tex)
        {
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(14, 20, 24);
                    int diagonal = Mathf.Abs(((x + y) % 12) - 6);
                    int other = Mathf.Abs(((x - y + 128) % 12) - 6);
                    if (diagonal <= 1 || other <= 1) c = PixelColor.C(88, 96, 92);
                    if (x % 32 < 3 || y % 32 < 3) c = SteelLight;
                    if (x == 0 || x == 31 || x == 63) c = SteelDark;
                    // Coiled barbed wire along the top of the fence section.
                    if (y >= 52 && y <= 63)
                    {
                        int wire = Mathf.Abs(((x + y * 2) % 14) - 7);
                        if (wire <= 1) c = PixelColor.C(128, 132, 120);
                        if ((x % 9 == 0) && y >= 54 && y <= 61) c = PixelColor.C(154, 148, 128);
                    }
                    tex.Set(x, y, c);
                }
            }
        }

        private static void Container(PixelTexture tex)
        {
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(67, 74, 58);
                    if (x % 8 == 0) c = PixelColor.C(41, 47, 39);
                    if (x % 8 == 1) c = PixelColor.C(92, 100, 78);
                    if (y < 4 || y > 59) c = SteelDark;
                    if (PixelColor.Hash(x, y, 404) % 83 == 0) c = Rust;
                    if (y >= 28 && y <= 34 && (x + y) % 14 < 7) c = PixelColor.C(172, 137, 40);
                    tex.Set(x, y, c);
                }
            }
        }

        private static void Concrete(PixelTexture tex)
        {
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 207) % 17 - 8;
                    Color32 c = PixelColor.Scale(PixelColor.C(79, 82, 79), 1f + noise * 0.011f);
                    if (y % 21 == 0 || x % 32 == 0) c = PixelColor.C(43, 47, 47);
                    if (y > 44 && x > 40 && (x + y) % 9 < 4) c = PixelColor.Scale(c, 0.7f);
                    if (x >= 8 && x <= 14 && y >= 8 && y <= 14) c = Red;
                    tex.Set(x, y, c);
                }
            }
        }

        private static void WallArrow(PixelTexture tex)
        {
            Concrete(tex);
            PaintArrow(tex, 1, PixelColor.C(219, 179, 58), PixelColor.C(88, 74, 38));
            Rect(tex, 8, 52, 48, 2, PixelColor.C(53, 57, 54));
        }

        private static void WallSector(PixelTexture tex)
        {
            Concrete(tex);
            Rect(tex, 4, 4, 56, 20, PixelColor.C(33, 39, 37));
            PixelFont.DrawCentered(tex, "SECTOR", 32, 17, 1, PixelColor.C(223, 215, 184));
            PixelFont.DrawCentered(tex, "01", 32, 7, 1, Amber);
            Rect(tex, 6, 26, 52, 2, Amber);
        }

        private static void PaintArrow(PixelTexture tex, int direction, Color32 paint, Color32 shadow)
        {
            for (int y = 13; y <= 52; y++)
            {
                for (int x = 20; x <= 43; x++)
                {
                    bool shaft = x >= 29 && x <= 34 && y >= 14 && y <= 39;
                    bool head = y >= 38 && y <= 52 && Mathf.Abs(x - 31) <= (52 - y);
                    if (!shaft && !head)
                        continue;

                    int tx = x;
                    int ty = y;
                    switch (direction & 3)
                    {
                        case 1: tx = y; ty = 63 - x; break;
                        case 2: tx = 63 - x; ty = 63 - y; break;
                        case 3: tx = 63 - y; ty = x; break;
                    }
                    tex.Set(tx, ty, shadow);
                    tex.Set(tx + 1, ty, paint);
                    tex.Set(tx, ty + 1, paint);
                }
            }
        }

        public static PixelTexture Desk()
        {
            PixelTexture tex = new PixelTexture(64, 30);
            Rect(tex, 2, 18, 60, 7, PixelColor.C(83, 66, 45));
            Rect(tex, 2, 24, 60, 2, PixelColor.C(51, 40, 28));
            Rect(tex, 4, 5, 5, 14, SteelDark);
            Rect(tex, 55, 5, 5, 14, SteelDark);
            Rect(tex, 12, 6, 18, 11, PixelColor.C(70, 58, 41));
            Rect(tex, 13, 7, 16, 9, PixelColor.C(90, 74, 52));
            Rect(tex, 15, 9, 12, 1, SteelDark);
            Rect(tex, 15, 12, 12, 1, SteelDark);
            Rect(tex, 40, 6, 12, 11, PixelColor.C(62, 52, 38));
            Rect(tex, 41, 8, 10, 1, SteelDark);
            Rect(tex, 41, 11, 10, 1, SteelDark);
            tex.Set(22, 4, Amber);
            tex.Set(43, 4, Red);
            return tex;
        }

        public static PixelTexture AccessPanel()
        {
            PixelTexture tex = new PixelTexture(40, 56);
            Rect(tex, 2, 2, 36, 52, SteelDark);
            Rect(tex, 4, 4, 32, 48, PixelColor.C(43, 52, 51));
            Rect(tex, 7, 35, 26, 13, PixelColor.C(7, 18, 17));
            Rect(tex, 8, 36, 24, 11, PixelColor.C(18, 52, 44));
            for (int i = 0; i < 5; i++)
                Rect(tex, 10, 38 + i * 2, 20 - i * 2, 1, PixelColor.C(92, 210, 150));
            Rect(tex, 8, 6, 24, 24, PixelColor.C(22, 28, 28));
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    Rect(tex, 11 + col * 7, 10 + row * 5, 5, 3, PixelColor.C(71, 82, 80));
                    Rect(tex, 11 + col * 7, 10 + row * 5, 5, 1, SteelLight);
                }
            }
            Rect(tex, 32, 47, 3, 3, Green);
            Rect(tex, 32, 42, 3, 3, Amber);
            Rect(tex, 2, 2, 36, 1, SteelLight);
            Rect(tex, 2, 2, 1, 52, SteelLight);
            return tex;
        }

        public static PixelTexture AccessButton(string label, Color32 accent)
        {
            PixelTexture tex = new PixelTexture(30, 30);
            Rect(tex, 1, 1, 28, 28, SteelDark);
            Rect(tex, 3, 3, 24, 24, PixelColor.C(55, 65, 62));
            Rect(tex, 5, 5, 20, 20, accent);
            Rect(tex, 6, 6, 18, 18, PixelColor.Scale(accent, 0.55f));
            Rect(tex, 8, 8, 14, 14, PixelColor.C(18, 24, 23));
            if (!string.IsNullOrEmpty(label))
                StampLetter(tex, label[0], 11, 11, accent);
            return tex;
        }

        public static PixelTexture LabWall(int variant)
        {
            PixelTexture tex = new PixelTexture(64, 64);
            Color32 baseColor = variant == 0 ? PixelColor.C(46, 54, 58)
                : variant == 1 ? PixelColor.C(40, 48, 53)
                : variant == 2 ? PixelColor.C(52, 58, 60)
                : PixelColor.C(36, 44, 50);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = baseColor;
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 300 + variant) % 17 - 8;
                    c = PixelColor.Scale(c, 1f + noise * 0.01f);
                    if (y % 16 == 0 || x % 32 == 0) c = PixelColor.Scale(c, 0.58f);
                    else if (y % 16 == 1 || x % 32 == 1) c = PixelColor.Scale(c, 1.12f);
                    bool rivet = (x % 32 == 4 || x % 32 == 28) && (y % 16 == 4 || y % 16 == 12);
                    if (rivet) c = PixelColor.C(90, 102, 106);
                    if (variant == 2 && y >= 42 && y <= 50)
                    {
                        c = (x + y) % 10 < 5 ? PixelColor.C(118, 98, 32) : PixelColor.C(24, 28, 30);
                        if (y == 42 || y == 50) c = PixelColor.Scale(c, 0.75f);
                    }
                    if (variant == 3 && x >= 28 && x <= 35 && y >= 18 && y <= 46)
                    {
                        c = PixelColor.C(24, 34, 36);
                        if (x == 28 || x == 35 || y == 18 || y == 46) c = SteelLight;
                        if (y % 4 == 0 && x > 29 && x < 34) c = PixelColor.C(56, 120, 108);
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture LabFloor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(34, 40, 44);
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 410) % 15 - 7;
                    c = PixelColor.Scale(c, 1f + noise * 0.012f);
                    if (y % 16 == 0 || x % 16 == 0) c = PixelColor.C(18, 22, 26);
                    else if (y % 16 == 1 || x % 16 == 1) c = PixelColor.Scale(c, 1.18f);
                    if ((x % 16 == 3 || x % 16 == 13) && (y % 16 == 3 || y % 16 == 13))
                        c = PixelColor.C(58, 66, 70);
                    if (x >= 24 && x <= 39 && y % 32 >= 14 && y % 32 <= 18)
                        c = ((x + y) % 8 < 4) ? PixelColor.C(92, 74, 24) : PixelColor.C(28, 30, 32);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture LabCeiling()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(20, 25, 30);
                    if (y % 16 == 0 || x % 32 == 0) c = PixelColor.C(12, 15, 19);
                    if (y >= 24 && y <= 40 && x >= 8 && x <= 55)
                    {
                        c = PixelColor.C(28, 34, 38);
                        if (y % 4 == 0) c = PixelColor.C(40, 46, 50);
                        if (x == 8 || x == 55 || y == 24 || y == 40) c = PixelColor.C(52, 60, 64);
                    }
                    if (x >= 60 && x <= 62 && y % 16 >= 5 && y % 16 <= 10)
                        c = PixelColor.C(34, 42, 46);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public static PixelTexture LabDoor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(42, 49, 54);
                    if ((x < 6 || x > 57 || y < 6 || y > 57) && (x + y) % 10 < 5)
                        c = PixelColor.C(118, 92, 28);
                    else if (x < 6 || x > 57 || y < 6 || y > 57)
                        c = PixelColor.C(26, 30, 33);
                    if (x >= 10 && x <= 53 && y >= 10 && y <= 53)
                    {
                        c = PixelColor.C(54, 62, 66);
                        if (x == 31 || x == 32) c = PixelColor.C(18, 22, 26);
                        if (y == 10 || y == 53) c = PixelColor.C(80, 90, 94);
                        if (y >= 22 && y <= 26 && x >= 16 && x <= 47)
                            c = PixelColor.C(32, 40, 44);
                    }
                    if (x >= 44 && x <= 48 && y >= 28 && y <= 34)
                        c = PixelColor.C(180, 52, 44);
                    if (x == 46 && y >= 29 && y <= 33)
                        c = PixelColor.C(255, 130, 96);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static void StampLetter(PixelTexture tex, char letter, int x, int y, Color32 color)
        {
            int[] rows;
            switch (letter)
            {
                case 'A': rows = new[] { 0b010, 0b101, 0b111, 0b101, 0b101 }; break;
                case 'B': rows = new[] { 0b110, 0b101, 0b110, 0b101, 0b110 }; break;
                case 'C': rows = new[] { 0b011, 0b100, 0b100, 0b100, 0b011 }; break;
                default: rows = new[] { 0b111, 0b001, 0b010, 0b100, 0b111 }; break;
            }
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if ((rows[row] & (1 << (2 - col))) == 0)
                        continue;
                    tex.Set(x + col * 2, y + (4 - row) * 2, color);
                    tex.Set(x + col * 2 + 1, y + (4 - row) * 2, color);
                    tex.Set(x + col * 2, y + (4 - row) * 2 + 1, color);
                    tex.Set(x + col * 2 + 1, y + (4 - row) * 2 + 1, color);
                }
            }
        }

        private static void Rect(PixelTexture tex, int x, int y, int width, int height, Color32 color)
        {
            for (int py = y; py < y + height; py++)
                for (int px = x; px < x + width; px++)
                    tex.Set(px, py, color);
        }
    }
}
