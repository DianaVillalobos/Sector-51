using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    public sealed class HudState
    {
        public float Health;
        public float Battery;
        public bool FlashlightOn;
        public string InteractPrompt;
        public string Objective;
        public string Message;
        public float MessageTimer;
        public string Hint;
        public float HintTimer;
        public bool EnemyAlert;
        public bool SecurityAlert;
        public bool Paused;
        public bool Alive;
        public float Elapsed;
        public float ControlsTimer;
        public float DamageFlash;
        public bool Completed;
        public CablePuzzle Puzzle;
        public AccessKeypad Keypad;
        public ButtonSequencePuzzle Sequence;
        public AlienGlyphPuzzle GlyphPuzzle;

        // Optional text overrides so each level can present its own narrative while the
        // renderer keeps a single visual language. Null values fall back to Level 1 text.
        public string IntroTitle;
        public string IntroSubtitle;
        public string CompletionTitle;
        public string CompletionSubtitle;
        public string CompletionLine1;
        public string CompletionLine2;
        public string PauseLineExtra;
    }

    public sealed class HudRenderer
    {
        private static readonly Color32 Cyan = PixelColor.C(114, 216, 207);
        private static readonly Color32 DimCyan = PixelColor.C(45, 96, 96);
        private static readonly Color32 White = PixelColor.C(211, 223, 220);
        private static readonly Color32 Yellow = PixelColor.C(219, 179, 58);
        private static readonly Color32 Red = PixelColor.C(222, 67, 57);
        private static readonly Color32 Green = PixelColor.C(100, 203, 125);
        private static readonly Color32 Dark = PixelColor.C(7, 11, 16);

        private readonly FrameBuffer surface;

        public HudRenderer(FrameBuffer surface)
        {
            this.surface = surface;
        }

        public void Draw(HudState state)
        {
            DrawTopBar(state);
            DrawVitalBars(state);
            DrawCrosshair(state);
            DrawMessages(state);

            if (state.DamageFlash > 0.01f)
                DrawDamageFlash(state.DamageFlash);

            if (state.Paused)
                DrawPauseOverlay(state);
            else if (!state.Alive)
                DrawGameOverOverlay();
            else if (state.Completed)
                DrawCompletionOverlay(state);

            if (state.Puzzle != null && state.Puzzle.Open && state.Alive && !state.Paused)
                DrawPuzzleOverlay(state.Puzzle, state.Elapsed);

            if (state.Keypad != null && state.Keypad.Open && state.Alive && !state.Paused)
                DrawKeypadOverlay(state.Keypad, state.Elapsed);

            if (state.Sequence != null && state.Sequence.Open && state.Alive && !state.Paused)
                DrawSequenceOverlay(state.Sequence, state.Elapsed);

            if (state.GlyphPuzzle != null && state.GlyphPuzzle.Open && state.Alive && !state.Paused)
                DrawGlyphPuzzleOverlay(state.GlyphPuzzle, state.Elapsed);
        }

        private void DrawTopBar(HudState state)
        {
            int w = surface.Width;
            surface.FillRect(6, surface.Height - 25, w - 12, 19, PixelColor.C(6, 11, 15));
            surface.FrameRect(6, surface.Height - 25, w - 12, 19, DimCyan);
            PixelFont.Draw(surface, "SECTOR 51", 12, surface.Height - 17, 1, Cyan);
            PixelFont.Draw(surface, "// SENAL PERDIDA", 82, surface.Height - 17, 1, DimCyan);

            int seconds = Mathf.FloorToInt(state.Elapsed);
            string clock = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            PixelFont.Draw(surface, clock, w - 40, surface.Height - 17, 1, Cyan);

            if (state.EnemyAlert || state.SecurityAlert)
            {
                bool blink = Mathf.FloorToInt(state.Elapsed * 4f) % 2 == 0;
                if (blink)
                {
                    string alert = state.EnemyAlert ? "! CONTACTO HOSTIL !" : "! ALERTA DE SEGURIDAD !";
                    PixelFont.DrawCentered(surface, alert, w / 2, surface.Height - 17, 1, Red);
                }
            }
        }

        private void DrawVitalBars(HudState state)
        {
            int bottom = 10;
            DrawBar(10, bottom, 116, 9, state.Health / PlayerVitals.MaxHealth, "VIDA", HealthColor(state.Health));
            DrawBar(surface.Width - 126, bottom, 116, 9, state.Battery / Flashlight.MaxBattery,
                state.FlashlightOn ? "BATERIA F:ON" : "BATERIA F:OFF", BatteryColor(state.Battery));

            // Above the bar labels (y 22-28) so the controls line no longer overlaps "VIDA".
            PixelFont.Draw(surface, "WASD MOVER  SHIFT CORRER  E USAR  ESC PAUSA", 10, bottom + 22, 1, DimCyan);
        }

        private void DrawBar(int x, int y, int width, int height, float ratio, string label, Color32 color)
        {
            surface.FillRect(x - 1, y - 1, width + 2, height + 2, Dark);
            surface.FrameRect(x - 1, y - 1, width + 2, height + 2, DimCyan);
            int fill = Mathf.RoundToInt(Mathf.Clamp01(ratio) * (width - 2));
            for (int i = 0; i < fill; i++)
            {
                int segmentX = x + 1 + i;
                Color32 c = i % 8 == 7 ? PixelColor.Scale(color, 0.7f) : color;
                surface.FillRect(segmentX, y, 1, height, c);
            }
            PixelFont.Draw(surface, label, x, y + height + 3, 1, White);
        }

        private void DrawCrosshair(HudState state)
        {
            int cx = surface.Width / 2;
            int cy = (int)(surface.Height * 0.5f);
            Color32 color = state.InteractPrompt != null ? Yellow : PixelColor.C(142, 176, 174);
            surface.FillRect(cx - 5, cy, 3, 1, color);
            surface.FillRect(cx + 3, cy, 3, 1, color);
            surface.FillRect(cx, cy - 5, 1, 3, color);
            surface.FillRect(cx, cy + 3, 1, 3, color);
            surface.Set(cx, cy, White);
        }

        private void DrawMessages(HudState state)
        {
            if (!string.IsNullOrEmpty(state.InteractPrompt) && state.Alive && !state.Paused)
            {
                string prompt = "[" + state.InteractPrompt + "]";
                int promptWidth = PixelFont.Measure(prompt, 1) + 10;
                int px = surface.Width / 2 - promptWidth / 2;
                int py = (int)(surface.Height * 0.5f) - 34;
                surface.FillRect(px, py, promptWidth, 12, PixelColor.C(8, 15, 18));
                surface.FrameRect(px, py, promptWidth, 12, DimCyan);
                PixelFont.Draw(surface, prompt, px + 5, py + 3, 1, Yellow);
            }

            // Full-screen completion / game-over overlays own the centre of the screen:
            // background texts (objective, messages, intro, hints) are not drawn behind them.
            bool fullScreenOverlay = state.Completed || !state.Alive;
            bool overlayOpen = (state.Puzzle != null && state.Puzzle.Open) ||
                (state.Keypad != null && state.Keypad.Open) ||
                (state.Sequence != null && state.Sequence.Open) ||
                (state.GlyphPuzzle != null && state.GlyphPuzzle.Open);

            if (!string.IsNullOrEmpty(state.Objective) && !fullScreenOverlay)
            {
                PixelFont.DrawCentered(surface, state.Objective, surface.Width / 2, 42, 1, DimCyan);
            }

            if (!string.IsNullOrEmpty(state.Message) && state.MessageTimer > 0f && !fullScreenOverlay)
            {
                int width = PixelFont.Measure(state.Message, 1) + 16;
                int x = Mathf.Max(4, surface.Width / 2 - width / 2);
                int y = 60;
                surface.FillRect(x, y, width, 15, PixelColor.C(5, 10, 14));
                surface.FrameRect(x, y, width, 15, DimCyan);
                PixelFont.Draw(surface, state.Message, x + 8, y + 4, 1, White);
            }

            // Intro title sits above the crosshair (y 156-182), clear of the interaction
            // prompt (y ~101-113) and the message box (y 60-75) it used to overlap.
            if (state.ControlsTimer > 0f && state.Elapsed < 12f && !state.Paused && !fullScreenOverlay && !overlayOpen)
            {
                PixelFont.DrawCentered(surface,
                    string.IsNullOrEmpty(state.IntroTitle) ? "LA SENAL TE TRAJO AQUI" : state.IntroTitle,
                    surface.Width / 2, 168, 2, Cyan);
                PixelFont.DrawCentered(surface,
                    string.IsNullOrEmpty(state.IntroSubtitle) ? "CLICK PARA BLOQUEAR EL RATON" : state.IntroSubtitle,
                    surface.Width / 2, 156, 1, White);
            }

            if (!string.IsNullOrEmpty(state.Hint) && state.HintTimer > 0f && !fullScreenOverlay &&
                !state.Paused && !overlayOpen)
                DrawHint(state.Hint);
        }

        private void DrawHint(string hint)
        {
            List<string> lines = Wrap(hint, 420);
            int width = 0;
            for (int i = 0; i < lines.Count; i++)
                width = Mathf.Max(width, PixelFont.Measure(lines[i], 1));
            width += 18;
            int height = lines.Count * 10 + 13;
            int x = surface.Width / 2 - width / 2;
            int y = 88;

            surface.FillRect(x, y, width, height, PixelColor.C(7, 12, 16));
            surface.FrameRect(x, y, width, height, PixelColor.C(52, 82, 80));
            PixelFont.Draw(surface, "PISTA", x + 6, y + height - 9, 1, Yellow);
            for (int i = 0; i < lines.Count; i++)
                PixelFont.Draw(surface, lines[i], x + 9, y + height - 20 - i * 10, 1,
                    PixelColor.C(196, 211, 205));
        }

        private void DrawKeypadOverlay(AccessKeypad keypad, float elapsed)
        {
            Dim(0, 0, surface.Width, surface.Height, 0.76f);

            int width = 360;
            int height = 178;
            int x = surface.Width / 2 - width / 2;
            int y = surface.Height / 2 - height / 2;
            Color32 border = keypad.Solved ? Green : Yellow;
            surface.FillRect(x, y, width, height, PixelColor.C(5, 9, 12));
            surface.FrameRect(x, y, width, height, border);
            surface.FrameRect(x + 3, y + 3, width - 6, height - 6, PixelColor.C(37, 52, 53));

            PixelFont.DrawCentered(surface, keypad.Title, surface.Width / 2, y + height - 17, 1, Cyan);
            PixelFont.DrawCentered(surface, keypad.Status, surface.Width / 2, y + height - 33, 1,
                keypad.Solved ? Green : Yellow);

            int slotWidth = 22;
            int gap = 8;
            int total = keypad.Length * slotWidth + (keypad.Length - 1) * gap;
            int startX = surface.Width / 2 - total / 2;
            for (int i = 0; i < keypad.Length; i++)
            {
                int sx = startX + i * (slotWidth + gap);
                bool filled = i < keypad.Entered.Length;
                surface.FillRect(sx, y + height - 88, slotWidth, 26, PixelColor.C(11, 20, 22));
                surface.FrameRect(sx, y + height - 88, slotWidth, 26,
                    filled ? Cyan : PixelColor.C(48, 70, 70));
                char digit = keypad.EntryAt(i);
                PixelFont.DrawCentered(surface, filled ? digit.ToString() : "_",
                    sx + slotWidth / 2, y + height - 80, 2, filled ? White : DimCyan);
            }

            bool blink = Mathf.FloorToInt(elapsed * 3f) % 2 == 0;
            PixelFont.DrawCentered(surface, blink ? "SISTEMA DE ACCESO EN ESPERA" : "SISTEMA DE ACCESO ......",
                surface.Width / 2, y + 58, 1, DimCyan);
            PixelFont.DrawCentered(surface, "0-9 INTRODUCIR   BACKSPACE BORRAR",
                surface.Width / 2, y + 31, 1, White);
            PixelFont.DrawCentered(surface, "ENTER CONFIRMAR   ESC SALIR",
                surface.Width / 2, y + 17, 1, DimCyan);
        }

        private void DrawSequenceOverlay(ButtonSequencePuzzle sequence, float elapsed)
        {
            Dim(0, 0, surface.Width, surface.Height, 0.76f);

            int width = 360;
            int height = 180;
            int x = surface.Width / 2 - width / 2;
            int y = surface.Height / 2 - height / 2;
            Color32 border = sequence.Solved ? Green : Yellow;
            surface.FillRect(x, y, width, height, PixelColor.C(5, 9, 12));
            surface.FrameRect(x, y, width, height, border);
            surface.FrameRect(x + 3, y + 3, width - 6, height - 6, PixelColor.C(37, 52, 53));

            PixelFont.DrawCentered(surface, sequence.Title, surface.Width / 2, y + height - 17, 1, Cyan);
            PixelFont.DrawCentered(surface, sequence.Status, surface.Width / 2, y + height - 33, 1,
                sequence.Solved ? Green : Yellow);

            int buttonWidth = 54;
            int gap = 18;
            int total = ButtonSequencePuzzle.ButtonCount * buttonWidth +
                (ButtonSequencePuzzle.ButtonCount - 1) * gap;
            int startX = surface.Width / 2 - total / 2;
            for (int i = 0; i < ButtonSequencePuzzle.ButtonCount; i++)
            {
                int bx = startX + i * (buttonWidth + gap);
                bool selected = i == sequence.Cursor && !sequence.Solved;
                surface.FillRect(bx, y + height - 92, buttonWidth, 34,
                    selected ? PixelColor.C(38, 52, 42) : PixelColor.C(11, 20, 22));
                surface.FrameRect(bx, y + height - 92, buttonWidth, 34,
                    selected ? Yellow : PixelColor.C(48, 70, 70));
                PixelFont.DrawCentered(surface, sequence.ButtonAt(i).ToString(), bx + buttonWidth / 2,
                    y + height - 82, 2, selected ? White : Cyan);
            }

            int slotWidth = 22;
            int slotGap = 7;
            int slotTotal = sequence.Length * slotWidth + (sequence.Length - 1) * slotGap;
            int slotStart = surface.Width / 2 - slotTotal / 2;
            for (int i = 0; i < sequence.Length; i++)
            {
                int sx = slotStart + i * (slotWidth + slotGap);
                bool filled = i < sequence.EnteredCount;
                surface.FillRect(sx, y + 44, slotWidth, 20, PixelColor.C(11, 20, 22));
                surface.FrameRect(sx, y + 44, slotWidth, 20,
                    filled ? Green : PixelColor.C(48, 70, 70));
                PixelFont.DrawCentered(surface, sequence.EnteredAt(i).ToString(), sx + slotWidth / 2,
                    y + 50, 1, filled ? White : DimCyan);
            }

            PixelFont.DrawCentered(surface, "IZQ/DER ELEGIR   E PULSAR",
                surface.Width / 2, y + 28, 1, White);
            PixelFont.DrawCentered(surface, "ESC SALIR", surface.Width / 2, y + 14, 1, DimCyan);
        }

        private void DrawPuzzleOverlay(CablePuzzle puzzle, float elapsed)
        {
            Dim(0, 0, surface.Width, surface.Height, 0.76f);

            int width = 372;
            int height = 196;
            int x = surface.Width / 2 - width / 2;
            int y = surface.Height / 2 - height / 2;
            Color32 border = puzzle.Solved ? Green : Yellow;
            surface.FillRect(x, y, width, height, PixelColor.C(5, 9, 12));
            surface.FrameRect(x, y, width, height, border);
            surface.FrameRect(x + 3, y + 3, width - 6, height - 6, PixelColor.C(37, 52, 53));

            PixelFont.DrawCentered(surface, "TERMINAL DE CIRCUITOS", surface.Width / 2, y + height - 17, 1, Cyan);
            PixelFont.DrawCentered(surface, puzzle.Status, surface.Width / 2, y + height - 32, 1,
                puzzle.Solved ? Green : Yellow);

            bool blink = Mathf.FloorToInt(elapsed * 3f) % 2 == 0;
            if (blink)
                PixelFont.Draw(surface, "ENERGIA: ESTABLE", x + 14, y + height - 48, 1, Green);
            else
                PixelFont.Draw(surface, "ENERGIA:  ......", x + 14, y + height - 48, 1, DimCyan);

            int rowY = y + height - 68;
            for (int i = 0; i < puzzle.CableCount; i++)
            {
                int ry = rowY - i * 17;
                bool selected = i == puzzle.Cursor && !puzzle.Solved;
                if (selected)
                {
                    surface.FillRect(x + 10, ry - 3, width - 20, 14, PixelColor.C(24, 35, 36));
                    surface.FrameRect(x + 10, ry - 3, width - 20, 14, Yellow);
                }

                surface.FillRect(x + 17, ry, 9, 9, puzzle.CableColor(i));
                surface.FrameRect(x + 17, ry, 9, 9, PixelColor.C(14, 18, 19));
                PixelFont.Draw(surface, "CABLE " + puzzle.CableName(i), x + 32, ry + 1, 1, White);

                int socket = puzzle.Assignment[i];
                PixelFont.Draw(surface, "-->", x + 126, ry + 1, 1, DimCyan);
                surface.FillRect(x + 150, ry - 1, 15, 12, PixelColor.C(13, 26, 27));
                surface.FrameRect(x + 150, ry - 1, 15, 12, selected ? Yellow : DimCyan);
                PixelFont.DrawCentered(surface, (socket + 1).ToString("0"), x + 158, ry + 2, 1,
                    puzzle.Solved ? Green : Cyan);
            }

            // Connector bank on the right.
            int bankX = x + width - 92;
            PixelFont.Draw(surface, "CONECTORES", bankX, y + height - 68, 1, DimCyan);
            for (int i = 0; i < puzzle.SocketCount; i++)
            {
                int sx = bankX + (i % 5) * 16;
                int sy = y + height - 84;
                Color32 colour = puzzle.Variant >= 2
                    ? PixelColor.C(38, 49, 50)
                    : puzzle.CableColor(i);
                surface.FillRect(sx, sy, 11, 10, PixelColor.C(11, 18, 19));
                surface.FrameRect(sx, sy, 11, 10, colour);
                PixelFont.DrawCentered(surface, (i + 1).ToString("0"), sx + 6, sy + 2, 1,
                    puzzle.Variant >= 2 ? White : colour);
            }

            if (puzzle.Solved)
            {
                // Small electric arc / power surge animation shown only after completion.
                int phase = Mathf.FloorToInt(elapsed * 12f);
                for (int i = 0; i < 10; i++)
                {
                    int sx = x + 24 + (PixelColor.Hash(i, phase, 117) % (width - 48));
                    int sy = y + height - 54 - (i % 3) * 4;
                    surface.FillRect(sx, sy, 2, 1, Green);
                    surface.FillRect(sx + 1, sy + 1, 1, 2, PixelColor.C(230, 255, 236));
                }
                int bar = Mathf.RoundToInt((width - 40) * Mathf.Clamp01(0.35f + 0.65f *
                    Mathf.Abs(Mathf.Sin(elapsed * 2.2f))));
                surface.FillRect(x + 20, y + 54, width - 40, 3, PixelColor.C(24, 40, 37));
                surface.FillRect(x + 20, y + 54, bar, 3, Green);
            }

            PixelFont.DrawCentered(surface, puzzle.Clue(), surface.Width / 2, y + 42, 1,
                puzzle.Solved ? Green : PixelColor.C(194, 168, 88));
            PixelFont.DrawCentered(surface, "ARRIBA/ABAJO CABLE   IZQ/DER CONECTOR", surface.Width / 2, y + 27, 1, DimCyan);
            PixelFont.DrawCentered(surface, "E CONECTAR   ESC SALIR", surface.Width / 2, y + 14, 1, DimCyan);
        }

        private static List<string> Wrap(string text, int maxWidth)
        {
            List<string> lines = new List<string>();
            string[] words = text.Split(' ');
            string line = "";
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = line.Length == 0 ? words[i] : line + " " + words[i];
                if (PixelFont.Measure(candidate, 1) > maxWidth && line.Length > 0)
                {
                    lines.Add(line);
                    line = words[i];
                }
                else
                {
                    line = candidate;
                }
            }
            if (line.Length > 0)
                lines.Add(line);
            return lines;
        }

        private void DrawDamageFlash(float strength)
        {
            int w = surface.Width;
            int h = surface.Height;
            int thickness = Mathf.RoundToInt(6f + strength * 14f);
            Color32 tint = new Color32(Red.r, Red.g, Red.b, 255);

            for (int i = 0; i < thickness; i++)
            {
                float t = (1f - i / (float)thickness) * strength * 0.8f;
                for (int x = 0; x < w; x++)
                {
                    surface.Pixels[i * w + x] = PixelColor.Mix(surface.Pixels[i * w + x], tint, t);
                    surface.Pixels[(h - 1 - i) * w + x] = PixelColor.Mix(surface.Pixels[(h - 1 - i) * w + x], tint, t);
                }
                for (int y = 0; y < h; y++)
                {
                    surface.Pixels[y * w + i] = PixelColor.Mix(surface.Pixels[y * w + i], tint, t);
                    surface.Pixels[y * w + (w - 1 - i)] = PixelColor.Mix(surface.Pixels[y * w + (w - 1 - i)], tint, t);
                }
            }
        }

        private void DrawGlyphPuzzleOverlay(AlienGlyphPuzzle glyph, float elapsed)
        {
            Dim(0, 0, surface.Width, surface.Height, 0.78f);

            int width = 384;
            int height = 192;
            int x = surface.Width / 2 - width / 2;
            int y = surface.Height / 2 - height / 2;
            Color32 violet = PixelColor.C(166, 98, 240);
            Color32 border = glyph.Solved ? Green : violet;
            surface.FillRect(x, y, width, height, PixelColor.C(7, 8, 14));
            surface.FrameRect(x, y, width, height, border);
            surface.FrameRect(x + 3, y + 3, width - 6, height - 6, PixelColor.C(48, 36, 72));

            PixelFont.DrawCentered(surface, glyph.Title, surface.Width / 2, y + height - 17, 1, Cyan);
            PixelFont.DrawCentered(surface, glyph.Status, surface.Width / 2, y + height - 33, 1,
                glyph.Solved ? Green : Yellow);

            int slotW = 68;
            int gap = 14;
            int total = AlienGlyphPuzzle.SlotCount * slotW + (AlienGlyphPuzzle.SlotCount - 1) * gap;
            int startX = surface.Width / 2 - total / 2;
            for (int i = 0; i < AlienGlyphPuzzle.SlotCount; i++)
            {
                int sx = startX + i * (slotW + gap);
                int sy = y + height - 116;
                bool selected = i == glyph.Cursor && !glyph.Solved;
                surface.FillRect(sx, sy, slotW, 60,
                    selected ? PixelColor.C(24, 20, 42) : PixelColor.C(12, 14, 22));
                surface.FrameRect(sx, sy, slotW, 60,
                    glyph.Solved ? Green : (selected ? Yellow : PixelColor.C(68, 56, 96)));

                string roman = i == 0 ? "I" : i == 1 ? "II" : i == 2 ? "III" : "IV";
                PixelFont.DrawCentered(surface, roman, sx + slotW / 2, sy + 47, 1, DimCyan);

                Color32 symbolColor = glyph.Solved ? Green : (i % 2 == 0 ? Cyan : violet);
                DrawGlyphIcon(sx + slotW / 2, sy + 28, glyph.Assignment[i], symbolColor);
                PixelFont.DrawCentered(surface, glyph.SymbolName(glyph.Assignment[i]), sx + slotW / 2, sy + 7, 1,
                    selected ? White : Cyan);
            }

            PixelFont.DrawCentered(surface, glyph.Clue(), surface.Width / 2, y + 48, 1,
                glyph.Solved ? Green : PixelColor.C(196, 166, 96));
            PixelFont.DrawCentered(surface, "IZQ/DER RANURA   ARRIBA/ABAJO SIMBOLO", surface.Width / 2, y + 30, 1, White);
            PixelFont.DrawCentered(surface, "E CONFIRMAR   ESC SALIR", surface.Width / 2, y + 16, 1, DimCyan);
        }

        private void DrawGlyphIcon(int cx, int cy, int glyphIndex, Color32 color)
        {
            int g = ((glyphIndex % 4) + 4) % 4;
            for (int dy = -8; dy <= 8; dy++)
            {
                for (int dx = -8; dx <= 8; dx++)
                {
                    bool draw = false;
                    if (g == 0) // PULSO (Triangle)
                        draw = (dy == -6 && Mathf.Abs(dx) <= 6) || (Mathf.Abs(Mathf.Abs(dx) - (6 - dy) * 0.5f) < 0.9f && dy >= -6 && dy <= 6);
                    else if (g == 1) // ORBITA (Circle + dot)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        draw = (d >= 5.2f && d <= 7.0f) || d <= 1.8f;
                    }
                    else if (g == 2) // ONDA (Double wave)
                    {
                        int w1 = Mathf.RoundToInt(Mathf.Sin(dx * 0.55f) * 2.4f) + 3;
                        int w2 = Mathf.RoundToInt(Mathf.Sin(dx * 0.55f) * 2.4f) - 3;
                        draw = Mathf.Abs(dy - w1) <= 1 || Mathf.Abs(dy - w2) <= 1;
                    }
                    else // NUCLEO (Star cross)
                    {
                        draw = (Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 7) || (Mathf.Abs(dy) <= 1 && Mathf.Abs(dx) <= 7)
                            || (Mathf.Abs(dx) == Mathf.Abs(dy) && Mathf.Abs(dx) <= 5);
                    }
                    if (draw) surface.Set(cx + dx, cy + dy, color);
                }
            }
        }

        private void DrawPauseOverlay(HudState state)
        {
            Dim(surface.Width / 2 - 120, surface.Height / 2 - 58, 240, 116, 0.82f);
            PixelFont.DrawCentered(surface, "PAUSA", surface.Width / 2, surface.Height / 2 + 34, 2, Cyan);
            PixelFont.DrawCentered(surface, "ESC CONTINUAR", surface.Width / 2, surface.Height / 2 + 12, 1, White);
            PixelFont.DrawCentered(surface, "F LINTERNA   E INTERACTUAR", surface.Width / 2, surface.Height / 2 - 6, 1, DimCyan);
            PixelFont.DrawCentered(surface, "WASD MOVER   RATON MIRAR", surface.Width / 2, surface.Height / 2 - 22, 1, DimCyan);
            if (!string.IsNullOrEmpty(state.PauseLineExtra))
                PixelFont.DrawCentered(surface, state.PauseLineExtra, surface.Width / 2, surface.Height / 2 - 40, 1, Yellow);
        }

        private void DrawCompletionOverlay(HudState state)
        {
            string title = string.IsNullOrEmpty(state.CompletionTitle)
                ? "NIVEL 1 COMPLETADO" : state.CompletionTitle;
            string subtitle = string.IsNullOrEmpty(state.CompletionSubtitle)
                ? "NO SOMOS LOS PRIMEROS" : state.CompletionSubtitle;
            string line1 = string.IsNullOrEmpty(state.CompletionLine1)
                ? "ACCESO A LA INSTALACION ABIERTO" : state.CompletionLine1;
            string line2 = string.IsNullOrEmpty(state.CompletionLine2)
                ? "R REINICIAR  /  NIVEL 2 PENDIENTE" : state.CompletionLine2;

            Dim(0, 0, surface.Width, surface.Height, 0.7f);
            PixelFont.DrawCentered(surface, title, surface.Width / 2, surface.Height / 2 + 30, 2, Cyan);
            PixelFont.DrawCentered(surface, subtitle, surface.Width / 2, surface.Height / 2 + 4, 1, White);
            PixelFont.DrawCentered(surface, line1, surface.Width / 2, surface.Height / 2 - 14, 1, Green);
            PixelFont.DrawCentered(surface, line2, surface.Width / 2, surface.Height / 2 - 32, 1, DimCyan);
        }

        private void DrawGameOverOverlay()
        {
            Dim(0, 0, surface.Width, surface.Height, 0.78f);
            PixelFont.DrawCentered(surface, "SENAL PERDIDA", surface.Width / 2, surface.Height / 2 + 24, 2, Red);
            PixelFont.DrawCentered(surface, "ALEX NO VOLVIO A EMITIR", surface.Width / 2, surface.Height / 2 - 2, 1, White);
            PixelFont.DrawCentered(surface, "R ÚLTIMO CHECKPOINT · M MENÚ", surface.Width / 2, surface.Height / 2 - 24, 1, DimCyan);
        }

        private void Dim(int x, int y, int width, int height, float amount)
        {
            int x1 = Mathf.Min(surface.Width, x + width);
            int y1 = Mathf.Min(surface.Height, y + height);
            for (int py = Mathf.Max(0, y); py < y1; py++)
            {
                int row = py * surface.Width;
                for (int px = Mathf.Max(0, x); px < x1; px++)
                    surface.Pixels[row + px] = PixelColor.Scale(surface.Pixels[row + px], 1f - amount);
            }
        }

        private static Color32 HealthColor(float health)
        {
            return health > 60f ? Green : health > 30f ? Yellow : Red;
        }

        private static Color32 BatteryColor(float battery)
        {
            return battery > 35f ? Cyan : battery > 12f ? Yellow : Red;
        }
    }
}
