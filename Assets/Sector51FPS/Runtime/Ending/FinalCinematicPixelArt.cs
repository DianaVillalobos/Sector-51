using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Procedural pixel art for the final campaign cinematic. Everything is generated in-project
    /// as PixelTexture billboards so it uses the same raycast renderer and CRT palette as Level 3.
    /// </summary>
    public static class FinalCinematicPixelArt
    {
        private static readonly Color32 Transparent = PixelColor.C(0, 0, 0, 0);
        private static readonly Color32 Obsidian = PixelColor.C(14, 16, 24);
        private static readonly Color32 Basalt = PixelColor.C(31, 36, 46);
        private static readonly Color32 Steel = PixelColor.C(63, 73, 82);
        private static readonly Color32 SteelLight = PixelColor.C(104, 120, 128);
        private static readonly Color32 Cyan = PixelColor.C(72, 198, 204);
        private static readonly Color32 CyanBright = PixelColor.C(158, 244, 238);
        private static readonly Color32 Violet = PixelColor.C(142, 82, 214);
        private static readonly Color32 VioletBright = PixelColor.C(202, 138, 255);
        private static readonly Color32 Amber = PixelColor.C(224, 174, 62);

        public static PixelTexture Capsule(bool open)
        {
            PixelTexture tex = new PixelTexture(28, 56);
            for (int y = 0; y < 56; y++)
            {
                for (int x = 0; x < 28; x++)
                {
                    Color32 c = Transparent;
                    if (x >= 2 && x <= 25 && y >= 2 && y <= 53)
                    {
                        c = (x == 2 || x == 25 || y == 2 || y == 53) ? SteelLight
                            : (y <= 6 || y >= 50) ? Basalt
                            : Obsidian;

                        bool glass = x >= 6 && x <= 21 && y >= 9 && y <= 47;
                        if (glass)
                        {
                            if (open)
                            {
                                c = x <= 13 ? PixelColor.C(8, 13, 19, 210) : PixelColor.C(26, 38, 46, 185);
                                if (x == 14 || y == 9 || y == 47) c = VioletBright;
                                if ((x + y) % 11 == 0) c = Cyan;
                            }
                            else
                            {
                                c = (x + y) % 7 == 0 ? PixelColor.C(94, 208, 202, 130) : PixelColor.C(34, 98, 108, 105);
                                if (x == 6 || x == 21 || y == 9 || y == 47) c = Cyan;
                                if (x == 14 && y % 5 != 0) c = CyanBright;
                            }
                        }

                        if (open && x >= 16 && x <= 24 && (x == 16 || x == 24 || y == 10 || y == 44))
                            c = Violet;
                        if ((y == 4 || y == 52) && (x == 5 || x == 22)) c = Steel;
                        if (y >= 6 && y <= 8 && x >= 11 && x <= 16) c = Amber;
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        public enum AlienPose
        {
            Idle = 0,
            WalkA = 1,
            WalkB = 2,
            Wave = 3,
            Board = 4
        }

        public static PixelTexture Alien(AlienPose pose = AlienPose.Idle, int variant = 0)
        {
            PixelTexture tex = new PixelTexture(48, 64);
            Color32 skinDark = PixelColor.C(54, 118, 58);
            Color32 skin = PixelColor.C(96, 176, 88);
            Color32 skinLight = PixelColor.C(152, 214, 128);
            Color32 skinShadow = PixelColor.C(38, 86, 48);
            Color32 eyeBlack = PixelColor.C(8, 10, 14);
            Color32 eyeGloss = PixelColor.C(190, 224, 255);
            Color32 eyeGloss2 = PixelColor.C(120, 160, 210);
            Color32 outline = PixelColor.C(24, 52, 30);
            Color32 antenna = PixelColor.C(128, 214, 112);

            int bob = pose == AlienPose.WalkA ? 1 : pose == AlienPose.WalkB ? 0 : pose == AlienPose.Board ? 1 : 0;
            int armWave = pose == AlienPose.Wave ? 6 : 0;
            int lean = pose == AlienPose.Board ? 1 : 0;

            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 48; x++)
                    tex.Set(x, y, Transparent);

            void Put(int x, int y, Color32 c)
            {
                if (c.a == 0) return;
                tex.Set(x, y, c);
            }

            bool InEllipse(int x, int y, float cx, float cy, float rx, float ry)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                return dx * dx + dy * dy <= 1f;
            }

            void FillEllipse(int cx, int cy, int rx, int ry, System.Func<int, int, Color32> paint)
            {
                for (int y = cy - ry - 1; y <= cy + ry + 1; y++)
                    for (int x = cx - rx - 1; x <= cx + rx + 1; x++)
                    {
                        if (!InEllipse(x, y, cx, cy, rx, ry)) continue;
                        Put(x, y, paint(x, y));
                    }
            }

            int headCx = 24 + lean;
            int headCy = 46 + bob;
            FillEllipse(headCx, headCy, 11, 12, (x, y) =>
            {
                float nx = (x - headCx) / 11f;
                float ny = (y - headCy) / 12f;
                float d = nx * nx + ny * ny;
                if (d > 0.92f) return outline;
                if (ny < -0.15f && nx < 0.15f) return skinLight;
                if (ny > 0.35f || nx > 0.45f) return skinDark;
                if (((x + y + variant) % 11) == 0) return skinShadow;
                return skin;
            });

            // Antennas
            for (int i = 0; i < 5; i++)
            {
                Put(headCx - 4 - i / 3, headCy + 11 + i, i >= 3 ? antenna : skinDark);
                Put(headCx + 4 + i / 3, headCy + 11 + i, i >= 3 ? antenna : skinDark);
            }
            Put(headCx - 5, headCy + 16, skinLight);
            Put(headCx + 5, headCy + 16, skinLight);

            // Big black oval eyes
            int[] eyeX = { headCx - 5, headCx + 5 };
            for (int e = 0; e < 2; e++)
            {
                int ex = eyeX[e];
                int ey = headCy + 1;
                FillEllipse(ex, ey, 3, 5, (x, y) =>
                {
                    float dx = (x - ex) / 3f;
                    float dy = (y - ey) / 5f;
                    float d = dx * dx + dy * dy;
                    if (d > 0.88f) return outline;
                    return eyeBlack;
                });
                Put(ex - 1, ey + 2, eyeGloss);
                Put(ex - 1, ey + 1, eyeGloss2);
                Put(ex, ey + 2, eyeGloss2);
            }

            // Small nose and mouth
            Put(headCx - 1, headCy - 4, skinShadow);
            Put(headCx, headCy - 4, skinShadow);
            for (int x = headCx - 2; x <= headCx + 2; x++)
                Put(x, headCy - 7 + (x == headCx ? 0 : -1), outline);

            // Neck
            for (int y = headCy - 14; y < headCy - 11; y++)
                for (int x = headCx - 2; x <= headCx + 2; x++)
                    Put(x, y, x <= headCx - 1 ? skinShadow : skin);

            // Thin body
            int bodyCx = 24 + lean;
            int bodyTop = 30 + bob;
            int bodyBottom = 18 + bob;
            FillEllipse(bodyCx, 24 + bob, 5, 8, (x, y) =>
            {
                float nx = (x - bodyCx) / 5f;
                float ny = (y - (24 + bob)) / 8f;
                float d = nx * nx + ny * ny;
                if (d > 0.9f) return outline;
                if (nx < -0.15f) return skinShadow;
                if (nx > 0.35f) return skinDark;
                if (ny > 0.2f) return skinLight;
                return skin;
            });
            // chest detail
            Put(bodyCx - 1, 25 + bob, skinLight);
            Put(bodyCx, 24 + bob, skinLight);

            // Arms
            void DrawArm(int side, int lift)
            {
                int dir = side == 0 ? -1 : 1;
                int sx = bodyCx + dir * 4;
                int sy = 28 + bob;
                int ex = bodyCx + dir * (8 + (pose == AlienPose.Board ? 1 : 0));
                int ey = 20 + bob + lift;
                if (pose == AlienPose.WalkA) ey += side == 0 ? 2 : -2;
                if (pose == AlienPose.WalkB) ey += side == 0 ? -2 : 2;
                for (int i = 0; i <= 8; i++)
                {
                    float t = i / 8f;
                    int x = Mathf.RoundToInt(Mathf.Lerp(sx, ex, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(sy, ey, t));
                    Color32 c = t < 0.5f ? skin : skinDark;
                    Put(x, y, c);
                    Put(x, y - 1, t > 0.7f ? skinShadow : outline);
                }
                // 3-finger hand
                int hx = ex;
                int hy = ey;
                Put(hx, hy, skinLight);
                Put(hx + dir, hy - 1, skinLight);
                Put(hx - dir, hy - 1, skinLight);
                Put(hx, hy + 1, skinLight);
                Put(hx + dir * 2, hy - 2, skinLight);
                Put(hx, hy - 2, skinLight);
                Put(hx - dir, hy - 2, skinLight);
            }
            DrawArm(0, 0);
            DrawArm(1, pose == AlienPose.Wave ? armWave : 0);

            // Legs
            void DrawLeg(int side)
            {
                int dir = side == 0 ? -1 : 1;
                int sx = bodyCx + dir * 2;
                int sy = 17 + bob;
                int ex = bodyCx + dir * (3 + (pose == AlienPose.WalkA && side == 0 ? -1 : pose == AlienPose.WalkA && side == 1 ? 1 : pose == AlienPose.WalkB && side == 0 ? 1 : pose == AlienPose.WalkB && side == 1 ? -1 : 0));
                int ey = 4;
                if (pose == AlienPose.Board) ey = 6;
                for (int i = 0; i <= 10; i++)
                {
                    float t = i / 10f;
                    int x = Mathf.RoundToInt(Mathf.Lerp(sx, ex, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(sy, ey, t));
                    Put(x, y, t > 0.5f ? skinDark : skin);
                    Put(x + dir, y, skinShadow);
                }
                Put(ex - 1, 3, outline);
                Put(ex, 3, skinDark);
                Put(ex + 1, 3, outline);
                Put(ex, 2, skinShadow);
            }
            DrawLeg(0);
            DrawLeg(1);

            return tex;
        }

        public static PixelTexture AlienFreed()
        {
            return Alien(AlienPose.Idle, 0);
        }

        public static PixelTexture Ship()
        {
            PixelTexture tex = new PixelTexture(128, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    Color32 c = Transparent;

                    float hullD = Mathf.Pow((x - 64f) / 60f, 2f) + Mathf.Pow((y - 27f) / 18f, 2f);
                    if (hullD <= 1f)
                    {
                        c = y >= 30 ? PixelColor.C(38, 46, 62) : Obsidian;
                        if (y == 27 || y == 28) c = SteelLight;
                        if (y <= 17) c = PixelColor.C(17, 22, 34);
                    }

                    float domeD = Mathf.Pow((x - 64f) / 22f, 2f) + Mathf.Pow((y - 43f) / 17f, 2f);
                    if (domeD <= 1f && y >= 31)
                    {
                        c = Mathf.Abs(x - 64f) <= 2f || y >= 54 ? VioletBright : PixelColor.C(58, 92, 132, 225);
                        if ((x + y) % 9 == 0) c = CyanBright;
                        if (y == 32) c = SteelLight;
                    }

                    if (y >= 12 && y <= 16 && hullD <= 1f && (x + 2) % 16 <= 2)
                        c = (x / 16) % 2 == 0 ? CyanBright : VioletBright;
                    if (x >= 58 && x <= 70 && y >= 8 && y <= 13) c = Cyan;
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }
    }
}
