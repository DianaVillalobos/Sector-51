using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Sector51.FPS
{
    [DisallowMultipleComponent]
    public sealed class MainMenuBootstrap : MonoBehaviour
    {
        private enum MenuState { Main, Options, Transition }

        private sealed class MenuButton
        {
            public string Id;
            public string Label;
            public RectInt Rect;
            public bool Enabled = true;
            public bool Visible = true;
        }

        private const string Level1Scene = "Level1_Desert";
        private const string MusicPref = "sector51.music";
        private const string VolumePref = "sector51.volume";

        private static readonly Color32 BgTop = PixelColor.C(7, 10, 18);
        private static readonly Color32 BgBottom = PixelColor.C(24, 16, 14);
        private static readonly Color32 Sand = PixelColor.C(41, 31, 24);
        private static readonly Color32 SandDark = PixelColor.C(22, 17, 14);
        private static readonly Color32 Cyan = PixelColor.C(112, 214, 206);
        private static readonly Color32 Amber = PixelColor.C(222, 172, 74);
        private static readonly Color32 Red = PixelColor.C(214, 72, 58);
        private static readonly Color32 White = PixelColor.C(214, 224, 220);
        private static readonly Color32 Dim = PixelColor.C(98, 112, 112);
        private static readonly Color32 Panel = PixelColor.C(8, 14, 18);

        private FrameBuffer surface;
        private RawImage image;
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private MenuState state = MenuState.Main;
        private readonly List<MenuButton> buttons = new List<MenuButton>();
        private readonly List<MenuButton> optionButtons = new List<MenuButton>();
        private int selected;
        private int optionSelected;
        private float elapsed;
        private float fade = 1f;
        private float fadeDir = -1f;
        private string pendingScene;
        private bool pendingQuit;
        private bool musicEnabled = true;
        private float volume = 0.8f;
        private string status = "SENAL EXTERNA DETECTADA";
        private float statusTimer = 4f;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            musicEnabled = PlayerPrefs.GetInt(MusicPref, 1) == 1;
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePref, 0.8f));
            AudioListener.volume = volume;
            surface = new FrameBuffer(480, 270);
            SetupDisplay();
            SetupAudio();
            BuildButtons();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            elapsed += dt;
            statusTimer = Mathf.Max(0f, statusTimer - dt);
            UpdateFade(dt);

            if (state != MenuState.Transition)
            {
                HandleInput();
            }
            Render();
            surface.Apply();
        }

        private void BuildButtons()
        {
            buttons.Clear();
            optionButtons.Clear();
            bool hasSave = Sector51SaveSystem.HasSave();
            int bw = 220; int bh = 24; int x = 130; int y = 126;
            int slot = 0;
            buttons.Add(new MenuButton { Id = "new", Label = "NUEVA PARTIDA", Rect = new RectInt(x, y - slot * 30, bw, bh) }); slot++;
            if (hasSave)
            { buttons.Add(new MenuButton { Id = "continue", Label = "CONTINUAR", Rect = new RectInt(x, y - slot * 30, bw, bh), Enabled = true }); slot++; }
#if UNITY_EDITOR
            buttons.Add(new MenuButton { Id = "cinematic_preview", Label = "VER CINEMÁTICA FINAL", Rect = new RectInt(x, y - slot * 30, bw, bh) }); slot++;
#endif
            buttons.Add(new MenuButton { Id = "options", Label = "OPCIONES", Rect = new RectInt(x, y - slot * 30, bw, bh) }); slot++;
            buttons.Add(new MenuButton { Id = "quit", Label = "SALIR", Rect = new RectInt(x, y - slot * 30, bw, bh) });
            selected = 0;
            EnsureSelection(buttons, ref selected);

            optionButtons.Add(new MenuButton { Id = "volume", Label = "VOLUMEN", Rect = new RectInt(110, 124, 260, 24) });
            optionButtons.Add(new MenuButton { Id = "music", Label = "MUSICA", Rect = new RectInt(110, 92, 260, 24) });
            optionButtons.Add(new MenuButton { Id = "back", Label = "VOLVER", Rect = new RectInt(150, 52, 180, 24) });
            optionSelected = 0;
        }

        private void SetupDisplay()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            GameObject canvasObject = new GameObject("Sector51_MenuScreen", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvas.pixelPerfect = true;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            GameObject imageObject = new GameObject("Frame", typeof(RectTransform), typeof(RawImage));
            imageObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            image = imageObject.GetComponent<RawImage>();
            image.texture = surface.Texture;
            image.raycastTarget = false;
        }

        private void SetupAudio()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = 0.22f;
            musicSource.clip = CreateAmbientClip();
            if (musicEnabled) musicSource.Play();
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.volume = 0.35f;
        }

        private void HandleInput()
        {
            if (Keyboard.current == null) return;
            if (state == MenuState.Options)
            {
                HandleOptionsInput();
                return;
            }

            var list = buttons;
            if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
                MoveSelection(list, ref selected, -1);
            if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
                MoveSelection(list, ref selected, 1);
            if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                ActivateButton(list[selected]);
            HandleMouse(list, ref selected);
        }

        private void HandleOptionsInput()
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            { state = MenuState.Main; PlaySfx(220f, 0.08f); return; }
            if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame)
                MoveSelection(optionButtons, ref optionSelected, -1);
            if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame)
                MoveSelection(optionButtons, ref optionSelected, 1);
            MenuButton b = optionButtons[optionSelected];
            if (b.Id == "volume")
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
                    SetVolume(volume - 0.1f);
                if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
                    SetVolume(volume + 0.1f);
            }
            if (b.Id == "music")
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame ||
                    Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame ||
                    Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                    ToggleMusic();
            }
            if (b.Id == "back" && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
            { state = MenuState.Main; PlaySfx(220f, 0.08f); }
            HandleMouse(optionButtons, ref optionSelected, true);
        }

        private void HandleMouse(List<MenuButton> list, ref int sel, bool options = false)
        {
            if (Mouse.current == null) return;
            Vector2 m = Mouse.current.position.ReadValue();
            float sx = surface.Width / (float)Screen.width;
            float sy = surface.Height / (float)Screen.height;
            int px = Mathf.RoundToInt(m.x * sx);
            int py = Mathf.RoundToInt(m.y * sy);
            for (int i = 0; i < list.Count; i++)
            {
                MenuButton b = list[i];
                if (!b.Visible) continue;
                if (px >= b.Rect.x && px < b.Rect.xMax && py >= b.Rect.y && py < b.Rect.yMax)
                {
                    if (b.Enabled) sel = i;
                    if (Mouse.current.leftButton.wasPressedThisFrame)
                    {
                        if (options) ActivateOptionByIndex(i);
                        else ActivateButton(b);
                    }
                }
            }
        }

        private void ActivateOptionByIndex(int index)
        {
            optionSelected = index;
            MenuButton b = optionButtons[index];
            if (b.Id == "music") ToggleMusic();
            else if (b.Id == "back") { state = MenuState.Main; PlaySfx(220f, 0.08f); }
            else if (b.Id == "volume") SetVolume(volume + 0.1f);
        }

        private void MoveSelection(List<MenuButton> list, ref int sel, int dir)
        {
            for (int i = 0; i < list.Count; i++)
            {
                sel = (sel + dir + list.Count) % list.Count;
                if (list[sel].Enabled) { PlaySfx(440f, 0.03f); return; }
            }
        }

        private static void EnsureSelection(List<MenuButton> list, ref int sel)
        {
            for (int i = 0; i < list.Count; i++) { if (list[i].Enabled) { sel = i; return; } }
        }

        private void ActivateButton(MenuButton b)
        {
            if (b == null || !b.Enabled || state == MenuState.Transition) return;
            PlaySfx(660f, 0.05f);
            switch (b.Id)
            {
                case "new":
                    Sector51SaveSystem.Clear();
                    BeginTransition(Level1Scene, false);
                    break;
                case "continue":
                    if (Sector51SaveSystem.QueueContinue())
                    {
                        string scene = Sector51SaveSystem.PendingLoad != null
                            ? Sector51SaveSystem.PendingLoad.sceneName
                            : Level1Scene;
                        if (string.IsNullOrEmpty(scene)) scene = Level1Scene;
                        BeginTransition(scene, false);
                    }
                    else { status = "NO HAY PROGRESO GUARDADO"; statusTimer = 3f; BuildButtons(); }
                    break;
#if UNITY_EDITOR
                case "cinematic_preview":
                    Sector51GameBoot.RequestFinalCinematicPreview();
                    BeginTransition(Sector51GameBoot.Level3Scene, false);
                    break;
#endif
                case "options":
                    state = MenuState.Options;
                    optionSelected = 0;
                    break;
                case "quit":
                    BeginTransition(null, true);
                    break;
            }
        }

        private void SetVolume(float v)
        {
            volume = Mathf.Clamp01(Mathf.Round(v * 10f) / 10f);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(VolumePref, volume);
            PlayerPrefs.Save();
            PlaySfx(520f, 0.03f);
        }

        private void ToggleMusic()
        {
            musicEnabled = !musicEnabled;
            PlayerPrefs.SetInt(MusicPref, musicEnabled ? 1 : 0);
            PlayerPrefs.Save();
            if (musicEnabled) { if (!musicSource.isPlaying) musicSource.Play(); }
            else musicSource.Pause();
            PlaySfx(520f, 0.03f);
        }

        private void BeginTransition(string scene, bool quit)
        {
            state = MenuState.Transition;
            pendingScene = scene;
            pendingQuit = quit;
            fadeDir = 1f;
        }

        private void UpdateFade(float dt)
        {
            fade = Mathf.Clamp01(fade + fadeDir * dt * 1.8f);
            if (state == MenuState.Transition && fade >= 1f && fadeDir > 0f)
            {
                if (pendingQuit)
                {
#if UNITY_EDITOR
                    EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    return;
                }
                if (!string.IsNullOrEmpty(pendingScene))
                    SceneManager.LoadScene(pendingScene);
            }
        }

        private void Render()
        {
            DrawBackground();
            DrawFacility();
            DrawTitle();
            if (state == MenuState.Options) DrawOptions();
            else DrawMainButtons();
            DrawFooter();
            DrawCrt();
            DrawFade();
        }

        private void DrawBackground()
        {
            for (int y = 0; y < surface.Height; y++)
            {
                float t = y / (float)surface.Height;
                Color32 c = PixelColor.Mix(BgBottom, BgTop, t);
                int row = y * surface.Width;
                for (int x = 0; x < surface.Width; x++) surface.Pixels[row + x] = c;
            }
            for (int i = 0; i < 140; i++)
            {
                int x = (i * 73 + 19) % surface.Width;
                int y = 150 + (i * 37 % 110);
                float tw = 0.4f + 0.6f * (0.5f + 0.5f * Mathf.Sin(elapsed * (0.8f + (i % 7) * 0.21f) + i));
                byte v = (byte)Mathf.Clamp(80 + tw * 140, 0, 255);
                surface.Set(x, y, PixelColor.C(v, v, (byte)Mathf.Min(255, v + 20)));
            }
            for (int y = 70; y < 120; y++)
            {
                float a = 1f - Mathf.Abs(y - 95) / 25f;
                for (int x = 0; x < surface.Width; x++)
                {
                    if (a <= 0) continue;
                    int idx = y * surface.Width + x;
                    surface.Pixels[idx] = PixelColor.Mix(surface.Pixels[idx], PixelColor.C(35, 26, 30), a * 0.18f);
                }
            }
        }

        private void DrawFacility()
        {
            for (int x = 0; x < surface.Width; x++)
            {
                int dune = 64 + (int)(Mathf.Sin(x * 0.03f) * 7 + Mathf.Sin(x * 0.008f + 1.2f) * 10);
                for (int y = 0; y < dune; y++)
                {
                    Color32 c = y > dune - 3 ? Sand : SandDark;
                    if (((x + y) % 9) == 0) c = PixelColor.Scale(c, 1.08f);
                    surface.Set(x, y, c);
                }
            }
            int baseY = 86;
            surface.FillRect(300, baseY, 150, 26, PixelColor.C(12, 16, 20));
            surface.FillRect(320, baseY + 10, 32, 34, PixelColor.C(16, 20, 24));
            surface.FillRect(364, baseY + 6, 44, 42, PixelColor.C(14, 18, 22));
            surface.FillRect(416, baseY + 14, 22, 28, PixelColor.C(18, 22, 26));
            for (int i = 0; i < 5; i++)
            {
                int ax = 312 + i * 28;
                int h = 22 + (i % 3) * 12;
                surface.FillRect(ax, baseY + 20, 2, h, PixelColor.C(48, 54, 58));
                bool blink = Mathf.Sin(elapsed * (1.4f + i * 0.37f) + i) > 0.65f;
                Color32 lc = blink ? Red : PixelColor.C(60, 30, 30);
                surface.FillRect(ax - 1, baseY + 20 + h, 4, 3, lc);
            }
            for (int i = 0; i < 18; i++)
            {
                int wx = 326 + (i % 9) * 12;
                int wy = baseY + 14 + (i / 9) * 10;
                bool on = Mathf.PerlinNoise(i * 0.3f, elapsed * 0.35f) > 0.52f;
                if (on) surface.FillRect(wx, wy, 3, 2, i % 5 == 0 ? Cyan : Amber);
            }
            for (int x = 0; x < surface.Width; x += 18)
            {
                surface.FillRect(x, 62, 2, 26, PixelColor.C(28, 30, 32));
                for (int y = 64; y < 86; y += 4) surface.Set(x + 1, y, PixelColor.C(45, 48, 50));
            }
            for (int x = 0; x < surface.Width; x++) surface.Set(x, 84, PixelColor.C(52, 56, 58));
            for (int band = 0; band < 3; band++)
            {
                int by = 72 + band * 10;
                float drift = Mathf.Sin(elapsed * 0.15f + band) * 18f;
                for (int x = 0; x < surface.Width; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.02f + drift * 0.01f, band * 0.7f + elapsed * 0.03f);
                    if (n < 0.58f) continue;
                    int idx = by * surface.Width + x;
                    surface.Pixels[idx] = PixelColor.Mix(surface.Pixels[idx], PixelColor.C(90, 96, 104), (n - 0.58f) * 0.22f);
                }
            }
        }

        private void DrawTitle()
        {
            PixelFont.DrawCentered(surface, "SECTOR 51", surface.Width / 2, 228, 3, Cyan);
            PixelFont.DrawCentered(surface, "SENAL PERDIDA", surface.Width / 2, 206, 2, Amber);
            PixelFont.DrawCentered(surface, "OPERACION CLASIFICADA // DESIERTO DE NEVADA", surface.Width / 2, 188, 1, Dim);
            if (Mathf.PerlinNoise(elapsed * 3f, 0.2f) > 0.72f)
            {
                int ly = 180 + (int)(Mathf.PerlinNoise(0.1f, elapsed * 7f) * 70);
                for (int x = 0; x < surface.Width; x++)
                {
                    Color32 c = surface.Get(x, ly);
                    surface.Set(x, ly, PixelColor.Mix(c, White, 0.12f));
                }
            }
        }

        private void DrawMainButtons()
        {
            PixelFont.DrawCentered(surface, "PANTALLA PRINCIPAL", surface.Width / 2, 162, 1, PixelColor.C(150, 120, 90));
            for (int i = 0; i < buttons.Count; i++) DrawButton(buttons[i], i == selected);
        }

        private void DrawOptions()
        {
            surface.FillRect(86, 34, 308, 136, PixelColor.C(6, 11, 15));
            surface.FrameRect(86, 34, 308, 136, PixelColor.C(60, 92, 90));
            PixelFont.DrawCentered(surface, "OPCIONES", surface.Width / 2, 150, 2, Cyan);
            for (int i = 0; i < optionButtons.Count; i++)
            {
                MenuButton b = optionButtons[i];
                string label = b.Label;
                if (b.Id == "volume") label = "VOLUMEN  < " + Mathf.RoundToInt(volume * 100f) + "% >";
                if (b.Id == "music") label = "MUSICA   < " + (musicEnabled ? "ON" : "OFF") + " >";
                bool sel = i == optionSelected;
                Color32 border = sel ? Amber : PixelColor.C(52, 76, 74);
                Color32 text = sel ? White : PixelColor.C(170, 184, 180);
                surface.FillRect(b.Rect.x, b.Rect.y, b.Rect.width, b.Rect.height, sel ? PixelColor.C(22, 30, 28) : Panel);
                surface.FrameRect(b.Rect.x, b.Rect.y, b.Rect.width, b.Rect.height, border);
                PixelFont.DrawCentered(surface, label, b.Rect.x + b.Rect.width / 2, b.Rect.y + 8, 1, text);
            }
            PixelFont.DrawCentered(surface, "FLECHAS/A-D AJUSTAR   ESC VOLVER", surface.Width / 2, 40, 1, Dim);
        }

        private void DrawButton(MenuButton b, bool selected)
        {
            Color32 border = !b.Enabled ? PixelColor.C(50, 50, 52) : selected ? Amber : PixelColor.C(58, 88, 86);
            Color32 fill = !b.Enabled ? PixelColor.C(10, 12, 14) : selected ? PixelColor.C(24, 34, 32) : Panel;
            Color32 text = !b.Enabled ? PixelColor.C(90, 95, 98) : selected ? White : PixelColor.C(176, 194, 188);
            surface.FillRect(b.Rect.x, b.Rect.y, b.Rect.width, b.Rect.height, fill);
            surface.FrameRect(b.Rect.x, b.Rect.y, b.Rect.width, b.Rect.height, border);
            if (selected && b.Enabled)
            {
                surface.FillRect(b.Rect.x + 4, b.Rect.y + 4, 4, b.Rect.height - 8, Amber);
                surface.FillRect(b.Rect.xMax - 8, b.Rect.y + 4, 4, b.Rect.height - 8, Amber);
            }
            string label = b.Label;
            if (b.Id == "continue" && !b.Enabled) label = "CONTINUAR - SIN DATOS";
            PixelFont.DrawCentered(surface, label, b.Rect.x + b.Rect.width / 2, b.Rect.y + 8, 1, text);
        }

        private void DrawFooter()
        {
            // Drawn in the free band between the first button (top y 142) and the
            // "PANTALLA PRINCIPAL" subtitle (y 162), so it never covers SALIR when CONTINUAR is shown.
            if (statusTimer > 0f && state != MenuState.Options)
                PixelFont.DrawCentered(surface, status, surface.Width / 2, 149, 1, PixelColor.C(160, 142, 120));
            PixelFont.DrawCentered(surface, "ENTER/E SELECCIONAR   FLECHAS NAVEGAR   RATON CLICK", surface.Width / 2, 8, 1, PixelColor.C(84, 96, 96));
        }

        private void DrawCrt()
        {
            for (int y = 0; y < surface.Height; y += 3)
            {
                int row = y * surface.Width;
                for (int x = 0; x < surface.Width; x++)
                    surface.Pixels[row + x] = PixelColor.Scale(surface.Pixels[row + x], 0.93f);
            }
            int seed = (int)(elapsed * 60f);
            for (int i = 0; i < 900; i++)
            {
                int x = PixelColor.Hash(i, seed, 11) % surface.Width;
                int y = PixelColor.Hash(i, seed, 29) % surface.Height;
                int idx = y * surface.Width + x;
                Color32 c = surface.Pixels[idx];
                byte n = (byte)(PixelColor.Hash(x, y, seed) % 28);
                surface.Pixels[idx] = PixelColor.C((byte)Mathf.Min(255, c.r + n), (byte)Mathf.Min(255, c.g + n), (byte)Mathf.Min(255, c.b + n), c.a);
            }
            for (int y = 0; y < surface.Height; y++)
            {
                for (int x = 0; x < surface.Width; x++)
                {
                    float dx = (x - surface.Width * 0.5f) / (surface.Width * 0.55f);
                    float dy = (y - surface.Height * 0.5f) / (surface.Height * 0.55f);
                    float v = Mathf.Clamp01(dx * dx + dy * dy);
                    if (v < 0.35f) continue;
                    int idx = y * surface.Width + x;
                    surface.Pixels[idx] = PixelColor.Scale(surface.Pixels[idx], 1f - (v - 0.35f) * 0.45f);
                }
            }
        }

        private void DrawFade()
        {
            if (fade <= 0f) return;
            for (int i = 0; i < surface.Pixels.Length; i++)
                surface.Pixels[i] = PixelColor.Mix(surface.Pixels[i], PixelColor.C(0, 0, 0), fade);
            if (state == MenuState.Transition && !pendingQuit)
                PixelFont.DrawCentered(surface, "CARGANDO...", surface.Width / 2, surface.Height / 2, 2, White);
        }

        private void PlaySfx(float freq, float dur)
        {
            if (sfxSource == null) return;
            int len = Mathf.Max(1, (int)(22050 * dur));
            AudioClip clip = AudioClip.Create("sfx", len, 1, 22050, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / 22050f;
                float env = 1f - i / (float)len;
                data[i] = Mathf.Sin(t * freq * Mathf.PI * 2f) * env * 0.2f;
            }
            clip.SetData(data, 0);
            sfxSource.PlayOneShot(clip);
        }

        private static AudioClip CreateAmbientClip()
        {
            int rate = 22050;
            int len = rate * 4;
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)rate;
                float drone = Mathf.Sin(t * 55f * Mathf.PI * 2f) * 0.08f + Mathf.Sin(t * 82.5f * Mathf.PI * 2f) * 0.04f;
                float noise = (Mathf.PerlinNoise(t * 0.7f, 0.3f) - 0.5f) * 0.05f;
                float pulse = (0.5f + 0.5f * Mathf.Sin(t * 0.35f * Mathf.PI * 2f)) * 0.03f;
                data[i] = drone + noise + pulse;
            }
            AudioClip clip = AudioClip.Create("menu_ambient", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Debug hooks for Play Mode validation.
        public string DebugMenuState()
        {
            return string.Format("state={0};selected={1};continue={2};music={3};volume={4:0.00};fade={5:0.00};pending={6}",
                state, selected, Sector51SaveSystem.HasSave(), musicEnabled, volume, fade, pendingScene ?? "-");
        }

        public void DebugActivate(string id)
        {
            for (int i = 0; i < buttons.Count; i++)
                if (buttons[i].Id == id) { selected = i; ActivateButton(buttons[i]); return; }
        }

        public void DebugSetOption(int index)
        {
            optionSelected = Mathf.Clamp(index, 0, optionButtons.Count - 1);
        }

        public void DebugOptionAdjust(int dir)
        {
            MenuButton b = optionButtons[optionSelected];
            if (b.Id == "volume") SetVolume(volume + dir * 0.1f);
            if (b.Id == "music") ToggleMusic();
            if (b.Id == "back") { state = MenuState.Main; }
        }
    }
}
