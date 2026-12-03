using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sector51.FPS
{
    [DisallowMultipleComponent]
    public sealed class Level3Bootstrap : MonoBehaviour
    {
        public static Level3Bootstrap Instance { get; private set; }
        [SerializeField] private FpsTuningSettings tuning;

        private GridMap map;
        private LightField lightField;
        private PlayerVitals vitals;
        private Flashlight flashlight;
        private FirstPersonController player;
        private TextureLibrary textures;
        private FrameBuffer surface;
        private RaycastingRenderer renderer;
        private HudRenderer hud;
        private GameContext context;
        private InteractionSystem interaction;
        private Level1Audio audio;
        private Level3BuildResult built;
        private FinalCinematic cinematic;

        private readonly List<IInteractable> interactables = new List<IInteractable>();
        private readonly List<SecurityCamera> cameras = new List<SecurityCamera>();
        private readonly Dictionary<string, Billboard> visuals = new Dictionary<string, Billboard>();
        private readonly List<Billboard> guideBeacons = new List<Billboard>();
        private readonly List<DoorLampView> doorLamps = new List<DoorLampView>();

        private CablePuzzle telemetryPuzzle;
        private AccessKeypad vaultKeypad;
        private AlienGlyphPuzzle glyphPuzzle;
        private ButtonSequencePuzzle coreSequence;

        private EnemyBrain fastEnemy;
        private Billboard fastEnemyVisual;
        private MimicBrain mimicNorth;
        private Billboard mimicNorthVisual;
        private MimicBrain mimicSanctum;
        private Billboard mimicSanctumVisual;

        private int stage;
        private bool levelComplete;
        private float completionTimer;
        private bool telemetryPower;
        private bool bioHiddenOpen;
        private bool shortcutNorthOpen;
        private bool vaultShortcutOpen;
        private bool sanctumOpen;
        private bool pylonAlphaOn;
        private bool pylonBetaOn;
        private bool pylonGammaOn;
        private bool coreAwakened;
        private bool hiddenTrans1Read;
        private bool hiddenTrans2Read;
        private bool hiddenTrans3Read;
        private int stelaeMask;

        private float elapsed;
        private float messageTimer;
        private float controlsTimer = 8f;
        private string currentMessage;
        private bool paused;
        private float stalledTimer;
        private float hintTimer;
        private float hintCooldown = 12f;
        private int hintIndex;
        private string currentHint;
        private Vector2 lastHintPosition;

        private bool OverlayOpen =>
            (telemetryPuzzle != null && telemetryPuzzle.Open) ||
            (vaultKeypad != null && vaultKeypad.Open) ||
            (glyphPuzzle != null && glyphPuzzle.Open) ||
            (coreSequence != null && coreSequence.Open);

        private bool previewCinematicMode;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            FpsTuningSettings settings = tuning != null ? tuning : FpsTuningSettings.Load();
#if UNITY_EDITOR
            previewCinematicMode = Sector51GameBoot.ConsumeFinalCinematicPreviewRequest();
#endif

            built = ContactZoneFactory.Create();
            map = built.Map;
            lightField = new LightField(map, BuildActiveLights());
            vitals = new PlayerVitals();
            flashlight = new Flashlight();
            player = new FirstPersonController(built.PlayerSpawn, built.PlayerAngle, settings);
            lastHintPosition = built.PlayerSpawn;
            textures = new TextureLibrary(LevelTextureTheme.ContactZone);
            surface = new FrameBuffer(480, 270);
            renderer = new RaycastingRenderer(surface, map, textures, lightField, true);
            hud = new HudRenderer(surface);

            telemetryPuzzle = new CablePuzzle(new[] { 1, 4, 0, 3 },
                "REVISA EL TERMINAL DE TELEMETRIA", "R-2  A-5  AM-1  V-4");
            vaultKeypad = new AccessKeypad("vault_keypad", "BOVEDA DE RESONANCIA", "5137");
            glyphPuzzle = new AlienGlyphPuzzle("glyph_altar", "MATRIZ DE GLIFOS ALIENIGENAS", 2, 0, 3, 1);
            coreSequence = new ButtonSequencePuzzle("core_sequence", "SINCRONIZACION DEL NUCLEO", "BACBC");

            context = new GameContext
            {
                Map = map,
                Flashlight = flashlight,
                Vitals = vitals,
                SetMessage = SetMessage,
                PlayCue = cue => audio?.Play(cue)
            };

            BuildProps();
            BuildDoorLamps();
            BuildInteractables();
            BuildCameras();
            BuildEnemies();

            interaction = new InteractionSystem(interactables);
            audio = GetComponent<Level1Audio>();
            if (audio == null) audio = gameObject.AddComponent<Level1Audio>();
            audio.Initialise(settings.enableProceduralAudio);
            SetupDisplay();
            if (previewCinematicMode)
            {
                BeginFinalCinematicPreview();
            }
            else
            {
                TryRestoreCheckpoint();
                if (stage <= 0 && string.IsNullOrEmpty(currentMessage))
                    SetMessage("ZONA DE CONTACTO: INTERPRETA LOS SIMBOLOS Y ACTIVA LA ESTRUCTURA", 5.5f);
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Keyboard kb = Keyboard.current;
            bool dead = !vitals.IsAlive;

            if (dead)
            {
                Cursor.lockState = CursorLockMode.None;
                if (OverlayOpen) CloseAllOverlays();
                interaction.Clear();

                if (kb != null && kb.mKey.wasPressedThisFrame)
                {
                    ReturnToMainMenu();
                    return;
                }

                if (kb != null && kb.rKey.wasPressedThisFrame)
                {
                    Sector51GameBoot.RestartFromLastCheckpoint();
                    return;
                }

                RenderFrame();
                return;
            }

            if (cinematic != null && !cinematic.Completed)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                if (OverlayOpen) CloseAllOverlays();
                interaction.Clear();
                cinematic.Tick(dt, true);
                RenderFrame();
                return;
            }

            if (cinematic != null && cinematic.Completed)
            {
                return;
            }

            if (levelComplete)
            {
                Cursor.lockState = CursorLockMode.None;
                if (OverlayOpen) CloseAllOverlays();
                interaction.Clear();
                completionTimer = Mathf.Max(0f, completionTimer - dt);

                if (completionTimer <= 0f && kb != null && kb.mKey.wasPressedThisFrame)
                {
                    ReturnToMainMenu();
                    return;
                }

                if (completionTimer <= 0f && kb != null && kb.rKey.wasPressedThisFrame)
                {
                    Sector51SaveSystem.Clear();
                    SceneManager.LoadScene(Sector51GameBoot.Level1Scene);
                    return;
                }

                RenderFrame();
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (OverlayOpen) CloseAllOverlays();
                else
                {
                    paused = !paused;
                    if (paused) Cursor.lockState = CursorLockMode.None;
                }
            }

            if (paused && kb != null && kb.mKey.wasPressedThisFrame)
            {
                ReturnToMainMenu();
                return;
            }

            if (!paused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;

            if (OverlayOpen && !paused)
            {
                TickOverlay(dt);
                RenderFrame();
                return;
            }

            if (!paused && kb != null && kb.hKey.wasPressedThisFrame)
                ShowHint(true);

            Tick(dt, true);
        }

        private void Tick(float dt, bool readInput)
        {
            if (!paused && !levelComplete && vitals.IsAlive)
            {
                elapsed += dt;
                controlsTimer = Mathf.Max(0f, controlsTimer - dt);
                messageTimer = Mathf.Max(0f, messageTimer - dt);

                player.Tick(map, dt, readInput, context.Billboards);
                flashlight.Tick(dt, readInput);
                vitals.Tick(dt);
                interaction.Tick(player.Position, player.Angle, dt, readInput, context);
                UpdateDoorStages();

                for (int i = 0; i < cameras.Count; i++)
                {
                    cameras[i].Tick(dt, elapsed, player.Position, map);
                    if (cameras[i].DetectedThisFrame && messageTimer <= 0.05f)
                    {
                        SetMessage("CAMARA CONTACTO " + (i + 1).ToString("00") + ": INTRUSION DETECTADA", 2.6f);
                        audio.Play("alarm");
                    }
                }

                if (mimicNorth != null) mimicNorth.Tick(dt, player.Position, map, vitals);
                if (mimicSanctum != null && sanctumOpen) mimicSanctum.Tick(dt, player.Position, map, vitals);
                if (fastEnemy != null && sanctumOpen) fastEnemy.Tick(dt, player.Position, map, vitals);

                UpdateHints(dt);
                UpdateVisuals();
            }
            else
            {
                UpdateVisuals();
            }

            RenderFrame();
        }

        private void RenderFrame()
        {
            if (cinematic != null && !cinematic.Completed)
            {
                cinematic.Render();
                surface.Apply();
                return;
            }

            UpdateSurveillanceCones();
            renderer.Render(player.Position, player.Angle, player.ViewBob, flashlight, context.Billboards, Time.frameCount, player.VerticalLook);
            hud.Draw(BuildHudState());
            surface.Apply();
        }

        private void UpdateSurveillanceCones()
        {
            renderer.SurveillanceCones.Clear();
            for (int i = 0; i < cameras.Count; i++)
            {
                SecurityCamera c = cameras[i];
                renderer.SurveillanceCones.Add(new SurveillanceCone
                {
                    Position = c.Position,
                    Angle = c.CurrentAngle,
                    HalfAngle = c.HalfFieldOfView,
                    Range = c.Range,
                    Alert = c.Alert
                });
            }
        }

        private void BuildProps()
        {
            for (int i = 0; i < built.Props.Count; i++)
            {
                ContactProp d = built.Props[i];
                PixelTexture tex = GetPropTexture(d);
                if (tex == null) continue;
                bool blocks = d.Blocks || d.Kind == ContactPropKind.Generator || d.Kind == ContactPropKind.Stela
                    || d.Kind == ContactPropKind.Resonator || d.Kind == ContactPropKind.CentralStructure;
                Billboard b = new Billboard(d.Id, d.Position, tex, d.Height, d.VerticalOffset, d.Emissive, blocks);
                context.Billboards.Add(b);
                visuals[d.Id] = b;
                if (d.Kind == ContactPropKind.GuideBeacon) guideBeacons.Add(b);
            }
        }

        private PixelTexture GetPropTexture(ContactProp d)
        {
            switch (d.Kind)
            {
                case ContactPropKind.Terminal: return textures.Terminal;
                case ContactPropKind.Document: return textures.Document;
                case ContactPropKind.Battery: return textures.Battery;
                case ContactPropKind.Crate: return textures.Crate;
                case ContactPropKind.Barrel: return textures.Barrel;
                case ContactPropKind.Desk: return textures.Desk;
                case ContactPropKind.Sign: return !string.IsNullOrEmpty(d.Label)
                    ? DesertPixelArt.LabelSign(d.Label, d.SubLabel, AccentColor(d.Accent))
                    : textures.Sign;
                case ContactPropKind.AccessPanel: return textures.AccessPanel;
                case ContactPropKind.Generator: return textures.Generator;
                case ContactPropKind.CableBox: return textures.CableBox;
                case ContactPropKind.DoorLamp: return textures.DoorLampRed;
                case ContactPropKind.AlarmBeacon: return textures.AlarmBeacon;
                case ContactPropKind.SecurityCamera: return textures.SecurityCamera;
                case ContactPropKind.GuideBeacon: return textures.GuideBeacon;
                case ContactPropKind.GroundArrow: return textures.PaintedArrow;
                case ContactPropKind.CrackedFloor: return textures.CrackedFloor;
                case ContactPropKind.Sandbags: return textures.Sandbags;
                case ContactPropKind.Stela: return textures.Stelae[Mathf.Abs(d.Variant) % textures.Stelae.Length];
                case ContactPropKind.Resonator: return textures.ResonatorIdle;
                case ContactPropKind.CentralStructure: return textures.CentralCoreIdle;
                case ContactPropKind.CrystalSample: return textures.CrystalSample;
                case ContactPropKind.Rubble: return textures.Rubble;
                default: return null;
            }
        }

        private static Color32 AccentColor(int accent)
        {
            switch (accent)
            {
                case 1: return PixelColor.C(214, 75, 58);
                case 2: return PixelColor.C(166, 98, 240);
                case 3: return PixelColor.C(96, 210, 142);
                default: return PixelColor.C(219, 179, 58);
            }
        }

        private void BuildDoorLamps()
        {
            AddDoorLamp("lamp_entry", Level3Layout.EntryDoorX, Level3Layout.EntryDoorY, new Vector2(8.6f, 26.2f));
            AddDoorLamp("lamp_bio", Level3Layout.BioDoorX, Level3Layout.BioDoorY, new Vector2(15.4f, 29.6f));
            AddDoorLamp("lamp_bio_hidden", Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY, new Vector2(14.4f, 39.6f));
            AddDoorLamp("lamp_shortcut_n", Level3Layout.ShortcutNorthDoorX, Level3Layout.ShortcutNorthDoorY, new Vector2(30.4f, 34.6f));
            AddDoorLamp("lamp_telemetry", Level3Layout.TelemetryDoorX, Level3Layout.TelemetryDoorY, new Vector2(15.4f, 20.6f));
            AddDoorLamp("lamp_vault", Level3Layout.VaultDoorX, Level3Layout.VaultDoorY, new Vector2(25.5f, 11.4f));
            AddDoorLamp("lamp_vault_shortcut", Level3Layout.VaultShortcutDoorX, Level3Layout.VaultShortcutDoorY, new Vector2(30.4f, 12.6f));
            AddDoorLamp("lamp_sanctum", Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY, new Vector2(40.5f, 24.2f));
        }

        private void AddDoorLamp(string id, int x, int y, Vector2 pos)
        {
            if (visuals.ContainsKey(id)) { doorLamps.Add(new DoorLampView(visuals[id], x, y)); return; }
            Billboard lamp = new Billboard(id, pos, textures.DoorLampRed, 0.18f, 0.05f, 0.24f);
            context.Billboards.Add(lamp);
            visuals[id] = lamp;
            doorLamps.Add(new DoorLampView(lamp, x, y));
        }

        private void BuildCameras()
        {
            for (int i = 0; i < built.Cameras.Count; i++)
            {
                CameraDefinition def = built.Cameras[i];
                Billboard v = new Billboard(def.Id + "_v", def.Position, textures.SecurityCamera, 0.36f, 0.72f, 0.12f);
                context.Billboards.Add(v);
                visuals[def.Id] = v;
                cameras.Add(new SecurityCamera(def, v));
            }
        }

        private void BuildEnemies()
        {
            Vector2 fastSpawn = new Vector2(64.0f, 34.5f);
            fastEnemyVisual = new Billboard("contact_fast", fastSpawn, textures.Enemy, 0.9f, 0f, 0.10f);
            context.Billboards.Add(fastEnemyVisual);
            fastEnemyPatrol = new[]
            {
                new Vector2(64.0f, 34.5f), new Vector2(45.5f, 34.5f),
                new Vector2(45.5f, 17.5f), new Vector2(64.0f, 17.5f)
            };
            fastEnemy = new EnemyBrain("contact_fast", fastSpawn, fastEnemyVisual, fastEnemyPatrol, SetMessage, 8.5f, 1.45f, 3.25f, 1.0f, 16f, 0.95f, "CONTACTO: CRIATURA RAPIDA");

            Vector2 mimic1Spawn = new Vector2(33.5f, 38.5f);
            mimicNorthVisual = new Billboard("mimic_north", mimic1Spawn, textures.MimicDisguised, 0.70f, 0f, 0.14f);
            context.Billboards.Add(mimicNorthVisual);
            mimicNorth = new MimicBrain("mimic_north", mimic1Spawn, mimicNorthVisual, new[]
            {
                new Vector2(33.5f, 38.5f), new Vector2(28.5f, 40.5f), new Vector2(32.0f, 43.0f)
            }, textures.MimicDisguised, textures.MimicRevealed, SetMessage, cue => audio?.Play(cue), 4.0f, 9.5f, 2.05f, 1.05f, 18f, 1.2f);

            Vector2 mimic2Spawn = new Vector2(65.0f, 26.0f);
            mimicSanctumVisual = new Billboard("mimic_sanctum", mimic2Spawn, textures.MimicDisguised, 0.70f, 0f, 0.14f);
            context.Billboards.Add(mimicSanctumVisual);
            mimicSanctum = new MimicBrain("mimic_sanctum", mimic2Spawn, mimicSanctumVisual, new[]
            {
                new Vector2(65.0f, 26.0f), new Vector2(58.0f, 35.0f), new Vector2(58.0f, 17.0f)
            }, textures.MimicDisguised, textures.MimicRevealed, SetMessage, cue => audio?.Play(cue), 4.2f, 10.5f, 2.25f, 1.05f, 20f, 1.15f);
        }

        private void BuildInteractables()
        {
            // Doors
            interactables.Add(new QuestDoorInteractable("door_entry", Level3Layout.EntryDoorX, Level3Layout.EntryDoorY,
                () => 99, 0, "PUERTA BLOQUEADA", c => true, c => "PUERTA BLOQUEADA"));
            interactables.Add(new QuestDoorInteractable("door_bio", Level3Layout.BioDoorX, Level3Layout.BioDoorY,
                () => 99, 0, "PUERTA BLOQUEADA", c => true, c => "PUERTA BLOQUEADA"));
            interactables.Add(new QuestDoorInteractable("door_bio_hidden", Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY,
                () => 99, 0, "COMPUERTA SELLADA", c => bioHiddenOpen, c => "ACTIVA LA TERMINAL DEL LAB DE BIO-CONTENCION"));
            interactables.Add(new QuestDoorInteractable("door_shortcut_n", Level3Layout.ShortcutNorthDoorX, Level3Layout.ShortcutNorthDoorY,
                () => 99, 0, "BLOQUEADA DESDE EL OTRO LADO",
                c => shortcutNorthOpen || player.Position.y > 34f,
                c => "SE ABRE DESDE LA CAMARA DEL MONOLITO NORTE",
                () => { shortcutNorthOpen = true; }));
            interactables.Add(new QuestDoorInteractable("door_telemetry", Level3Layout.TelemetryDoorX, Level3Layout.TelemetryDoorY,
                () => 99, 0, "PUERTA BLOQUEADA", c => true, c => "PUERTA BLOQUEADA"));
            interactables.Add(new QuestDoorInteractable("door_vault", Level3Layout.VaultDoorX, Level3Layout.VaultDoorY,
                () => 99, 0, "BOVEDA SELLADA",
                c => telemetryPower && vaultKeypad.Solved,
                c => !telemetryPower ? "RESTAURA LA ENERGIA DE TELEMETRIA" : "INTRODUCE LA CLAVE EN EL PANEL DE LA BOVEDA"));
            interactables.Add(new QuestDoorInteractable("door_vault_shortcut", Level3Layout.VaultShortcutDoorX, Level3Layout.VaultShortcutDoorY,
                () => 99, 0, "BLOQUEADA DESDE EL OTRO LADO",
                c => vaultShortcutOpen || player.Position.y < 13f,
                c => "SOLO PUEDE ABRIRSE DESDE EL INTERIOR DE LA BOVEDA",
                () => { vaultShortcutOpen = true; }));
            interactables.Add(new QuestDoorInteractable("door_sanctum", Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY,
                () => 99, 0, "SANTUARIO SELLADO",
                c => sanctumOpen,
                c => "ALINEA LOS CUATRO GLIFOS EN EL ALTAR DE EXCAVACION"));

            // Zone 0 & 1: Arrival & Hub
            AddQuest("radio_entry", "E LEER TRANSMISION", null, "", c => true, c => {
                SetMessage("TRANSMISION: EL ELEVADOR COLAPSO. RESPONDE LA ESTRUCTURA CENTRAL.", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_entry", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("BITACORA VANCE: ARQUITECTURA NO HUMANA BAJO EL SUBNIVEL 51.", 4.5f); audio.Play("radio"); }, false);
            AddQuest("sign_entry", "E LEER SENAL", null, "", c => true, c => SetMessage("ZONA DE CONTACTO / NIVEL -3", 3f), false);
            AddQuest("terminal_hub", "E LEER TERMINAL", null, "", c => true, c => {
                SetMessage("EXCAVACION: TUNEL CENTRAL DERRUMBADO. EXPLORA ALAS NORTE Y SUR.", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_hub", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("NOTA: 4 ESTELAS TRADUCEN LA MATRIZ. LA BOVEDA GUARDA EL NUCLEO.", 5f); audio.Play("radio"); }, false);
            AddQuest("rubble_hub", "E EXAMINAR DERRUMBE", null, "", c => true, c => {
                SetMessage("PASO DERRUMBADO: USA LAS ALAS NORTE O SUR PARA RODEAR.", 4f); }, false);
            AddQuest("rubble_deep", "E EXAMINAR DERRUMBE", null, "", c => true, c => {
                SetMessage("OTRO LADO DEL DERRUMBE. LA MATRIZ CENTRAL ESTA AL ESTE.", 4f); }, false);

            // Zone 2: North Wing
            AddQuest("terminal_bio", "E LEER TERMINAL", null, "", c => true, c => {
                bool first = !bioHiddenOpen;
                bioHiddenOpen = true;
                map.SetDoorOpen(Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY, true);
                SetMessage(first
                    ? "CLAVE BOVEDA PARTE A: 51__  // COMPUERTA OCULTA NORTE ABIERTA."
                    : "CLAVE BOVEDA PARTE A: 51__  // REVISA EL RECINTO OCULTO.", 5.5f);
                audio.Play(first ? "power" : "radio");
            }, false);
            AddQuest("crystal_sample", "E EXAMINAR MUESTRA", null, "", c => true, c => {
                SetMessage("OBJETO NARRATIVO: CRISTAL QUE VIBRA A 51 HZ AL ACERCARSE.", 4.5f); audio.Play("pickup"); }, false);
            AddQuest("doc_bio", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("INFORME BIO: ALGUNOS TERMINALES SON ORGANISMOS IMITADORES.", 5f); audio.Play("radio"); }, false);
            AddQuest("hidden_trans_1", "E TRANSMISION OCULTA", null, "", c => true, c => {
                hiddenTrans1Read = true;
                SetMessage("SENAL OCULTA 01: NO ES UNA MAQUINA... ES UN FARO DE CONTACTO.", 5.5f); audio.Play("radio"); }, false);
            AddQuest("stela_1", "E LEER ESTELA I", null, "", c => true, c => {
                stelaeMask |= 1;
                SetMessage("ESTELA I: EL PRIMER SIMBOLO DE LA MATRIZ ES ONDA (~).", 5f); audio.Play("radio"); }, false);
            AddQuest("stela_2", "E LEER ESTELA II", null, "", c => true, c => {
                stelaeMask |= 2;
                SetMessage("ESTELA II: EL SEGUNDO SIMBOLO DE LA MATRIZ ES PULSO (TRIANGULO).", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_stela_north", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("REGISTRO: PUERTA SUR DE ESTA CAMARA CONECTA CON EXCAVACION PROFUNDA.", 4.5f); }, false);
            AddQuest("sign_shortcut_n", "E LEER SENAL", null, "", c => true, c => SetMessage("ATAJO A EXCAVACION PROFUNDA", 3f), false);

            // Zone 3: South Wing (Telemetry + Vault)
            AddQuest("terminal_telemetry", "E LEER TERMINAL", null, "", c => true, c => {
                SetMessage("TELEMETRIA: CONEXION R-2  A-5  AM-1  V-4 PARA ACTIVAR ENERGIA.", 5.5f); audio.Play("radio"); }, false);
            AddQuest("cablebox_telemetry", "E USAR CAJA DE CABLES", null, "", c => true, c => {
                if (telemetryPuzzle.Solved) { SetMessage("CIRCUITO DE TELEMETRIA ACTIVO", 3f); return; }
                telemetryPuzzle.Begin(); SetMessage("CONECTA LOS CABLES DE TELEMETRIA", 3f); audio.Play("puzzle"); }, false);
            AddQuest("generator_telemetry", "E ACTIVAR GENERADOR", "E GENERADOR INACTIVO", "COMPLETA PRIMERO LA CAJA DE CABLES",
                c => telemetryPuzzle.Solved, c => { EnableTelemetryPower(); }, false);
            AddQuest("doc_vault_clue_b", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("CLAVE BOVEDA PARTE B: TERMINACION __37 (COMBINAR CON PARTE A).", 5.5f); audio.Play("radio"); }, false);
            AddQuest("hidden_trans_2", "E TRANSMISION OCULTA", null, "", c => true, c => {
                hiddenTrans2Read = true;
                SetMessage("SENAL OCULTA 02: '...ALEX... SOY YO... ABRE LA PUERTA...' (ECO IMITADOR)", 5.5f); audio.Play("alarm"); }, false);
            AddQuest("sign_vault", "E LEER SENAL", null, "", c => true, c => SetMessage("BOVEDA DE RESONANCIA / CLAVE 4 DIGITOS", 3f), false);
            AddQuest("access_vault", "E USAR PANEL BOVEDA", "E PANEL SIN ENERGIA", "RESTAURA LA ENERGIA DE TELEMETRIA",
                c => telemetryPower, c => {
                    if (vaultKeypad.Solved) { SetMessage("BOVEDA DESBLOQUEADA", 3f); return; }
                    vaultKeypad.Begin(); SetMessage("INTRODUCE LA CLAVE DE LA BOVEDA", 3f); audio.Play("puzzle"); }, false);
            AddQuest("resonance_core", "E RECOGER NUCLEO", null, "", c => true, c => {
                context.HasResonanceCore = true;
                Advance(Level3Layout.StageVaultCore);
                SetMessage("NUCLEO DE RESONANCIA ADQUIRIDO. DIRIGETE AL ALTAR CENTRAL.", 5f); audio.Play("pickup"); });
            AddQuest("doc_vance_diary", "E DIARIO DR. VANCE", null, "", c => true, c => {
                SetMessage("DIARIO VANCE: LA ESTRUCTURA NO ATACA, SOLO RESPONDE A QUIEN LA ACTIVA.", 5.5f); audio.Play("radio"); }, false);
            AddQuest("stela_3", "E LEER ESTELA III", null, "", c => true, c => {
                stelaeMask |= 4;
                SetMessage("ESTELA III: EL TERCER SIMBOLO DE LA MATRIZ ES NUCLEO (*).", 5f); audio.Play("radio"); }, false);

            // Zone 4: Deep Excavation, Hidden Fissure, South Shrine, Glyph Altar
            AddQuest("hidden_trans_3", "E TRANSMISION OCULTA", null, "", c => true, c => {
                hiddenTrans3Read = true;
                SetMessage("SENAL OCULTA 03: LA CRIATURA RAPIDA RONDA EL SANTUARIO. NO TE DETENGAS.", 5.5f); audio.Play("radio"); }, false);
            AddQuest("stela_4", "E LEER ESTELA IV", null, "", c => true, c => {
                stelaeMask |= 8;
                SetMessage("ESTELA IV: EL CUARTO SIMBOLO DE LA MATRIZ ES ORBITA (CIRCULO).", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_stela_south", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("NOTA: I-ONDA  II-PULSO  III-NUCLEO  IV-ORBITA EN EL ALTAR.", 5.5f); audio.Play("radio"); }, false);
            AddQuest("sign_sanctum", "E LEER SENAL", null, "", c => true, c => SetMessage("SANTUARIO CENTRAL / MATRIZ DE GLIFOS", 3f), false);
            AddQuest("glyph_altar", "E USAR ALTAR DE GLIFOS", "E FALTA NUCLEO DE RESONANCIA", "OBTEN EL NUCLEO DE RESONANCIA EN LA BOVEDA SUR",
                c => stage >= Level3Layout.StageVaultCore || context.HasResonanceCore, c => {
                    if (glyphPuzzle.Solved) { SetMessage("SANTUARIO DESBLOQUEADO", 3f); return; }
                    glyphPuzzle.Begin(); SetMessage("ALINEA LOS CUATRO GLIFOS DE LAS ESTELAS", 3.5f); audio.Play("puzzle"); }, false);

            // Zone 5: Central Chamber (Pylons + Final Structure Core)
            AddQuest("terminal_sanctum", "E LEER TERMINAL", null, "", c => true, c => {
                SetMessage("ORDEN DE PILONES: ALFA (NORTE) -> BETA (SUROESTE) -> GAMMA (SURESTE).", 5.5f); audio.Play("radio"); }, false);
            AddQuest("doc_final_sequence", "E NOTA FINAL VANCE", null, "", c => true, c => {
                SetMessage("SECUENCIA DEL NUCLEO CENTRAL: B - A - C - B - C.", 5.5f); audio.Play("radio"); }, false);
            AddQuest("pylon_alpha", "E ACTIVAR PILON ALFA", null, "", c => true, c => {
                if (pylonAlphaOn) { SetMessage("PILON ALFA YA ACTIVO", 2.5f); return; }
                pylonAlphaOn = true;
                if (visuals.TryGetValue("pylon_alpha", out Billboard b)) b.Texture = textures.ResonatorActive;
                SetMessage("PILON ALFA ACTIVO. SIGUIENTE: BETA (SUROESTE).", 4.5f); audio.Play("power"); }, false);
            AddQuest("pylon_beta", "E ACTIVAR PILON BETA", "E PILON BETA EN ESPERA", "ACTIVA PRIMERO EL PILON ALFA (NORTE)",
                c => pylonAlphaOn, c => {
                    if (pylonBetaOn) { SetMessage("PILON BETA YA ACTIVO", 2.5f); return; }
                    pylonBetaOn = true;
                    if (visuals.TryGetValue("pylon_beta", out Billboard b)) b.Texture = textures.ResonatorActive;
                    SetMessage("PILON BETA ACTIVO. SIGUIENTE: GAMMA (SURESTE).", 4.5f); audio.Play("power"); }, false);
            AddQuest("pylon_gamma", "E ACTIVAR PILON GAMMA", "E PILON GAMMA EN ESPERA", "ACTIVA PRIMERO ALFA Y BETA",
                c => pylonAlphaOn && pylonBetaOn, c => {
                    if (pylonGammaOn) { SetMessage("PILON GAMMA YA ACTIVO", 2.5f); return; }
                    pylonGammaOn = true;
                    if (visuals.TryGetValue("pylon_gamma", out Billboard b)) b.Texture = textures.ResonatorActive;
                    Advance(Level3Layout.StagePylonsReady);
                    SetMessage("TRES PILONES SINCRONIZADOS. ACTIVA EL NUCLEO CENTRAL.", 5f); audio.Play("power"); }, false);
            AddQuest("central_core", "E ACTIVAR ESTRUCTURA", "E NUCLEO EN ESPERA", "SINCRONIZA ANTES LOS 3 PILONES (ALFA, BETA, GAMMA)",
                c => pylonAlphaOn && pylonBetaOn && pylonGammaOn, c => {
                    if (coreSequence.Solved) { ActivateCentralStructure(); return; }
                    coreSequence.Begin(); SetMessage("INTRODUCE LA SECUENCIA FINAL DEL NUCLEO (B-A-C-B-C)", 4f); audio.Play("puzzle"); }, false);

            AddBattery("battery_entry", 35f);
            AddBattery("battery_bio", 35f);
            AddBattery("battery_hidden_1", 40f);
            AddBattery("battery_telemetry", 35f);
            AddBattery("battery_vault", 40f);
            AddBattery("battery_fissure", 35f);
            AddBattery("battery_sanctum_n", 40f);
            AddBattery("battery_sanctum_s", 40f);

            AddQuest("crate_entry", "E REVISAR CAJA", null, "", c => true, c => SetMessage("CAJA DE EXPEDICION VACIA.", 2.5f), false);
            AddQuest("crate_hidden_1", "E REVISAR CAJA", null, "", c => true, c => SetMessage("EQUIPO DE RADIO CORROIDO.", 2.5f), false);
            AddQuest("crate_vault", "E REVISAR CAJA", null, "", c => true, c => SetMessage("CONTENEDOR DE AISLAMIENTO.", 2.5f), false);
            AddQuest("barrel_sanctum", "E REVISAR BIDON", null, "", c => true, c => SetMessage("BIDON DE REFRIGERANTE VACIO.", 2.5f), false);
            AddQuest("sandbags_hub", "E REVISAR SACOS", null, "", c => true, c => SetMessage("BARRICADA IMPROVISADA ANTE EL DERRUMBE.", 2.5f), false);
            AddQuest("sandbags_sanctum", "E REVISAR SACOS", null, "", c => true, c => SetMessage("POSICION DEFENSIVA ABANDONADA.", 2.5f), false);
        }

        private void AddBattery(string id, float amount)
        {
            AddQuest(id, "E RECOGER BATERIA", null, "", c => true, c => {
                context.Flashlight.AddBattery(amount);
                SetMessage("BATERIA +" + Mathf.RoundToInt(amount), 2.5f);
                audio.Play("pickup");
            });
        }

        private void AddQuest(string visualId, string prompt, string lockedPrompt, string lockedMessage,
            System.Func<GameContext, bool> canInteract, System.Action<GameContext> onInteract, bool consumeOnUse = true)
        {
            visuals.TryGetValue(visualId, out Billboard visual);
            Vector2 position = visual != null ? visual.Position : Vector2.zero;
            interactables.Add(new QuestInteractable(visualId, position, prompt, lockedPrompt, lockedMessage, canInteract, onInteract, visual, consumeOnUse));
        }

        private void CloseAllOverlays()
        {
            if (telemetryPuzzle.Open) telemetryPuzzle.Close();
            if (vaultKeypad.Open) vaultKeypad.Close();
            if (glyphPuzzle.Open) glyphPuzzle.Close();
            if (coreSequence.Open) coreSequence.Close();
        }

        private void TickOverlay(float dt)
        {
            Keyboard kb = Keyboard.current;
            if (telemetryPuzzle.Open)
            {
                telemetryPuzzle.Tick(dt);
                if (!telemetryPuzzle.Open || kb == null) return;
                if (kb.upArrowKey.wasPressedThisFrame) telemetryPuzzle.MoveCursor(-1);
                if (kb.downArrowKey.wasPressedThisFrame) telemetryPuzzle.MoveCursor(1);
                if (kb.leftArrowKey.wasPressedThisFrame) telemetryPuzzle.ShiftSocket(-1);
                if (kb.rightArrowKey.wasPressedThisFrame) telemetryPuzzle.ShiftSocket(1);
                if (kb.eKey.wasPressedThisFrame)
                {
                    bool solved = telemetryPuzzle.Confirm();
                    audio.Play(solved ? "power" : "error");
                    if (solved) SetMessage("CABLEADO COMPLETADO. ACTIVA EL GENERADOR DE TELEMETRIA.", 4f);
                }
                return;
            }

            if (vaultKeypad.Open)
            {
                if (kb == null) return;
                for (int d = 0; d <= 9; d++)
                {
                    Key digitKey = (Key)((int)Key.Digit0 + d);
                    Key numKey = (Key)((int)Key.Numpad0 + d);
                    if (kb[digitKey].wasPressedThisFrame || kb[numKey].wasPressedThisFrame)
                    {
                        vaultKeypad.TypeDigit((char)('0' + d));
                        audio.Play("radio");
                    }
                }
                if (kb.backspaceKey.wasPressedThisFrame) vaultKeypad.Backspace();
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                {
                    bool ok = vaultKeypad.Confirm();
                    audio.Play(ok ? "power" : "error");
                    if (ok)
                    {
                        map.SetDoorOpen(Level3Layout.VaultDoorX, Level3Layout.VaultDoorY, true);
                        SetMessage("BOVEDA DESBLOQUEADA. RECOGE EL NUCLEO DE RESONANCIA.", 4.5f);
                        SaveCheckpoint();
                    }
                }
                return;
            }

            if (glyphPuzzle.Open)
            {
                glyphPuzzle.Tick(dt);
                if (glyphPuzzle.ConsumeJustSolved()) ApplyGlyphsSolved();
                if (!glyphPuzzle.Open || kb == null) return;
                if (kb.leftArrowKey.wasPressedThisFrame) glyphPuzzle.MoveCursor(-1);
                if (kb.rightArrowKey.wasPressedThisFrame) glyphPuzzle.MoveCursor(1);
                if (kb.upArrowKey.wasPressedThisFrame) glyphPuzzle.CycleSymbol(1);
                if (kb.downArrowKey.wasPressedThisFrame) glyphPuzzle.CycleSymbol(-1);
                if (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    bool ok = glyphPuzzle.Confirm();
                    audio.Play(ok ? "power" : "error");
                    if (ok) ApplyGlyphsSolved();
                }
                return;
            }

            if (coreSequence.Open)
            {
                if (kb == null) return;
                if (kb.leftArrowKey.wasPressedThisFrame) coreSequence.MoveCursor(-1);
                if (kb.rightArrowKey.wasPressedThisFrame) coreSequence.MoveCursor(1);
                if (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
                {
                    coreSequence.Press();
                    if (coreSequence.Solved)
                    {
                        ActivateCentralStructure();
                    }
                    else
                    {
                        audio.Play(coreSequence.EnteredCount == 0 ? "error" : "radio");
                    }
                }
            }
        }

        private void EnableTelemetryPower()
        {
            if (telemetryPower) { SetMessage("ENERGIA DE TELEMETRIA YA ACTIVA", 3f); return; }
            telemetryPower = true;
            if (visuals.TryGetValue("generator_telemetry", out Billboard g)) g.Texture = textures.GeneratorLit;
            RebuildLights();
            Advance(Level3Layout.StageTelemetryPower); // Checkpoint 1
            SetMessage("TELEMETRIA ACTIVA (CHECKPOINT 1). BOVEDA LISTA PARA CLAVE.", 4.5f);
            audio.Play("power");
        }

        private void ApplyGlyphsSolved()
        {
            if (sanctumOpen) return;
            sanctumOpen = true;
            map.SetDoorOpen(Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY, true);
            Advance(Level3Layout.StageSanctumOpen); // Checkpoint 2
            SetMessage("SELLO DESBLOQUEADO (CHECKPOINT 2). LA ESTRUCTURA TE ESPERA.", 5f);
            audio.Play("power");
        }

        private void ActivateCentralStructure()
        {
            if (coreAwakened) return;
            coreAwakened = true;
            context.PowerOn = true;
            if (visuals.TryGetValue("central_structure", out Billboard cs))
            {
                cs.Texture = textures.CentralCoreActive;
                cs.Emissive = 0.65f;
            }
            RebuildLights();
            CompleteLevel();
        }

        private void RebuildLights()
        {
            renderer.RebuildLights(BuildActiveLights());
        }

        private List<LightSource> BuildActiveLights()
        {
            List<LightSource> active = new List<LightSource>();
            for (int i = 0; i < built.Lights.Count; i++)
            {
                LightSource s = built.Lights[i];
                bool on = true;
                if (s.RequiresPower) on = coreAwakened;
                else if (s.RequiresAuxPower) on = telemetryPower;
                if (on) active.Add(s);
            }
            return active;
        }

        private void UpdateDoorStages()
        {
            if (bioHiddenOpen && !map.Get(Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY).Open)
                map.SetDoorOpen(Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY, true);
            if (sanctumOpen && !map.Get(Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY).Open)
                map.SetDoorOpen(Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY, true);
            if (shortcutNorthOpen && !map.Get(Level3Layout.ShortcutNorthDoorX, Level3Layout.ShortcutNorthDoorY).Open)
                map.SetDoorOpen(Level3Layout.ShortcutNorthDoorX, Level3Layout.ShortcutNorthDoorY, true);
            if (vaultShortcutOpen && !map.Get(Level3Layout.VaultShortcutDoorX, Level3Layout.VaultShortcutDoorY).Open)
                map.SetDoorOpen(Level3Layout.VaultShortcutDoorX, Level3Layout.VaultShortcutDoorY, true);
        }

        private void UpdateVisuals()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 3f);
            for (int i = 0; i < guideBeacons.Count; i++)
            {
                Billboard b = guideBeacons[i];
                if (b != null) b.Emissive = 0.18f + (0.5f + 0.5f * Mathf.Sin(elapsed * 2.4f + i * 1.3f)) * 0.26f;
            }
            for (int i = 0; i < doorLamps.Count; i++)
            {
                DoorLampView l = doorLamps[i];
                if (l.Visual == null) continue;
                bool open = map.Get(l.X, l.Y).Open;
                l.Visual.Texture = open ? textures.DoorLampGreen : textures.DoorLampRed;
                l.Visual.Emissive = open ? 0.5f : 0.24f;
            }
            if (visuals.TryGetValue("generator_telemetry", out Billboard gt))
                gt.Emissive = telemetryPower ? 0.4f + pulse * 0.2f : 0.08f;
            if (visuals.TryGetValue("pylon_alpha", out Billboard pa))
                pa.Emissive = pylonAlphaOn ? 0.45f + pulse * 0.25f : 0.20f;
            if (visuals.TryGetValue("pylon_beta", out Billboard pb))
                pb.Emissive = pylonBetaOn ? 0.45f + pulse * 0.25f : 0.20f;
            if (visuals.TryGetValue("pylon_gamma", out Billboard pg))
                pg.Emissive = pylonGammaOn ? 0.45f + pulse * 0.25f : 0.20f;
            if (visuals.TryGetValue("central_structure", out Billboard cs))
                cs.Emissive = coreAwakened ? 0.55f + pulse * 0.30f : 0.24f + pulse * 0.10f;
        }

        private void UpdateHints(float dt)
        {
            if (levelComplete || !vitals.IsAlive || OverlayOpen) return;
            if (Vector2.Distance(player.Position, lastHintPosition) > 0.35f)
            {
                lastHintPosition = player.Position;
                stalledTimer = 0f;
            }
            else
            {
                stalledTimer += dt;
            }
            hintTimer = Mathf.Max(0f, hintTimer - dt);
            hintCooldown = Mathf.Max(0f, hintCooldown - dt);
            if (stalledTimer >= 22f && hintCooldown <= 0f) ShowHint(false);
        }

        private void ShowHint(bool manual)
        {
            List<string> hints = BuildHints();
            if (hints.Count == 0) return;
            currentHint = hints[hintIndex % hints.Count];
            hintIndex++;
            hintTimer = 9f;
            hintCooldown = manual ? 14f : 22f;
            stalledTimer = 0f;
        }

        private List<string> BuildHints()
        {
            List<string> h = new List<string>();
            if (!telemetryPower)
            {
                h.Add("EL TUNEL CENTRAL ESTA DERRUMBADO. EXPLORA LAS ALAS NORTE Y SUR.");
                h.Add("EN EL ALA SUR, REPARA EL CABLEADO Y ACTIVA EL GENERADOR DE TELEMETRIA.");
            }
            else if (stage < Level3Layout.StageVaultCore)
            {
                h.Add("COMBINA LA CLAVE DEL TERMINAL NORTE (51) Y TELEMETRIA (37) EN LA BOVEDA.");
                h.Add("RECOGE EL NUCLEO DE RESONANCIA DENTRO DE LA BOVEDA SUR.");
            }
            else if (!sanctumOpen)
            {
                h.Add("LEE LAS 4 ESTELAS EN LAS ALAS NORTE Y SUR PARA TRADUCIR LA MATRIZ.");
                h.Add("USA EL ALTAR JUNTO AL SANTUARIO CENTRAL: ONDA, PULSO, NUCLEO, ORBITA.");
            }
            else if (!pylonGammaOn)
            {
                h.Add("ACTIVA LOS TRES PILONES DE LA CAMARA EN ORDEN: ALFA, BETA Y GAMMA.");
                h.Add("EVITA AL IMITADOR Y A LA CRIATURA RAPIDA USANDO LAS COLUMNAS.");
            }
            else
            {
                h.Add("INTRODUCE LA SECUENCIA FINAL EN EL NUCLEO CENTRAL: B - A - C - B - C.");
            }
            return h;
        }

        private void ResetHints() { stalledTimer = 0f; hintTimer = 0f; hintCooldown = 8f; hintIndex = 0; currentHint = null; }

        private void Advance(int next)
        {
            if (next > stage)
            {
                stage = next;
                ResetHints();
                SaveCheckpoint();
            }
        }

        private void CompleteLevel()
        {
            if (levelComplete) return;
            levelComplete = true;
            stage = Level3Layout.StageComplete;
            Sector51SaveSystem.Clear();
            audio.Play("complete");
            BeginFinalCinematic();
        }

        private void BeginFinalCinematic()
        {
            if (cinematic != null) return;
            if (OverlayOpen) CloseAllOverlays();
            interaction.Clear();
            paused = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            cinematic = new FinalCinematic(surface, renderer, textures.Alien, ReturnToMainMenu);
        }

        private void BeginFinalCinematicPreview()
        {
            if (cinematic != null) return;
            previewCinematicMode = true;
            levelComplete = true;
            stage = Level3Layout.StageComplete;
            completionTimer = 0f;
            paused = false;
            currentMessage = null;
            currentHint = null;
            if (OverlayOpen) CloseAllOverlays();
            interaction.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            cinematic = new FinalCinematic(surface, renderer, textures.Alien, Sector51GameBoot.ReturnToMainMenu);
        }

        private void ReturnToMainMenu()
        {
            if (!levelComplete && vitals.IsAlive)
                SaveCheckpoint();
            Sector51GameBoot.ReturnToMainMenu();
        }

        private void SaveCheckpoint()
        {
            if (previewCinematicMode) return;
            if (levelComplete) return;
            Sector51SaveData data = new Sector51SaveData
            {
                sceneName = SceneManager.GetActiveScene().name,
                stage = stage,
                playerX = player.Position.x,
                playerY = player.Position.y,
                playerAngle = player.Angle * Mathf.Rad2Deg,
                hasPerimeterKeycard = context.HasPerimeterKeycard,
                hasMainKeycard = context.HasKeycard,
                hasLabKeycard = context.HasLabKeycard,
                labAuxPower = true,
                labMainPower = true,
                hasResonanceCore = context.HasResonanceCore || stage >= Level3Layout.StageVaultCore,
                contactTelemetryPower = telemetryPower,
                contactVaultOpen = vaultKeypad.Solved,
                contactGlyphsSolved = glyphPuzzle.Solved,
                contactPylonAlpha = pylonAlphaOn,
                contactPylonBeta = pylonBetaOn,
                contactPylonGamma = pylonGammaOn,
                contactCoreSolved = coreSequence.Solved,
                contactHiddenTrans1 = hiddenTrans1Read,
                contactHiddenTrans2 = hiddenTrans2Read,
                contactHiddenTrans3 = hiddenTrans3Read,
                contactStelaeFoundMask = stelaeMask,
                contactBioHiddenOpen = bioHiddenOpen,
                contactShortcutNorthOpen = shortcutNorthOpen,
                contactVaultShortcutOpen = vaultShortcutOpen,
                battery = flashlight.Battery,
                health = vitals.Health,
                flashlightEnabled = flashlight.Enabled
            };
            Sector51SaveSystem.Save(data);
        }

        private void TryRestoreCheckpoint()
        {
            Sector51SaveData data = Sector51SaveSystem.ConsumePendingLoad(SceneManager.GetActiveScene().name);
            if (data == null) return;

            stage = Mathf.Clamp(data.stage, 0, Level3Layout.StageComplete);
            context.HasPerimeterKeycard = data.hasPerimeterKeycard;
            context.HasKeycard = data.hasMainKeycard;
            context.HasLabKeycard = data.hasLabKeycard;
            context.HasResonanceCore = data.hasResonanceCore || stage >= Level3Layout.StageVaultCore;

            telemetryPower = data.contactTelemetryPower || stage >= Level3Layout.StageTelemetryPower;
            if (telemetryPower)
            {
                telemetryPuzzle.RestoreSolved();
                if (visuals.TryGetValue("generator_telemetry", out Billboard gt)) gt.Texture = textures.GeneratorLit;
            }
            if (data.contactVaultOpen || stage >= Level3Layout.StageVaultCore)
            {
                vaultKeypad.RestoreSolved();
                map.SetDoorOpen(Level3Layout.VaultDoorX, Level3Layout.VaultDoorY, true);
            }
            if (context.HasResonanceCore)
            {
                ConsumeVisual("resonance_core");
            }

            bioHiddenOpen = data.contactBioHiddenOpen;
            if (bioHiddenOpen)
                map.SetDoorOpen(Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY, true);

            vaultShortcutOpen = data.contactVaultShortcutOpen;
            if (vaultShortcutOpen)
                map.SetDoorOpen(Level3Layout.VaultShortcutDoorX, Level3Layout.VaultShortcutDoorY, true);

            bool sanctumRestored = data.contactGlyphsSolved || stage >= Level3Layout.StageSanctumOpen;
            if (sanctumRestored)
            {
                glyphPuzzle.RestoreSolved();
                sanctumOpen = true;
                map.SetDoorOpen(Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY, true);
                map.SetDoorOpen(Level3Layout.EntryDoorX, Level3Layout.EntryDoorY, true);
            }

            shortcutNorthOpen = data.contactShortcutNorthOpen || sanctumRestored;
            if (shortcutNorthOpen)
                map.SetDoorOpen(Level3Layout.ShortcutNorthDoorX, Level3Layout.ShortcutNorthDoorY, true);
            pylonAlphaOn = data.contactPylonAlpha || stage >= Level3Layout.StagePylonsReady;
            pylonBetaOn = data.contactPylonBeta || stage >= Level3Layout.StagePylonsReady;
            pylonGammaOn = data.contactPylonGamma || stage >= Level3Layout.StagePylonsReady;
            if (pylonAlphaOn && visuals.TryGetValue("pylon_alpha", out Billboard pa)) pa.Texture = textures.ResonatorActive;
            if (pylonBetaOn && visuals.TryGetValue("pylon_beta", out Billboard pb)) pb.Texture = textures.ResonatorActive;
            if (pylonGammaOn && visuals.TryGetValue("pylon_gamma", out Billboard pg)) pg.Texture = textures.ResonatorActive;

            hiddenTrans1Read = data.contactHiddenTrans1;
            hiddenTrans2Read = data.contactHiddenTrans2;
            hiddenTrans3Read = data.contactHiddenTrans3;
            stelaeMask = data.contactStelaeFoundMask;

            RebuildLights();
            vitals.SetHealthForDebug(data.health > 0f ? data.health : PlayerVitals.MaxHealth);
            flashlight.SetBatteryForDebug(Mathf.Clamp(data.battery, 0f, Flashlight.MaxBattery));
            flashlight.ToggleForDebug(data.flashlightEnabled && flashlight.Battery > 0f);

            Vector2 pos = new Vector2(data.playerX, data.playerY);
            if (pos.sqrMagnitude < 0.01f || !player.CanStand(pos, map, context.Billboards))
                pos = CheckpointPosition(stage);
            // Never resume next to an active enemy (e.g. a save made with M mid-chase):
            // fall back to the stage's designed checkpoint position instead.
            if (IsUnsafeRespawn(pos))
                pos = SafeCheckpointPosition(stage);
            player.Teleport(pos, data.playerAngle * Mathf.Deg2Rad);
            lastHintPosition = player.Position;
            levelComplete = stage >= Level3Layout.StageComplete;

            if (stage == 0)
            {
                // Persist entry handoff so MainMenu -> Continue resumes Level 3 immediately.
                SaveCheckpoint();
                SetMessage("ZONA DE CONTACTO: SENAL PROFUNDA DETECTADA", 5f);
            }
            else
            {
                SetMessage("PUNTO DE CONTROL RECUPERADO", 4f);
            }
        }

        private const float SafeRespawnRadius = 9f; // above every enemy's detection/reveal range
        private Vector2[] fastEnemyPatrol;

        private bool IsUnsafeRespawn(Vector2 pos)
        {
            // Same activation rules as Tick(): the north mimic is always active, the rest after the sanctum opens.
            if (mimicNorth != null && Vector2.Distance(pos, mimicNorth.Position) < SafeRespawnRadius) return true;
            if (!sanctumOpen) return false;
            if (mimicSanctum != null && Vector2.Distance(pos, mimicSanctum.Position) < SafeRespawnRadius) return true;
            if (fastEnemy != null && Vector2.Distance(pos, fastEnemy.Position) < SafeRespawnRadius) return true;
            if (fastEnemyPatrol != null)
                foreach (Vector2 p in fastEnemyPatrol)
                    if (Vector2.Distance(pos, p) < SafeRespawnRadius) return true;
            return false;
        }

        // Walks back through the designed checkpoint positions (position only; stage and
        // progress flags are untouched) until one is clear of every active enemy.
        private Vector2 SafeCheckpointPosition(int s)
        {
            for (int st = s; st >= 0; st--)
            {
                Vector2 candidate = CheckpointPosition(st);
                if (!IsUnsafeRespawn(candidate)) return candidate;
            }
            return built.PlayerSpawn;
        }

        private void ConsumeVisual(string id)
        {
            if (visuals.TryGetValue(id, out Billboard v) && v != null) v.Visible = false;
        }

        private Vector2 CheckpointPosition(int s)
        {
            if (s >= Level3Layout.StageSanctumOpen) return new Vector2(38.0f, 25.5f);
            if (s >= Level3Layout.StageTelemetryPower) return new Vector2(20.0f, 12.0f);
            return built.PlayerSpawn;
        }

        private void SetMessage(string text, float duration) { currentMessage = text; messageTimer = duration; }

        private string GetObjective()
        {
            if (levelComplete) return "CONTACTO ESTABLECIDO";
            if (!telemetryPower) return "OBJETIVO: RESTAURAR TELEMETRIA Y EXPLORAR ALAS";
            if (stage < Level3Layout.StageVaultCore) return "OBJETIVO: ABRIR LA BOVEDA Y OBTENER EL NUCLEO";
            if (!sanctumOpen) return "OBJETIVO: INTERPRETAR LAS ESTELAS Y ABRIR EL SANTUARIO";
            if (!pylonGammaOn) return "OBJETIVO: SINCRONIZAR PILONES ALFA, BETA Y GAMMA";
            return "OBJETIVO: ACTIVAR LA GRAN ESTRUCTURA CENTRAL";
        }

        private HudState BuildHudState()
        {
            bool cameraAlert = false;
            for (int i = 0; i < cameras.Count; i++) cameraAlert |= cameras[i].Alert;
            bool enemyAlert = (fastEnemy != null && fastEnemy.IsAlert && sanctumOpen)
                || (mimicNorth != null && mimicNorth.IsAlert)
                || (mimicSanctum != null && mimicSanctum.IsAlert && sanctumOpen);

            return new HudState
            {
                Health = vitals.Health,
                Battery = flashlight.Battery,
                FlashlightOn = flashlight.Enabled,
                InteractPrompt = (levelComplete || !vitals.IsAlive) ? null : interaction.Prompt,
                Objective = GetObjective(),
                Message = currentMessage,
                MessageTimer = messageTimer,
                Hint = currentHint,
                HintTimer = hintTimer,
                EnemyAlert = enemyAlert,
                SecurityAlert = cameraAlert,
                Paused = paused,
                Alive = vitals.IsAlive,
                Elapsed = elapsed,
                ControlsTimer = controlsTimer,
                DamageFlash = vitals.DamageFlash,
                Completed = levelComplete,
                Puzzle = telemetryPuzzle != null && telemetryPuzzle.Open ? telemetryPuzzle : null,
                Keypad = vaultKeypad != null && vaultKeypad.Open ? vaultKeypad : null,
                GlyphPuzzle = glyphPuzzle != null && glyphPuzzle.Open ? glyphPuzzle : null,
                Sequence = coreSequence != null && coreSequence.Open ? coreSequence : null,
                IntroTitle = "ZONA DE CONTACTO",
                IntroSubtitle = "INTERPRETA LOS SIMBOLOS Y ACTIVA LA ESTRUCTURA",
                CompletionTitle = "SECTOR 51: SENAL PERDIDA",
                CompletionSubtitle = "MISION CUMPLIDA",
                CompletionLine1 = "LA ESTRUCTURA HA RESPONDIDO. CONTACTO ESTABLECIDO.",
                CompletionLine2 = completionTimer > 0f
                    ? "PROCESANDO SENAL..."
                    : "M MENU PRINCIPAL  /  R JUGAR DESDE NIVEL 1",
                PauseLineExtra = "M VOLVER AL MENU PRINCIPAL"
            };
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

            Transform existing = transform.Find("Sector51_Screen");
            if (existing != null) Destroy(existing.gameObject);

            GameObject canvasObject = new GameObject("Sector51_Screen", typeof(RectTransform),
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
            RawImage image = imageObject.GetComponent<RawImage>();
            image.texture = surface.Texture;
            image.color = Color.white;
            image.raycastTarget = false;
        }

        private sealed class DoorLampView
        {
            public readonly Billboard Visual;
            public readonly int X;
            public readonly int Y;
            public DoorLampView(Billboard v, int x, int y) { Visual = v; X = x; Y = y; }
        }

        public string GetDebugSnapshot()
        {
            int alerts = 0;
            for (int i = 0; i < cameras.Count; i++) if (cameras[i].Alert) alerts++;
            return string.Format(
                "pos={0:0.00},{1:0.00};angle={2:0.0};hp={3:0.0};battery={4:0.0};flash={5};stage={6};" +
                "tel={7};vault={8};glyphs={9};sanctum={10};pylons={11},{12},{13};core={14};" +
                "fast={15};mimicN={16};mimicS={17};alerts={18};prompt={19};msg={20};complete={21};paused={22};cinematic={23}",
                player.Position.x, player.Position.y, player.Angle * Mathf.Rad2Deg, vitals.Health, flashlight.Battery, flashlight.Enabled,
                stage, telemetryPower, vaultKeypad.Solved, glyphPuzzle.Solved, sanctumOpen,
                pylonAlphaOn, pylonBetaOn, pylonGammaOn, coreAwakened,
                fastEnemy != null ? fastEnemy.CurrentState.ToString() : "none",
                mimicNorth != null ? mimicNorth.CurrentState.ToString() : "none",
                mimicSanctum != null ? mimicSanctum.CurrentState.ToString() : "none",
                alerts, interaction.Prompt ?? "-", currentMessage ?? "-", levelComplete, paused,
                cinematic != null ? cinematic.DebugState() : "none");
        }

        public string DebugInspectWorld() => string.Format(
            "size={0}x{1};doors=8;props={2};cameras={3};lights={4};buffer={5}x{6};cinematic={7}",
            map.Width, map.Height, context.Billboards.Count, cameras.Count, built.Lights.Count, surface.Width, surface.Height,
            cinematic != null);

        public void DebugTeleport(float x, float y, float angleDeg) { player.Teleport(new Vector2(x, y), angleDeg * Mathf.Deg2Rad); lastHintPosition = player.Position; }
        public bool DebugMove(float dx, float dy) { Vector2 t = player.Position + new Vector2(dx, dy); if (!player.CanStand(t, map, context.Billboards)) return false; player.Teleport(t, player.Angle); return true; }
        public void DebugLook(float dx, float dy) => player.ApplyMouseLook(new Vector2(dx, dy));
        public string DebugInteract() => interaction.InteractNow(player.Position, player.Angle, context);
        public void DebugStep(float seconds) => Tick(Mathf.Clamp(seconds, 0f, 0.25f), false);
        public void DebugSetPaused(bool value) => paused = value;
        public void DebugReturnToMenu() => ReturnToMainMenu();

        public bool DebugStartFinalCinematicForTest()
        {
            if (cinematic != null) return true;
            CompleteLevel();
            return cinematic != null;
        }

        public bool DebugRestartFinalCinematicForTest()
        {
            if (!levelComplete) CompleteLevel();
            cinematic = null;
            BeginFinalCinematic();
            return cinematic != null;
        }

        public string DebugCinematicState() => cinematic != null ? cinematic.DebugState() : "none";
        public void DebugAdvanceCinematic(float seconds) => cinematic?.DebugAdvance(seconds);
        public void DebugSkipCinematic() => cinematic?.DebugSkip();
        public void DebugSelectCinematicOption(int index) => cinematic?.DebugSelectOption(index);
        public void DebugActivateCinematicOption() => cinematic?.DebugActivateSelected();

        public bool DebugSolveTelemetryCable()
        {
            telemetryPuzzle.Begin();
            telemetryPuzzle.DebugAssign(0, 1);
            telemetryPuzzle.DebugAssign(1, 4);
            telemetryPuzzle.DebugAssign(2, 0);
            telemetryPuzzle.DebugAssign(3, 3);
            bool ok = telemetryPuzzle.Confirm();
            telemetryPuzzle.Close();
            return ok;
        }

        public bool DebugSolveVaultKeypad(string code)
        {
            vaultKeypad.Begin();
            for (int i = 0; i < code.Length; i++) vaultKeypad.TypeDigit(code[i]);
            bool ok = vaultKeypad.Confirm();
            if (ok) { map.SetDoorOpen(Level3Layout.VaultDoorX, Level3Layout.VaultDoorY, true); SaveCheckpoint(); }
            vaultKeypad.Close();
            return ok;
        }

        public bool DebugSolveGlyphAltar()
        {
            glyphPuzzle.Begin();
            glyphPuzzle.DebugAssign(0, 2);
            glyphPuzzle.DebugAssign(1, 0);
            glyphPuzzle.DebugAssign(2, 3);
            glyphPuzzle.DebugAssign(3, 1);
            bool ok = glyphPuzzle.Confirm();
            if (ok) ApplyGlyphsSolved();
            glyphPuzzle.Close();
            return ok;
        }

        public bool DebugSolveCoreSequence(string seq)
        {
            coreSequence.Begin();
            for (int i = 0; i < seq.Length; i++)
            {
                char target = seq[i];
                for (int guard = 0; guard < 3; guard++)
                {
                    if (coreSequence.ButtonAt(coreSequence.Cursor) == target) break;
                    coreSequence.MoveCursor(1);
                }
                coreSequence.Press();
            }
            if (coreSequence.Solved) ActivateCentralStructure();
            return coreSequence.Solved;
        }
    }
}
