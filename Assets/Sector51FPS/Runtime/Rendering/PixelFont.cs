using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Tiny 5x7 bitmap font rendered into the frame buffer, so the HUD shares the pixel grid.
    /// </summary>
    public static class PixelFont
    {
        private const int GlyphWidth = 5;
        private const int GlyphHeight = 7;
        private static readonly Dictionary<char, string[]> Glyphs = BuildGlyphs();

        public static int Measure(string text, int scale = 1)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            return text.Length * (GlyphWidth + 1) * scale - scale;
        }

        public static void Draw(FrameBuffer surface, string text, int x, int y, int scale, Color32 color)
        {
            if (string.IsNullOrEmpty(text))
                return;

            for (int i = 0; i < text.Length; i++)
            {
                char c = Normalize(text[i]);
                if (!Glyphs.TryGetValue(c, out string[] glyph))
                    glyph = Glyphs['?'];

                for (int row = 0; row < GlyphHeight; row++)
                {
                    string bits = glyph[row];
                    int drawY = y + (GlyphHeight - 1 - row) * scale;
                    for (int col = 0; col < GlyphWidth; col++)
                    {
                        if (bits[col] != '1')
                            continue;
                        int drawX = x + col * scale;
                        if (scale == 1)
                        {
                            surface.Set(drawX, drawY, color);
                        }
                        else
                        {
                            surface.FillRect(drawX, drawY, scale, scale, color);
                        }
                    }
                }

                x += (GlyphWidth + 1) * scale;
            }
        }

        public static void DrawCentered(FrameBuffer surface, string text, int centerX, int y, int scale, Color32 color)
        {
            Draw(surface, text, centerX - Measure(text, scale) / 2, y, scale, color);
        }

        /// <summary>
        /// Draws the same bitmap glyphs into a procedural PixelTexture, so in-world signs can
        /// show readable military labels using the existing font instead of a second font.
        /// </summary>
        public static void Draw(PixelTexture target, string text, int x, int y, int scale, Color32 color)
        {
            if (target == null || string.IsNullOrEmpty(text))
                return;

            for (int i = 0; i < text.Length; i++)
            {
                char c = Normalize(text[i]);
                if (!Glyphs.TryGetValue(c, out string[] glyph))
                    glyph = Glyphs['?'];

                for (int row = 0; row < GlyphHeight; row++)
                {
                    string bits = glyph[row];
                    int drawY = y + (GlyphHeight - 1 - row) * scale;
                    for (int col = 0; col < GlyphWidth; col++)
                    {
                        if (bits[col] != '1')
                            continue;
                        int drawX = x + col * scale;
                        if (scale == 1)
                        {
                            target.Set(drawX, drawY, color);
                        }
                        else
                        {
                            for (int py = 0; py < scale; py++)
                                for (int px = 0; px < scale; px++)
                                    target.Set(drawX + px, drawY + py, color);
                        }
                    }
                }

                x += (GlyphWidth + 1) * scale;
            }
        }

        public static void DrawCentered(PixelTexture target, string text, int centerX, int y, int scale, Color32 color)
        {
            Draw(target, text, centerX - Measure(text, scale) / 2, y, scale, color);
        }

        private static char Normalize(char c)
        {
            if (c >= 'a' && c <= 'z')
                return (char)(c - 32);
            switch (c)
            {
                case 'Á': case 'À': case 'Ä': return 'A';
                case 'É': case 'È': case 'Ë': return 'E';
                case 'Í': case 'Ì': case 'Ï': return 'I';
                case 'Ó': case 'Ò': case 'Ö': return 'O';
                case 'Ú': case 'Ù': case 'Ü': return 'U';
                case 'Ñ': return 'N';
                case 'Ç': return 'C';
                default: return c;
            }
        }

        private static Dictionary<char, string[]> BuildGlyphs()
        {
            Dictionary<char, string[]> g = new Dictionary<char, string[]>
            {
                [' '] = Rows("00000", "00000", "00000", "00000", "00000", "00000", "00000"),
                ['A'] = Rows("01110", "10001", "10001", "11111", "10001", "10001", "10001"),
                ['B'] = Rows("11110", "10001", "10001", "11110", "10001", "10001", "11110"),
                ['C'] = Rows("01111", "10000", "10000", "10000", "10000", "10000", "01111"),
                ['D'] = Rows("11110", "10001", "10001", "10001", "10001", "10001", "11110"),
                ['E'] = Rows("11111", "10000", "10000", "11110", "10000", "10000", "11111"),
                ['F'] = Rows("11111", "10000", "10000", "11110", "10000", "10000", "10000"),
                ['G'] = Rows("01111", "10000", "10000", "10011", "10001", "10001", "01111"),
                ['H'] = Rows("10001", "10001", "10001", "11111", "10001", "10001", "10001"),
                ['I'] = Rows("11111", "00100", "00100", "00100", "00100", "00100", "11111"),
                ['J'] = Rows("00111", "00010", "00010", "00010", "00010", "10010", "01100"),
                ['K'] = Rows("10001", "10010", "10100", "11000", "10100", "10010", "10001"),
                ['L'] = Rows("10000", "10000", "10000", "10000", "10000", "10000", "11111"),
                ['M'] = Rows("10001", "11011", "10101", "10101", "10001", "10001", "10001"),
                ['N'] = Rows("10001", "11001", "10101", "10011", "10001", "10001", "10001"),
                ['O'] = Rows("01110", "10001", "10001", "10001", "10001", "10001", "01110"),
                ['P'] = Rows("11110", "10001", "10001", "11110", "10000", "10000", "10000"),
                ['Q'] = Rows("01110", "10001", "10001", "10001", "10101", "10010", "01101"),
                ['R'] = Rows("11110", "10001", "10001", "11110", "10100", "10010", "10001"),
                ['S'] = Rows("01111", "10000", "10000", "01110", "00001", "00001", "11110"),
                ['T'] = Rows("11111", "00100", "00100", "00100", "00100", "00100", "00100"),
                ['U'] = Rows("10001", "10001", "10001", "10001", "10001", "10001", "01110"),
                ['V'] = Rows("10001", "10001", "10001", "10001", "10001", "01010", "00100"),
                ['W'] = Rows("10001", "10001", "10001", "10101", "10101", "11011", "10001"),
                ['X'] = Rows("10001", "10001", "01010", "00100", "01010", "10001", "10001"),
                ['Y'] = Rows("10001", "10001", "01010", "00100", "00100", "00100", "00100"),
                ['Z'] = Rows("11111", "00001", "00010", "00100", "01000", "10000", "11111"),
                ['0'] = Rows("01110", "10001", "10011", "10101", "11001", "10001", "01110"),
                ['1'] = Rows("00100", "01100", "00100", "00100", "00100", "00100", "01110"),
                ['2'] = Rows("01110", "10001", "00001", "00010", "00100", "01000", "11111"),
                ['3'] = Rows("11110", "00001", "00001", "01110", "00001", "00001", "11110"),
                ['4'] = Rows("00010", "00110", "01010", "10010", "11111", "00010", "00010"),
                ['5'] = Rows("11111", "10000", "10000", "11110", "00001", "00001", "11110"),
                ['6'] = Rows("01110", "10000", "10000", "11110", "10001", "10001", "01110"),
                ['7'] = Rows("11111", "00001", "00010", "00100", "01000", "01000", "01000"),
                ['8'] = Rows("01110", "10001", "10001", "01110", "10001", "10001", "01110"),
                ['9'] = Rows("01110", "10001", "10001", "01111", "00001", "00001", "01110"),
                ['-'] = Rows("00000", "00000", "00000", "11111", "00000", "00000", "00000"),
                [':'] = Rows("00000", "00100", "00100", "00000", "00100", "00100", "00000"),
                ['.'] = Rows("00000", "00000", "00000", "00000", "00000", "01100", "01100"),
                ['!'] = Rows("00100", "00100", "00100", "00100", "00100", "00000", "00100"),
                ['?'] = Rows("01110", "10001", "00001", "00010", "00100", "00000", "00100"),
                ['/'] = Rows("00001", "00001", "00010", "00100", "01000", "10000", "10000"),
                ['%'] = Rows("11001", "11010", "00010", "00100", "01000", "01011", "10011"),
                ['+'] = Rows("00000", "00100", "00100", "11111", "00100", "00100", "00000"),
                ['['] = Rows("01110", "01000", "01000", "01000", "01000", "01000", "01110"),
                [']'] = Rows("01110", "00010", "00010", "00010", "00010", "00010", "01110"),
                ['<'] = Rows("00010", "00100", "01000", "10000", "01000", "00100", "00010"),
                ['>'] = Rows("01000", "00100", "00010", "00001", "00010", "00100", "01000"),
                ['·'] = Rows("00000", "00000", "01100", "01100", "00000", "00000", "00000"),
                ['_'] = Rows("00000", "00000", "00000", "00000", "00000", "00000", "11111"),
                ['\''] = Rows("00100", "00100", "01000", "00000", "00000", "00000", "00000")
            };
            return g;
        }

        private static string[] Rows(params string[] rows)
        {
            return rows;
        }
    }
}
