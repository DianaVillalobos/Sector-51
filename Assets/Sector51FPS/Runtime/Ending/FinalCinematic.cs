using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sector51.FPS
{
    public enum FinalCinematicPhase
    {
        Release,
        Reunion,
        Farewell,
        Arrival,
        Boarding,
        Departure,
        FinalScreen
    }

    /// <summary>
    /// Campaign-only closing sequence. It reuses the Level 3 frame buffer, raycast renderer and
    /// billboards, so it keeps the pseudo-3D pixel art look without adding any dependency.
    /// </summary>
    public sealed class FinalCinematic
    {
        private const float ReleaseEnd = 4.4f;
        private const float ReunionEnd = 8.0f;
        private const float FarewellEnd = 11.6f;
        private const float ArrivalStart = FarewellEnd;
        private const float ArrivalEnd = 15.8f;
        private const float BoardingEnd = 19.8f;
        private const float DepartureEnd = 24.6f;

        private static readonly Color32 Cyan = PixelColor.C(114, 216, 207);
        private static readonly Color32 DimCyan = PixelColor.C(45, 96, 96);
        private static readonly Color32 White = PixelColor.C(220, 232, 226);
        private static readonly Color32 Violet = PixelColor.C(166, 98, 240);
        private static readonly Color32 Amber = PixelColor.C(224, 178, 70);
        private static readonly Color32 Dark = PixelColor.C(3, 6, 10);

        private sealed class AlienActor
        {
            public Billboard Visual;
            public Vector2 Capsule;
            public Vector2 Gather;
            public Vector2 Board;
            public float EmergenceDelay;
            public float BoardingDelay;
            public int Variant;
        }

        private readonly FrameBuffer surface;
        private readonly RaycastingRenderer renderer;
        private readonly Flashlight darkLight;
        private readonly List<Billboard> billboards = new List<Billboard>();
        private readonly List<AlienActor> aliens = new List<AlienActor>();
        private readonly List<Billboard> capsules = new List<Billboard>();
        private readonly PixelTexture capsuleClosed;
        private readonly PixelTexture capsuleOpen;
        private readonly PixelTexture[] alienFrames;
        private readonly PixelTexture shipTexture;
        private readonly System.Action returnToMenu;
        private readonly RectInt menuRect = new RectInt(120, 103, 240, 25);
        private readonly RectInt quitRect = new RectInt(120, 69, 240, 25);

        private Billboard ship;
        private Vector2 cameraPosition;
        private float cameraAngle;
        private float cameraPitch;
        private float time;
        private float finalTime;
        private float fade;
        private int selected;
        private bool transition;
        private bool quitRequested;

        public FinalCinematicPhase Phase { get; private set; }
        public bool Completed { get; private set; }

        public FinalCinematic(FrameBuffer surface, RaycastingRenderer renderer,
            PixelTexture alienTexture, System.Action returnToMenu)
        {
            this.surface = surface;
            this.renderer = renderer;
            this.returnToMenu = returnToMenu;

            darkLight = new Flashlight();
            darkLight.ToggleForDebug(false);
            capsuleClosed = FinalCinematicPixelArt.Capsule(false);
            capsuleOpen = FinalCinematicPixelArt.Capsule(true);
            alienFrames = new PixelTexture[5];
            alienFrames[(int)FinalCinematicPixelArt.AlienPose.Idle] = FinalCinematicPixelArt.Alien(FinalCinematicPixelArt.AlienPose.Idle, 0);
            alienFrames[(int)FinalCinematicPixelArt.AlienPose.WalkA] = FinalCinematicPixelArt.Alien(FinalCinematicPixelArt.AlienPose.WalkA, 0);
            alienFrames[(int)FinalCinematicPixelArt.AlienPose.WalkB] = FinalCinematicPixelArt.Alien(FinalCinematicPixelArt.AlienPose.WalkB, 0);
            alienFrames[(int)FinalCinematicPixelArt.AlienPose.Wave] = FinalCinematicPixelArt.Alien(FinalCinematicPixelArt.AlienPose.Wave, 0);
            alienFrames[(int)FinalCinematicPixelArt.AlienPose.Board] = FinalCinematicPixelArt.Alien(FinalCinematicPixelArt.AlienPose.Board, 0);
            shipTexture = FinalCinematicPixelArt.Ship();

            BuildActors();
            Phase = FinalCinematicPhase.Release;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void BuildActors()
        {
            Vector2[] podPositions =
            {
                new Vector2(52.2f, 22.8f), new Vector2(54.2f, 23.4f),
                new Vector2(52.2f, 28.5f), new Vector2(54.2f, 28.0f)
            };
            Vector2[] gatherPositions =
            {
                new Vector2(51.6f, 24.1f), new Vector2(51.7f, 25.0f),
                new Vector2(51.7f, 26.0f), new Vector2(51.6f, 26.9f)
            };
            Vector2[] boardPositions =
            {
                new Vector2(61.3f, 24.8f), new Vector2(62.4f, 25.4f),
                new Vector2(62.4f, 26.6f), new Vector2(61.3f, 27.2f)
            };

            for (int i = 0; i < podPositions.Length; i++)
            {
                Billboard pod = new Billboard("final_capsule_" + i, podPositions[i], capsuleClosed,
                    1.28f, 0f, 0.30f, false);
                billboards.Add(pod);
                capsules.Add(pod);

                Billboard alien = new Billboard("final_alien_" + i, podPositions[i] + new Vector2(-0.6f, 0f),
                    alienFrames[(int)FinalCinematicPixelArt.AlienPose.Idle], 0.1f, -0.4f, 0.72f, false);
                alien.Visible = false;
                billboards.Add(alien);
                aliens.Add(new AlienActor
                {
                    Visual = alien,
                    Capsule = podPositions[i] + new Vector2(-0.6f, 0f),
                    Gather = gatherPositions[i],
                    Board = boardPositions[i],
                    EmergenceDelay = 0.75f + i * 0.42f,
                    BoardingDelay = i * 0.14f,
                    Variant = i
                });
            }

            ship = new Billboard("final_ship", new Vector2(67.5f, 26f), shipTexture,
                2.4f, 2.5f, 0.70f, false);
            ship.Visible = false;
            billboards.Add(ship);
        }

        public void Tick(float dt, bool readInput)
        {
            if (Completed) return;
            if (Phase == FinalCinematicPhase.FinalScreen)
            {
                TickFinalScreen(dt, readInput);
                return;
            }

            time += Mathf.Max(0f, dt);
            if (readInput && SkipPressed())
            {
                EnterFinalScreen();
                return;
            }

            Phase = PhaseForTime(time);
            if (Phase == FinalCinematicPhase.FinalScreen)
            {
                EnterFinalScreen();
                return;
            }
            UpdateScene();
        }

        private static bool SkipPressed()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;
            return kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame ||
                   kb.numpadEnterKey.wasPressedThisFrame;
        }

        private static FinalCinematicPhase PhaseForTime(float t)
        {
            if (t < ReleaseEnd) return FinalCinematicPhase.Release;
            if (t < ReunionEnd) return FinalCinematicPhase.Reunion;
            if (t < FarewellEnd) return FinalCinematicPhase.Farewell;
            if (t < ArrivalEnd) return FinalCinematicPhase.Arrival;
            if (t < BoardingEnd) return FinalCinematicPhase.Boarding;
            if (t < DepartureEnd) return FinalCinematicPhase.Departure;
            return FinalCinematicPhase.FinalScreen;
        }

        private void UpdateScene()
        {
            float t = time;
            cameraPosition = new Vector2(Mathf.Lerp(47.0f, 48.4f, Smooth(0f, ArrivalEnd, t)), 25.5f);
            cameraAngle = Mathf.Lerp(0f, 0.035f, Smooth(FarewellEnd, ArrivalEnd, t));
            cameraPitch = 0f;

            for (int i = 0; i < capsules.Count; i++)
            {
                Billboard pod = capsules[i];
                bool open = t >= 0.9f + i * 0.36f;
                pod.Texture = open ? capsuleOpen : capsuleClosed;
                pod.Emissive = open ? 0.16f : 0.36f + 0.08f * Mathf.Sin(t * 4f + i);
            }

            for (int i = 0; i < aliens.Count; i++)
            {
                AlienActor a = aliens[i];
                float emerge = Smooth(a.EmergenceDelay, a.EmergenceDelay + 1.5f, t);
                float gather = Smooth(ReleaseEnd - 0.6f, ReunionEnd, t);
                float board = Smooth(ArrivalEnd + a.BoardingDelay,
                    BoardingEnd - 0.95f + a.BoardingDelay, t);
                float wave = Phase == FinalCinematicPhase.Farewell
                    ? 0.5f + 0.5f * Mathf.Sin(t * 7f + i * 1.7f)
                    : 0f;

                Vector2 pos = Vector2.Lerp(a.Capsule, a.Gather, gather);
                bool moving = false;
                if (t >= ArrivalEnd)
                {
                    pos = Vector2.Lerp(a.Gather, a.Board, board);
                    moving = board > 0.01f && board < 0.99f;
                }
                else
                {
                    moving = gather > 0.01f && gather < 0.99f;
                }

                pos.y += Mathf.Sin(t * 2.4f + i) * 0.045f * emerge;
                a.Visual.Position = pos;
                a.Visual.Visible = emerge > 0.02f && t < BoardingEnd - 0.55f + a.BoardingDelay;
                a.Visual.Height = Mathf.Lerp(0.12f, 0.86f, emerge) * (1f + wave * 0.08f);
                a.Visual.VerticalOffset = Mathf.Lerp(-0.40f, 0f, emerge) + wave * 0.05f;
                a.Visual.Emissive = 0.38f + 0.18f * (0.5f + 0.5f * Mathf.Sin(t * 3f + i));

                FinalCinematicPixelArt.AlienPose pose = FinalCinematicPixelArt.AlienPose.Idle;
                if (Phase == FinalCinematicPhase.Farewell)
                    pose = FinalCinematicPixelArt.AlienPose.Wave;
                else if (moving)
                    pose = (Mathf.FloorToInt(t * 6f + i) % 2 == 0)
                        ? FinalCinematicPixelArt.AlienPose.WalkA
                        : FinalCinematicPixelArt.AlienPose.WalkB;
                else if (Phase == FinalCinematicPhase.Boarding && board > 0.7f)
                    pose = FinalCinematicPixelArt.AlienPose.Board;

                a.Visual.Texture = alienFrames[(int)pose];
            }

            if (t < ArrivalStart)
            {
                ship.Visible = false;
            }
            else if (t < BoardingEnd)
            {
                float descend = Smooth(ArrivalStart, ArrivalEnd, t);
                ship.Visible = true;
                ship.Position = new Vector2(Mathf.Lerp(67.5f, 63.2f, descend), 26f);
                ship.Height = Mathf.Lerp(2.4f, 4.7f, descend);
                ship.VerticalOffset = Mathf.Lerp(2.5f, 0.55f, descend);
                ship.Emissive = 0.55f + 0.20f * (0.5f + 0.5f * Mathf.Sin(t * 5f));
            }
            else
            {
                float d = Mathf.Clamp01((t - BoardingEnd) / (DepartureEnd - BoardingEnd));
                float acceleration = d * d * (1.35f - 0.35f * d);
                ship.Visible = d < 0.94f;
                ship.Position = new Vector2(Mathf.Lerp(63.2f, 67.1f, acceleration), 26f);
                ship.Height = Mathf.Lerp(4.7f, 3.2f, d);
                ship.VerticalOffset = Mathf.Lerp(0.55f, 4.6f, acceleration);
                ship.Emissive = 0.85f;
                cameraPitch = -0.04f - 0.16f * d;
                cameraPosition = new Vector2(Mathf.Lerp(48.4f, 47.8f, d), 25.5f);
            }
        }

        public void Render()
        {
            if (Completed) return;
            if (Phase == FinalCinematicPhase.FinalScreen)
            {
                DrawFinalScreen();
                return;
            }

            renderer.SurveillanceCones.Clear();
            renderer.Render(cameraPosition, cameraAngle, 0f, darkLight, billboards,
                Mathf.FloorToInt(time * 60f), cameraPitch);
            DrawLetterbox();
            DrawParticles();
            if (Phase == FinalCinematicPhase.Farewell) DrawThanks();
            DrawCaption();
            DrawFadeToFinal();
        }

        private void DrawLetterbox()
        {
            surface.FillRect(0, 0, surface.Width, 18, Dark);
            surface.FillRect(0, surface.Height - 18, surface.Width, 18, Dark);
            surface.FillRect(0, 18, surface.Width, 1, DimCyan);
            surface.FillRect(0, surface.Height - 19, surface.Width, 1, DimCyan);
            PixelFont.Draw(surface, "CINEMATIC // SECTOR 51", 8, surface.Height - 15, 1, DimCyan);
            PixelFont.Draw(surface, "ESPACIO O ENTER PARA SALTAR", 322, 6, 1, DimCyan);
        }

        private void DrawParticles()
        {
            int frame = Mathf.FloorToInt(time * 18f);
            bool shipPhase = time >= ArrivalStart;
            for (int i = 0; i < 34; i++)
            {
                int h = PixelColor.Hash(i, frame, shipPhase ? 727 : 419);
                int x = shipPhase ? 240 + h % 190 : 170 + h % 175;
                int y = shipPhase ? 90 + PixelColor.Hash(i, frame, 733) % 100
                                  : 66 + PixelColor.Hash(i, frame, 431) % 110;
                Color32 c = i % 3 == 0 ? Violet : Cyan;
                surface.Set(x, y, c);
                if (i % 5 == 0) surface.Set(x + 1, y, White);
            }
        }

        private void DrawThanks()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
            Color32 text = PixelColor.Mix(Cyan, White, pulse);
            surface.FillRect(89, 132, 302, 43, PixelColor.C(4, 10, 15));
            surface.FrameRect(89, 132, 302, 43, PixelColor.Mix(DimCyan, Cyan, pulse));
            surface.FrameRect(93, 136, 294, 35, PixelColor.C(28, 48, 54));
            PixelFont.DrawCentered(surface, "GRACIAS, ALEX", surface.Width / 2, 153, 3, text);
            PixelFont.DrawCentered(surface, "LA ESTRUCTURA TE DEVUELVE AL CIELO", surface.Width / 2, 137, 1, DimCyan);
        }

        private void DrawCaption()
        {
            string caption = CaptionForPhase(Phase);
            if (string.IsNullOrEmpty(caption)) return;
            int width = PixelFont.Measure(caption, 1) + 18;
            int x = surface.Width / 2 - width / 2;
            surface.FillRect(x, 24, width, 16, PixelColor.C(5, 11, 15));
            surface.FrameRect(x, 24, width, 16, DimCyan);
            PixelFont.DrawCentered(surface, caption, surface.Width / 2, 28, 1, White);
        }

        private static string CaptionForPhase(FinalCinematicPhase phase)
        {
            switch (phase)
            {
                case FinalCinematicPhase.Release: return "LIBERACION: LOS CAPTIVOS SALEN DE LAS CAPSULAS";
                case FinalCinematicPhase.Reunion: return "LOS ALIENS SE REUNEN FRENTE A ALEX";
                case FinalCinematicPhase.Farewell: return "ULTIMO SALUDO";
                case FinalCinematicPhase.Arrival: return "UNA NAVE DESCIENDE DEL CIELO";
                case FinalCinematicPhase.Boarding: return "ABORDAJE: LOS ALIENS SUBEN A LA NAVE";
                case FinalCinematicPhase.Departure: return "DESPEGUE: LA NAVE SE PIERDE EN LA SENAL";
                default: return null;
            }
        }

        private void DrawFadeToFinal()
        {
            if (Phase != FinalCinematicPhase.Departure) return;
            float amount = Smooth(DepartureEnd - 1.3f, DepartureEnd, time);
            if (amount <= 0f) return;
            Color32[] pixels = surface.Pixels;
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = PixelColor.Mix(pixels[i], Dark, amount);
        }

        private void EnterFinalScreen()
        {
            if (Phase == FinalCinematicPhase.FinalScreen) return;
            Phase = FinalCinematicPhase.FinalScreen;
            finalTime = 0f;
            fade = 1f;
            selected = 0;
            transition = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void TickFinalScreen(float dt, bool readInput)
        {
            finalTime += Mathf.Max(0f, dt);
            if (transition)
            {
                fade = Mathf.Clamp01(fade + dt * 1.8f);
                if (fade >= 1f)
                {
                    Completed = true;
                    if (quitRequested) QuitApplication();
                    else if (returnToMenu != null) returnToMenu();
                }
                return;
            }

            fade = Mathf.Clamp01(fade - dt * 1.5f);
            if (!readInput) return;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Select(0);
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Select(1);
                if (kb.mKey.wasPressedThisFrame) Activate(0);
                if (kb.qKey.wasPressedThisFrame) Activate(1);
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame ||
                    kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    Activate(selected);
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || Screen.width <= 0 || Screen.height <= 0) return;
            Vector2 m = mouse.position.ReadValue();
            int px = Mathf.RoundToInt(m.x * surface.Width / (float)Screen.width);
            int py = Mathf.RoundToInt(m.y * surface.Height / (float)Screen.height);
            Vector2Int point = new Vector2Int(px, py);
            if (menuRect.Contains(point))
            {
                selected = 0;
                if (mouse.leftButton.wasPressedThisFrame) Activate(0);
            }
            else if (quitRect.Contains(point))
            {
                selected = 1;
                if (mouse.leftButton.wasPressedThisFrame) Activate(1);
            }
        }

        private void Select(int index)
        {
            if (selected == index) return;
            selected = index;
        }

        private void Activate(int index)
        {
            if (transition) return;
            selected = index;
            quitRequested = index == 1;
            transition = true;
        }

        private void DrawFinalScreen()
        {
            DrawFinalBackground();
            PixelFont.DrawCentered(surface, "MISIÓN COMPLETADA", surface.Width / 2, 204, 3, Cyan);
            PixelFont.DrawCentered(surface, "GRACIAS POR JUGAR", surface.Width / 2, 180, 2, Amber);
            PixelFont.DrawCentered(surface, "CAMPAÑA FINALIZADA // SENAL RESTAURADA", surface.Width / 2, 160, 1, DimCyan);
            DrawFinalButton(menuRect, "VOLVER AL MENÚ PRINCIPAL", selected == 0);
            DrawFinalButton(quitRect, "SALIR DEL JUEGO", selected == 1);
            PixelFont.DrawCentered(surface, "FLECHAS ELEGIR   ENTER CONFIRMAR   M MENU   Q SALIR",
                surface.Width / 2, 36, 1, DimCyan);
            DrawFinalFade();
        }

        private void DrawFinalBackground()
        {
            for (int y = 0; y < surface.Height; y++)
            {
                float t = y / (float)surface.Height;
                Color32 c = PixelColor.Mix(PixelColor.C(22, 14, 20), PixelColor.C(5, 9, 18), t);
                int row = y * surface.Width;
                for (int x = 0; x < surface.Width; x++) surface.Pixels[row + x] = c;
            }

            int frame = Mathf.FloorToInt(finalTime * 20f);
            for (int i = 0; i < 120; i++)
            {
                int x = PixelColor.Hash(i, 17, 51) % surface.Width;
                int y = PixelColor.Hash(i, 29, 71) % 110 + 110;
                float pulse = 0.4f + 0.6f * (0.5f + 0.5f * Mathf.Sin(finalTime * (0.8f + i % 7 * 0.2f) + i));
                surface.Set(x, y, PixelColor.C((byte)(80 + pulse * 130), (byte)(110 + pulse * 120),
                    (byte)(140 + pulse * 100)));
            }

            PixelFont.DrawCentered(surface, "~   O   ~", surface.Width / 2, 140, 1, Violet);
            surface.FillRect(186, 131, 108, 3, PixelColor.C(48, 72, 82));
            surface.FillRect(210, 134, 60, 5, PixelColor.C(36, 52, 68));
            surface.FillRect(232, 139, 16, 6, Violet);
            surface.FillRect(frame % 97 + 191, 127, 2, 1, Cyan);
        }

        private void DrawFinalButton(RectInt rect, string label, bool isSelected)
        {
            Color32 border = isSelected ? Amber : DimCyan;
            Color32 fill = isSelected ? PixelColor.C(25, 34, 33) : PixelColor.C(7, 13, 17);
            Color32 text = isSelected ? White : PixelColor.C(168, 190, 184);
            surface.FillRect(rect.x, rect.y, rect.width, rect.height, fill);
            surface.FrameRect(rect.x, rect.y, rect.width, rect.height, border);
            if (isSelected)
            {
                surface.FillRect(rect.x + 4, rect.y + 4, 4, rect.height - 8, Amber);
                surface.FillRect(rect.xMax - 8, rect.y + 4, 4, rect.height - 8, Amber);
            }
            PixelFont.DrawCentered(surface, label, surface.Width / 2, rect.y + 8, 1, text);
        }

        private void DrawFinalFade()
        {
            if (fade <= 0f) return;
            Color32[] pixels = surface.Pixels;
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = PixelColor.Mix(pixels[i], Dark, fade);
            if (transition) PixelFont.DrawCentered(surface, "...", surface.Width / 2, 84, 2, White);
        }

        private static float Smooth(float start, float end, float t)
        {
            if (end <= start) return t >= end ? 1f : 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - start) / (end - start)));
        }

        public string DebugState()
        {
            int visibleAliens = 0;
            for (int i = 0; i < aliens.Count; i++) if (aliens[i].Visual.Visible) visibleAliens++;
            return string.Format(
                "phase={0};time={1:0.00};aliensVisible={2};shipVisible={3};selected={4};transition={5};complete={6}",
                Phase, time, visibleAliens, ship != null && ship.Visible, selected, transition, Completed);
        }

        public void DebugAdvance(float seconds)
        {
            float remaining = Mathf.Clamp(seconds, 0f, 60f);
            while (remaining > 0f && !Completed)
            {
                float step = Mathf.Min(0.05f, remaining);
                Tick(step, false);
                remaining -= step;
            }
        }

        public void DebugSkip()
        {
            EnterFinalScreen();
        }

        public void DebugSelectOption(int index)
        {
            selected = Mathf.Clamp(index, 0, 1);
        }

        public void DebugActivateSelected()
        {
            Activate(selected);
        }

        public static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
