using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sector51.FPS
{
    /// <summary>
    /// Entry point for Level 1: El Desierto. It reuses the existing pseudo-3D engine,
    /// interaction, inventory, doors, flashlight, vitals and HUD. TestChamber's
    /// Sector51Bootstrap is left untouched; this component is only added to its own scene.
    ///
    /// Level 1 is a linear infiltration:
    ///   desert arrival -> military perimeter -> abandoned guard post -> sealed entrance.
    /// It is intentionally an introduction: keycard checks, a document code and one simple
    /// button sequence. No power restoration, no cable puzzles, no pursuing enemy and no
    /// combat. Cameras only raise an alert signal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Level1Bootstrap : MonoBehaviour
    {
        public static Level1Bootstrap Instance { get; private set; }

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
        private Level1BuildResult built;
        private readonly List<IInteractable> interactables = new List<IInteractable>();
        private readonly List<SecurityCamera> cameras = new List<SecurityCamera>();
        private readonly Dictionary<string, Billboard> visuals = new Dictionary<string, Billboard>();
        private readonly List<Billboard> guideBeacons = new List<Billboard>();
        private readonly List<DoorLampView> doorLamps = new List<DoorLampView>();

        private AccessKeypad gateKeypad;
        private AccessKeypad securityKeypad;
        private ButtonSequencePuzzle finalSequence;
        private Billboard gatePanelVisual;
        private Billboard securityPanelVisual;
        private Billboard finalPanelVisual;
        private Billboard bunkerExitVisual;

        private int stage;
        private bool levelComplete;
        private bool gateCodeKnown;
        private bool securityCodeKnown;
        private bool protocolKnown;
        private int documentPage;
        private float elapsed;
        private float messageTimer;
        private float controlsTimer = 10f;
        private string currentMessage;
        private bool paused;

        private float stalledTimer;
        private float hintTimer;
        private float hintCooldown = 12f;
        private int hintIndex;
        private string currentHint;
        private Vector2 lastHintPosition;

        private bool OverlayOpen
        {
            get
            {
                return (gateKeypad != null && gateKeypad.Open) ||
                    (securityKeypad != null && securityKeypad.Open) ||
                    (finalSequence != null && finalSequence.Open);
            }
        }

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;

            FpsTuningSettings settings = tuning != null ? tuning : FpsTuningSettings.Load();
            built = DesertLevelFactory.Create();
            map = built.Map;

            lightField = new LightField(map, built.Lights);
            vitals = new PlayerVitals();
            flashlight = new Flashlight();
            player = new FirstPersonController(built.PlayerSpawn, built.PlayerAngle, settings);
            lastHintPosition = built.PlayerSpawn;
            textures = new TextureLibrary(LevelTextureTheme.Desert);
            surface = new FrameBuffer(480, 270);
            renderer = new RaycastingRenderer(surface, map, textures, lightField, true);
            hud = new HudRenderer(surface);

            gateKeypad = new AccessKeypad("gate_keypad", "PANEL DE ACCESO - PERIMETRO", "1959");
            securityKeypad = new AccessKeypad("security_keypad", "AUTORIZACION DE SEGURIDAD", "0751");
            finalSequence = new ButtonSequencePuzzle("final_sequence", "SECUENCIA DE APERTURA", "CAB");

            context = new GameContext
            {
                Map = map,
                Flashlight = flashlight,
                Vitals = vitals,
                SetMessage = SetMessage,
                PlayCue = cue => audio?.Play(cue)
            };

            BuildProps(built);
            BuildDoorLamps();
            BuildInteractables();
            BuildCameras(built);

            interaction = new InteractionSystem(interactables);
            audio = GetComponent<Level1Audio>();
            if (audio == null) audio = gameObject.AddComponent<Level1Audio>();
            audio.Initialise(settings.enableProceduralAudio);

            SetupDisplay();
            TryRestoreCheckpoint();
            if (stage <= 0)
                SetMessage("TRANSMISION: NO SOMOS LOS PRIMEROS EN LLEGAR", 6f);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (!vitals.IsAlive)
            {
                // Freeze gameplay behind the death screen (same behaviour as Level 3).
                Cursor.lockState = CursorLockMode.None;
                if (OverlayOpen) CloseOverlays();
                interaction.Clear();
                Keyboard deadKb = Keyboard.current;
                if (deadKb != null && deadKb.mKey.wasPressedThisFrame) { ReturnToMainMenu(); return; }
                if (deadKb != null && deadKb.rKey.wasPressedThisFrame) { Sector51GameBoot.RestartFromLastCheckpoint(); return; }
                RenderFrame();
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (OverlayOpen)
                {
                    CloseOverlays();
                }
                else
                {
                    paused = !paused;
                    if (paused) Cursor.lockState = CursorLockMode.None;
                }
            }

            if (paused && !levelComplete && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            {
                ReturnToMainMenu();
                return;
            }

            if (!paused && !levelComplete && Mouse.current != null &&
                Mouse.current.leftButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;

            if (levelComplete)
            {
                if (completionTimer > 0f)
                {
                    completionTimer -= dt;
                    if (completionTimer <= 0f)
                    {
                        SceneManager.LoadScene("Level2_Laboratory");
                        return;
                    }
                }
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("Level2_Laboratory");
                    return;
                }
            }

            if (OverlayOpen && !paused)
            {
                TickOverlay(dt, true);
                RenderFrame();
                return;
            }

            if (!paused && !levelComplete && Keyboard.current != null &&
                Keyboard.current.hKey.wasPressedThisFrame)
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
                    if (cameras[i].DetectedThisFrame)
                    {
                        // Camera detection is an alert only. It never damages Alex and never
                        // summons a pursuer; the player can wait and try again.
                        if (messageTimer <= 0.05f)
                            SetMessage("CAMARA " + (i + 1).ToString("00") + ": MOVIMIENTO DETECTADO", 2.8f);
                        audio.Play("alarm");
                    }
                }

                UpdateHints(dt, readInput);
                UpdateVisuals(dt);
            }
            else
            {
                UpdateVisuals(dt);
            }

            RenderFrame();
        }

        private void RenderFrame()
        {
            UpdateSurveillanceCones();
            renderer.Render(player.Position, player.Angle, player.ViewBob, flashlight,
                context.Billboards, Time.frameCount, player.VerticalLook);
            hud.Draw(BuildHudState());
            surface.Apply();
        }

        private void UpdateSurveillanceCones()
        {
            renderer.SurveillanceCones.Clear();
            for (int i = 0; i < cameras.Count; i++)
            {
                SecurityCamera camera = cameras[i];
                renderer.SurveillanceCones.Add(new SurveillanceCone
                {
                    Position = camera.Position,
                    Angle = camera.CurrentAngle,
                    HalfAngle = camera.HalfFieldOfView,
                    Range = camera.Range,
                    Alert = camera.Alert
                });
            }
        }

        private void BuildProps(Level1BuildResult built)
        {
            for (int i = 0; i < built.Props.Count; i++)
            {
                DesertProp definition = built.Props[i];
                PixelTexture texture = GetPropTexture(definition);
                if (texture == null) continue;

                bool blocks = definition.Blocks || definition.Kind == DesertPropKind.Antenna;
                Billboard billboard = new Billboard(definition.Id, definition.Position, texture,
                    definition.Height, definition.VerticalOffset, definition.Emissive, blocks);
                context.Billboards.Add(billboard);
                visuals[definition.Id] = billboard;

                if (definition.Kind == DesertPropKind.GuideBeacon)
                    guideBeacons.Add(billboard);
                if (definition.Id == "gate_panel") gatePanelVisual = billboard;
                if (definition.Id == "security_panel") securityPanelVisual = billboard;
                if (definition.Id == "final_panel") finalPanelVisual = billboard;
                if (definition.Id == "bunker_exit") bunkerExitVisual = billboard;
            }
        }

        private PixelTexture GetPropTexture(DesertProp definition)
        {
            switch (definition.Kind)
            {
                case DesertPropKind.Antenna: return textures.Antenna;
                case DesertPropKind.RadioTerminal: return textures.Terminal;
                case DesertPropKind.Cactus: return textures.Cactus;
                case DesertPropKind.Rock: return textures.Rock;
                case DesertPropKind.Wreck: return textures.Wreck;
                case DesertPropKind.Watchtower: return textures.Watchtower;
                case DesertPropKind.SecurityCamera: return textures.SecurityCamera;
                case DesertPropKind.Sign:
                    if (!string.IsNullOrEmpty(definition.Label))
                        return DesertPixelArt.LabelSign(definition.Label, definition.SubLabel,
                            AccentColor(definition.Accent));
                    return textures.Sign;
                case DesertPropKind.Document: return textures.Document;
                case DesertPropKind.Battery: return textures.Battery;
                case DesertPropKind.Keycard: return textures.Keycard;
                case DesertPropKind.Terminal: return textures.Terminal;
                case DesertPropKind.Crate: return textures.Crate;
                case DesertPropKind.AlarmBeacon: return textures.AlarmBeacon;
                case DesertPropKind.BunkerExit: return textures.BunkerExit;
                case DesertPropKind.Jeep: return textures.Jeep;
                case DesertPropKind.Truck: return textures.Truck;
                case DesertPropKind.Barrel: return textures.Barrel;
                case DesertPropKind.Sandbags: return textures.Sandbags;
                case DesertPropKind.Floodlight: return textures.Floodlight;
                case DesertPropKind.Generator: return textures.Generator;
                case DesertPropKind.Cable: return textures.Cable;
                case DesertPropKind.CableBox: return textures.CableBox;
                case DesertPropKind.BrokenCamera: return textures.BrokenCamera;
                case DesertPropKind.Toolbox: return textures.Toolbox;
                case DesertPropKind.FencePost: return textures.FencePost;
                case DesertPropKind.GuideBeacon: return textures.GuideBeacon;
                case DesertPropKind.GroundArrow: return textures.PaintedArrow;
                case DesertPropKind.TrackDecal: return textures.TrackDecal;
                case DesertPropKind.SmallRock: return textures.SmallRock;
                case DesertPropKind.LargeRock: return textures.LargeRock;
                case DesertPropKind.Dune: return textures.Dune;
                case DesertPropKind.CrackDecal: return textures.CrackedFloor;
                case DesertPropKind.Desk: return textures.Desk;
                case DesertPropKind.AccessPanel: return textures.AccessPanel;
                case DesertPropKind.AccessButton:
                    return DesertPixelArt.AccessButton(definition.Label,
                        AccentColor(definition.Accent));
                default: return null;
            }
        }

        private static Color32 AccentColor(int accent)
        {
            switch (accent)
            {
                case 1: return PixelColor.C(214, 75, 58);
                case 2: return PixelColor.C(92, 160, 196);
                case 3: return PixelColor.C(96, 210, 142);
                default: return PixelColor.C(219, 179, 58);
            }
        }

        private void BuildDoorLamps()
        {
            AddDoorLamp("lamp_gate", Level1Layout.GateX, Level1Layout.GateY,
                new Vector2(24.5f, 12.0f));
            AddDoorLamp("lamp_booth", Level1Layout.BoothDoorX, Level1Layout.BoothDoorY,
                new Vector2(32.4f, 19.6f));
            AddDoorLamp("lamp_security", Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY,
                new Vector2(41.6f, 22.4f));
            AddDoorLamp("lamp_bunker", Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY,
                new Vector2(56.4f, 13.4f));
        }

        private void AddDoorLamp(string id, int x, int y, Vector2 position)
        {
            Billboard lamp = new Billboard(id, position, textures.DoorLampRed, 0.18f, 0.05f, 0.25f);
            context.Billboards.Add(lamp);
            visuals[id] = lamp;
            doorLamps.Add(new DoorLampView(lamp, x, y));
        }

        private void BuildInteractables()
        {
            // ---------------------------------------------------------------
            // Doors. The gate and the security door are opened by their panels.
            // The booth door is opened with the perimeter keycard.
            // ---------------------------------------------------------------
            interactables.Add(new QuestDoorInteractable("gate_perimeter", Level1Layout.GateX,
                Level1Layout.GateY, () => stage, Level1Layout.StageBooth,
                "ACCESO RESTRINGIDO: SE REQUIERE AUTORIZACION",
                c => c.HasPerimeterKeycard,
                c => !c.HasPerimeterKeycard
                    ? "BUSCA UNA TARJETA DE SEGURIDAD"
                    : "USA EL PANEL JUNTO A LA VERJA"));

            interactables.Add(new QuestDoorInteractable("door_booth", Level1Layout.BoothDoorX,
                Level1Layout.BoothDoorY, () => stage, Level1Layout.StageGate,
                "PUESTO CERRADO. USA LA TARJETA DEL PERIMETRO.",
                c => c.HasPerimeterKeycard,
                c => !c.HasPerimeterKeycard
                    ? "BUSCA UNA TARJETA DE SEGURIDAD"
                    : "LA TARJETA DEL PERIMETRO ABRE ESTA PUERTA"));

            interactables.Add(new QuestDoorInteractable("door_security", Level1Layout.SecurityDoorX,
                Level1Layout.SecurityDoorY, () => stage, Level1Layout.StageProtocol,
                "ACCESO DE SEGURIDAD BLOQUEADO",
                c => c.HasKeycard,
                c => "EL PANEL DE SEGURIDAD REQUIERE AUTORIZACION"));

            interactables.Add(new QuestDoorInteractable("door_bunker", Level1Layout.BunkerDoorX,
                Level1Layout.BunkerDoorY, () => stage, Level1Layout.StageDoorOpen,
                "ENTRADA AL COMPLEJO BLOQUEADA",
                c => true,
                c => "EL PANEL FINAL REQUIERE LA SECUENCIA DE APERTURA"));

            // ---------------------------------------------------------------
            // ZONE 1 - Arrival: first transmission, antenna and perimeter clue.
            // ---------------------------------------------------------------
            AddQuest("radio_start", "E LEER TRANSMISION", null, "",
                c => true,
                c =>
                {
                    SetMessage("TRANSMISION 01: NO SOMOS LOS PRIMEROS EN LLEGAR", 6f);
                    audio.Play("radio");
                }, false);

            AddQuest("antenna_01", "E EXAMINAR ANTENA", null, "",
                c => true,
                c =>
                {
                    SetMessage("ANTENA 51: LA PORTADORA SE REPITE CADA 51 SEGUNDOS", 4f);
                    c.Sound("radio");
                }, false);

            AddQuest("antenna_console", "E LEER TRANSMISION", null, "",
                c => true,
                c =>
                {
                    Advance(Level1Layout.StageAntenna);
                    SetMessage("TRANSMISION 01: NO SOMOS LOS PRIMEROS EN LLEGAR", 6f);
                    audio.Play("radio");
                }, false);

            AddQuest("document_perimeter_code", "E LEER REGISTRO", null, "",
                c => true,
                c =>
                {
                    gateCodeKnown = true;
                    if (stage < Level1Layout.StagePerimeter) Advance(Level1Layout.StagePerimeter);
                    SetMessage("REGISTRO: CLAVE DE LA VERJA 1959. TARJETA EN EL CAJON.", 5f);
                    audio.Play("radio");
                }, false);

            AddQuest("document_desert", "E LEER NOTA", null, "",
                c => true,
                c => SetMessage("NOTA: LA SENAL SE REPITE CADA 51 SEGUNDOS. NO ES TERRESTRE.", 4f), false);

            AddQuest("keycard_perimeter", "E RECOGER TARJETA", null, "",
                c => true,
                c =>
                {
                    context.HasPerimeterKeycard = true;
                    Advance(Level1Layout.StageGate);
                    SetMessage("TARJETA DE SEGURIDAD ADQUIRIDA", 3f);
                    audio.Play("pickup");
                });

            AddQuest("gate_panel", "E USAR PANEL", "E PANEL BLOQUEADO",
                "ACCESO RESTRINGIDO: SE REQUIERE AUTORIZACION",
                c => c.HasPerimeterKeycard,
                c => OpenKeypad(gateKeypad), false);

            // ---------------------------------------------------------------
            // ZONE 2 - Military perimeter: log, cameras and first authorization.
            // ---------------------------------------------------------------
            AddQuest("document_perimeter_log", "E LEER REGISTRO", null, "",
                c => true,
                c =>
                {
                    if (stage < Level1Layout.StagePerimeter) Advance(Level1Layout.StagePerimeter);
                    SetMessage("REGISTRO 02: CAMARAS ACTIVAS. TARJETA EN EL PUESTO AVANZADO.", 5f);
                    audio.Play("radio");
                }, false);

            AddQuest("perimeter_radio", "E LEER RADIO", null, "",
                c => true,
                c => SetMessage("RADIO: CONTROL 07, RECIBIDO. PERIMETRO EN SILENCIO.", 4f), false);

            // ---------------------------------------------------------------
            // ZONE 3 - Abandoned guard post: main keycard, CRT logs and code.
            // ---------------------------------------------------------------
            AddQuest("keycard_main", "E RECOGER TARJETA", null, "",
                c => true,
                c =>
                {
                    context.HasKeycard = true;
                    Advance(Level1Layout.StageSecurity);
                    SetMessage("TARJETA PRINCIPAL ADQUIRIDA", 3f);
                    audio.Play("pickup");
                });

            AddQuest("terminal_security", "E LEER TERMINAL", null, "",
                c => true,
                c =>
                {
                    SetMessage("DOSSIER 03: EXPEDICION 1959. SUBNIVEL 51 SELLADO.", 5f);
                    audio.Play("radio");
                }, false);

            AddQuest("document_workers", "E LEER REGISTRO", null, "",
                c => true,
                c =>
                {
                    securityCodeKnown = true;
                    SetMessage("REGISTRO DE TURNO: CLAVE DE SEGURIDAD 0751. TURNO EVACUADO.", 5f);
                    audio.Play("radio");
                }, false);

            AddQuest("security_panel", "E USAR PANEL", "E PANEL BLOQUEADO",
                "EL PANEL DE SEGURIDAD PIDE LA TARJETA PRINCIPAL",
                c => c.HasKeycard,
                c => OpenKeypad(securityKeypad), false);

            AddQuest("radio_booth", "E LEER RADIO", null, "",
                c => true,
                c => SetMessage("RADIO: VIGILANCIA CERRADA. ALGO ENTRO POR EL SUBNIVEL.", 4f), false);

            // ---------------------------------------------------------------
            // ZONE 4 - Final approach: protocol, button sequence and sealed door.
            // ---------------------------------------------------------------
            AddQuest("document_protocol", "E LEER PROTOCOLO", "E PROTOCOLO SELLADO",
                "EL PROTOCOLO REQUIERE AUTORIZACION DE SEGURIDAD",
                c => stage >= Level1Layout.StageProtocol,
                c =>
                {
                    protocolKnown = true;
                    Advance(Level1Layout.StageSequence);
                    SetMessage("PROTOCOLO: SECUENCIA DE APERTURA C - A - B.", 6f);
                    audio.Play("radio");
                }, false);

            AddQuest("final_radio", "E LEER RADIO", null, "",
                c => true,
                c => SetMessage("ULTIMA TRANSMISION: LA PUERTA CEDE. NO SOMOS LOS PRIMEROS.", 5f), false);

            AddQuest("final_panel", "E USAR PANEL", "E PANEL BLOQUEADO",
                "LEE EL PROTOCOLO DE APERTURA ANTES DE USAR EL PANEL",
                c => protocolKnown,
                c => OpenSequence(finalSequence), false);

            AddQuest("bunker_exit", "E BAJAR AL SUBNIVEL", "E SIN ACCESO",
                "ABRE PRIMERO LA ENTRADA SUBTERRANEA",
                c => stage >= Level1Layout.StageDoorOpen,
                c => CompleteLevel(), false);

            AddQuest("document_bunker", "E LEER REGISTRO", null, "",
                c => true,
                c => SetMessage("REGISTRO: EL SUBNIVEL 51 RESPIRA. NO ESTAMOS SOLOS.", 4f), false);

            // ---------------------------------------------------------------
            // Batteries and optional dressing interactions.
            // ---------------------------------------------------------------
            AddBattery("battery_desert", 45f);
            AddBattery("battery_perimeter", 45f);
            AddBattery("battery_booth", 45f);
            AddBattery("battery_corridor", 55f);
            AddBattery("battery_deep", 55f);

            AddQuest("sign_start", "E LEER SENAL", null, "", c => true,
                c => SetMessage("SECTOR 01 / ACCESO RESTRINGIDO", 3f), false);
            AddQuest("sign_antenna", "E LEER SENAL", null, "", c => true,
                c => SetMessage("ANTENA 51 / SENAL ACTIVA", 3f), false);
            AddQuest("sign_perimeter", "E LEER SENAL", null, "", c => true,
                c => SetMessage("PERIMETRO / CONTROL DE ACCESO", 3f), false);
            AddQuest("sign_control", "E LEER SENAL", null, "", c => true,
                c => SetMessage("CONTROL DE ACCESO / PUESTO 07", 3f), false);
            AddQuest("sign_surveillance", "E LEER SENAL", null, "", c => true,
                c => SetMessage("ZONA VIGILADA / CAMARAS ACTIVAS", 3f), false);
            AddQuest("sign_safe_a", "E LEER SENAL", null, "", c => true,
                c => SetMessage("ZONA SEGURA / ESPERE AQUI", 3f), false);
            AddQuest("sign_booth", "E LEER SENAL", null, "", c => true,
                c => SetMessage("PUESTO DE VIGILANCIA / OFICINA 07", 3f), false);
            AddQuest("sign_security", "E LEER SENAL", null, "", c => true,
                c => SetMessage("PUERTA DE SEGURIDAD / AUTORIZACION", 3f), false);
            AddQuest("sign_corridor", "E LEER SENAL", null, "", c => true,
                c => SetMessage("SALIDA / SUBNIVEL 51", 3f), false);
            AddQuest("sign_safe_b", "E LEER SENAL", null, "", c => true,
                c => SetMessage("ZONA SEGURA / ESPERE AQUI", 3f), false);
            AddQuest("sign_safe_c", "E LEER SENAL", null, "", c => true,
                c => SetMessage("ZONA SEGURA / ESPERE AQUI", 3f), false);
            AddQuest("sign_protocol", "E LEER SENAL", null, "", c => true,
                c => SetMessage("PROTOCOLO DE APERTURA / LEER REGISTRO", 3f), false);
            AddQuest("sign_final", "E LEER SENAL", null, "", c => true,
                c => SetMessage("ENTRADA AL COMPLEJO / NIVEL -2", 3f), false);
            AddQuest("sign_lab", "E LEER SENAL", null, "", c => true,
                c => SetMessage("SUBNIVEL 51 / NIVEL -2", 3f), false);

            AddQuest("wreck_01", "E REVISAR VEHICULO", null, "", c => true,
                c => SetMessage("VEHICULO ABANDONADO. RADIO MUERTA.", 3f), false);
            AddQuest("wreck_02", "E REVISAR VEHICULO", null, "", c => true,
                c => SetMessage("EL CONDUCTOR NUNCA LLEGO AL CAMPAMENTO.", 3f), false);
            AddQuest("wreck_03", "E REVISAR VEHICULO", null, "", c => true,
                c => SetMessage("PLACA BORRADA. NEUMATICOS QUEMADOS.", 3f), false);
            AddQuest("wreck_04", "E REVISAR VEHICULO", null, "", c => true,
                c => SetMessage("VEHICULO MILITAR: SIN LLAVES.", 3f), false);
            AddQuest("jeep_01", "E REVISAR JEEP", null, "", c => true,
                c => SetMessage("JEEP MILITAR: DEPOSITO VACIO, ASIENTOS QUEMADOS.", 3f), false);
            AddQuest("truck_final", "E REVISAR CAMION", null, "", c => true,
                c => SetMessage("CAMION DE SUMINISTROS: COMPARTIMENTO SELLADO.", 3f), false);
            AddQuest("toolbox_01", "E REVISAR CAJA DE HERRAMIENTAS", null, "", c => true,
                c => SetMessage("HERRAMIENTAS OXIDADAS. FALTA EL FUSIBLE PRINCIPAL.", 3f), false);
            AddQuest("booth_lockbox", "E REVISAR CAJA FUERTE", null, "", c => true,
                c => SetMessage("CAJA FUERTE ABIERTA. SOLO QUEDAN FORMULARIOS.", 3f), false);
            AddQuest("broken_camera_01", "E REVISAR CAMARA", null, "", c => true,
                c => SetMessage("CAMARA DESTRUIDA: EL CABLE FUE CORTADO A PROPOSITO.", 3f), false);
            AddQuest("broken_camera_02", "E REVISAR CAMARA", null, "", c => true,
                c => SetMessage("CAMARA DESTRUIDA: HUELLAS RECIENTES.", 3f), false);
            AddQuest("tower_01", "E OBSERVAR TORRE", null, "", c => true,
                c => SetMessage("TORRE VACIA. EL FOCO AUN ESTA CALIENTE.", 3f), false);
            AddQuest("tower_02", "E OBSERVAR TORRE", null, "", c => true,
                c => SetMessage("TORRE 02: HUBO ALGUIEN AQUI HACE POCO.", 3f), false);
            AddQuest("tower_03", "E OBSERVAR TORRE", null, "", c => true,
                c => SetMessage("TORRE 03: LA ESCALERA ESTA CORTADA.", 3f), false);
            AddQuest("barrel_01", "E REVISAR BIDON", null, "", c => true,
                c => SetMessage("BIDON DE COMBUSTIBLE: CASI VACIO.", 3f), false);
            AddQuest("barrel_02", "E REVISAR BIDON", null, "", c => true,
                c => SetMessage("BIDON MARCADO EN ROJO: NO USAR.", 3f), false);
            AddQuest("barrel_03", "E REVISAR BIDON", null, "", c => true,
                c => SetMessage("BIDON VACIO. OLOR A DIESEL.", 3f), false);
            AddQuest("barrel_04", "E REVISAR BIDON", null, "", c => true,
                c => SetMessage("BIDON SELLADO CON CINTA MILITAR.", 3f), false);
            AddQuest("crate_a", "E REVISAR CAJA", null, "", c => true,
                c => SetMessage("CAJA SELLADA: SUMINISTROS DE 1959.", 3f), false);
            AddQuest("crate_b", "E REVISAR CAJA", null, "", c => true,
                c => SetMessage("CAJA VACIA. HAY MARCAS DE ARRASTRE.", 3f), false);
            AddQuest("crate_c", "E REVISAR CAJA", null, "", c => true,
                c => SetMessage("CAJA ABIERTA: PAPEL Y OXIDO.", 3f), false);
            AddQuest("crate_d", "E REVISAR CAJA", null, "", c => true,
                c => SetMessage("CAJA DE MUNICION: VACIA.", 3f), false);
            AddQuest("crate_safe_c", "E REVISAR CAJA", null, "", c => true,
                c => SetMessage("CAJA DE MANTENIMIENTO: VENDAS Y UNA LINTERNA ROTA.", 3f), false);
            AddQuest("bunker_crate", "E REVISAR CAJA", null, "", c => true,
                c => SetMessage("CAJA DEL SUBNIVEL: SELLADA CON PLOMO.", 3f), false);
            AddQuest("booth_locker", "E REVISAR ARMARIO", null, "", c => true,
                c => SetMessage("ARMARIO VACIO. QUEDA UN UNIFORME COLGADO.", 3f), false);
            AddQuest("sandbags_01", "E REVISAR SACOS", null, "", c => true,
                c => SetMessage("SACOS DE ARENA: MARCA DE IMPACTO.", 3f), false);
            AddQuest("sandbags_04", "E REVISAR SACOS", null, "", c => true,
                c => SetMessage("SACOS APILADOS: CUBREN LA LINEA DE VISION.", 3f), false);
            AddQuest("floodlight_01", "E REVISAR FOCO", null, "", c => true,
                c => SetMessage("FOCO PERIMETRAL: SIN CORRIENTE.", 3f), false);
            AddQuest("floodlight_02", "E REVISAR FOCO", null, "", c => true,
                c => SetMessage("FOCO DE RESPALDO: CABLE CORTADO.", 3f), false);
            AddQuest("floodlight_03", "E REVISAR FOCO", null, "", c => true,
                c => SetMessage("FOCO DE CONTROL: APUNTA AL SUELO.", 3f), false);
            AddQuest("floodlight_04", "E REVISAR FOCO", null, "", c => true,
                c => SetMessage("FOCO FINAL: PARPADEA CON LA PUERTA.", 3f), false);
            AddQuest("desk_a", "E REVISAR MESA", null, "", c => true,
                c => SetMessage("MESA DE TURNO: FORMULARIOS Y UN CENICERO.", 3f), false);
            AddQuest("desk_b", "E REVISAR MESA", null, "", c => true,
                c => SetMessage("MESA DEL OPERADOR: TECLADO PEGADO.", 3f), false);
            AddQuest("desk_c", "E REVISAR MESA", null, "", c => true,
                c => SetMessage("MESA AUXILIAR: MAPA DEL PERIMETRO.", 3f), false);
            AddQuest("crt_a", "E LEER PANTALLA", null, "", c => true,
                c => SetMessage("CRT: CANAL 01 SIN SENAL. CANAL 02 EN BUCLE.", 3f), false);
            AddQuest("crt_b", "E LEER PANTALLA", null, "", c => true,
                c => SetMessage("CRT: ULTIMA IMAGEN DEL PATIO. NIEBLA.", 3f), false);
            AddQuest("button_a", "E PULSAR BOTON A", null, "", c => true,
                c => SetMessage("BOTON A: CONTROLADO DESDE EL PANEL CENTRAL.", 3f), false);
            AddQuest("button_b", "E PULSAR BOTON B", null, "", c => true,
                c => SetMessage("BOTON B: CONTROLADO DESDE EL PANEL CENTRAL.", 3f), false);
            AddQuest("button_c", "E PULSAR BOTON C", null, "", c => true,
                c => SetMessage("BOTON C: CONTROLADO DESDE EL PANEL CENTRAL.", 3f), false);
            AddQuest("sandbags_safe_a", "E REVISAR SACOS", null, "", c => true,
                c => SetMessage("SACOS DE ARENA: POSICION SEGURA FUERA DE LAS CAMARAS.", 3f), false);
            AddQuest("sandbags_safe_b", "E REVISAR SACOS", null, "", c => true,
                c => SetMessage("SACOS DE ARENA: POSICION SEGURA FUERA DE LAS CAMARAS.", 3f), false);
        }

        private void AddBattery(string visualId, float amount)
        {
            AddQuest(visualId, "E RECOGER BATERIA", null, "",
                c => true,
                c =>
                {
                    context.Flashlight.AddBattery(amount);
                    SetMessage("BATERIA +" + Mathf.RoundToInt(amount), 2.5f);
                    audio.Play("pickup");
                });
        }

        private void AddQuest(string visualId, string prompt, string lockedPrompt, string lockedMessage,
            System.Func<GameContext, bool> canInteract, System.Action<GameContext> onInteract,
            bool consumeOnUse = true)
        {
            visuals.TryGetValue(visualId, out Billboard visual);
            Vector2 position = visual != null ? visual.Position : Vector2.zero;
            interactables.Add(new QuestInteractable(visualId, position, prompt, lockedPrompt,
                lockedMessage, canInteract, onInteract, visual, consumeOnUse));
        }

        private void BuildCameras(Level1BuildResult built)
        {
            for (int i = 0; i < built.Cameras.Count; i++)
            {
                CameraDefinition definition = built.Cameras[i];
                Billboard visual = new Billboard(definition.Id + "_visual", definition.Position,
                    textures.SecurityCamera, 0.36f, 0.72f, 0.12f);
                context.Billboards.Add(visual);
                visuals[definition.Id] = visual;
                cameras.Add(new SecurityCamera(definition, visual));
            }
        }

        private void OpenKeypad(AccessKeypad keypad)
        {
            if (keypad.Solved)
            {
                SetMessage("ACCESO YA AUTORIZADO", 3f);
                audio.Play("puzzle");
                return;
            }

            keypad.Begin();
            SetMessage("PANEL DE ACCESO: INTRODUCE EL CODIGO", 3.2f);
            audio.Play("puzzle");
        }

        private void OpenSequence(ButtonSequencePuzzle sequence)
        {
            if (sequence.Solved)
            {
                SetMessage("SECUENCIA YA COMPLETADA", 3f);
                audio.Play("puzzle");
                return;
            }

            sequence.Begin();
            SetMessage("PANEL FINAL: INTRODUCE LA SECUENCIA", 3.2f);
            audio.Play("puzzle");
        }

        private void TickOverlay(float dt, bool readInput)
        {
            messageTimer = Mathf.Max(0f, messageTimer - dt);
            if (!readInput || Keyboard.current == null)
                return;

            Keyboard keyboard = Keyboard.current;
            if (gateKeypad.Open || securityKeypad.Open)
            {
                AccessKeypad keypad = gateKeypad.Open ? gateKeypad : securityKeypad;
                if (keyboard.digit0Key.wasPressedThisFrame) keypad.TypeDigit('0');
                if (keyboard.digit1Key.wasPressedThisFrame) keypad.TypeDigit('1');
                if (keyboard.digit2Key.wasPressedThisFrame) keypad.TypeDigit('2');
                if (keyboard.digit3Key.wasPressedThisFrame) keypad.TypeDigit('3');
                if (keyboard.digit4Key.wasPressedThisFrame) keypad.TypeDigit('4');
                if (keyboard.digit5Key.wasPressedThisFrame) keypad.TypeDigit('5');
                if (keyboard.digit6Key.wasPressedThisFrame) keypad.TypeDigit('6');
                if (keyboard.digit7Key.wasPressedThisFrame) keypad.TypeDigit('7');
                if (keyboard.digit8Key.wasPressedThisFrame) keypad.TypeDigit('8');
                if (keyboard.digit9Key.wasPressedThisFrame) keypad.TypeDigit('9');
                if (keyboard.backspaceKey.wasPressedThisFrame) keypad.Backspace();
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    ConfirmKeypad(keypad);
            }
            else if (finalSequence.Open)
            {
                if (keyboard.leftArrowKey.wasPressedThisFrame) finalSequence.MoveCursor(-1);
                if (keyboard.rightArrowKey.wasPressedThisFrame) finalSequence.MoveCursor(1);
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    finalSequence.Press();
                    audio.Play(finalSequence.Solved ? "power" : "puzzle");
                    if (finalSequence.Solved)
                        ApplySequenceSolved();
                }
            }
        }

        private void ConfirmKeypad(AccessKeypad keypad)
        {
            bool solved = keypad.Confirm();
            audio.Play(solved ? "power" : "error");
            if (solved)
                ApplyKeypadSolved(keypad);
        }

        private void ApplyKeypadSolved(AccessKeypad keypad)
        {
            if (keypad == gateKeypad)
            {
                gateCodeKnown = true;
                map.SetDoorOpen(Level1Layout.GateX, Level1Layout.GateY, true);
                Advance(Level1Layout.StageBooth);
                SetMessage("ACCESO AUTORIZADO. CONTINUA", 5f);
                if (gatePanelVisual != null) gatePanelVisual.Emissive = 0.46f;
            }
            else
            {
                securityCodeKnown = true;
                map.SetDoorOpen(Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY, true);
                Advance(Level1Layout.StageProtocol);
                SetMessage("ACCESO AUTORIZADO. CONTINUA", 5f);
                if (securityPanelVisual != null) securityPanelVisual.Emissive = 0.46f;
            }
        }

        private void ApplySequenceSolved()
        {
            if (!finalSequence.Solved || stage >= Level1Layout.StageDoorOpen)
                return;

            map.SetDoorOpen(Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY, true);
            Advance(Level1Layout.StageDoorOpen);
            SetMessage("ACCESO AUTORIZADO. CONTINUA", 6f);
            audio.Play("power");
            if (finalPanelVisual != null) finalPanelVisual.Emissive = 0.5f;
        }

        private void CloseOverlays()
        {
            if (gateKeypad != null) gateKeypad.Close();
            if (securityKeypad != null) securityKeypad.Close();
            if (finalSequence != null) finalSequence.Close();
        }

        private void UpdateDoorStages()
        {
            if (stage >= Level1Layout.StageGate && stage < Level1Layout.StageKeycard &&
                map.Get(Level1Layout.BoothDoorX, Level1Layout.BoothDoorY).Open)
                Advance(Level1Layout.StageKeycard);
        }

        private void UpdateVisuals(float dt)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 3.2f);

            if (gatePanelVisual != null)
                gatePanelVisual.Emissive = gateKeypad != null && gateKeypad.Solved
                    ? 0.42f + pulse * 0.14f
                    : 0.16f + pulse * 0.06f;
            if (securityPanelVisual != null)
                securityPanelVisual.Emissive = securityKeypad != null && securityKeypad.Solved
                    ? 0.42f + pulse * 0.14f
                    : context.HasKeycard ? 0.24f + pulse * 0.08f : 0.12f;
            if (finalPanelVisual != null)
                finalPanelVisual.Emissive = finalSequence != null && finalSequence.Solved
                    ? 0.42f + pulse * 0.14f
                    : protocolKnown ? 0.26f + pulse * 0.08f : 0.12f;
            if (bunkerExitVisual != null)
                bunkerExitVisual.Emissive = stage >= Level1Layout.StageDoorOpen
                    ? 0.28f + pulse * 0.26f
                    : 0.1f;

            for (int i = 0; i < guideBeacons.Count; i++)
            {
                Billboard beacon = guideBeacons[i];
                if (beacon == null) continue;
                float phase = elapsed * 2.4f + i * 1.3f;
                float glow = 0.5f + 0.5f * Mathf.Sin(phase);
                beacon.Emissive = 0.18f + glow * 0.26f;
            }

            for (int i = 0; i < doorLamps.Count; i++)
            {
                DoorLampView lamp = doorLamps[i];
                if (lamp.Visual == null) continue;
                bool open = map.Get(lamp.X, lamp.Y).Open;
                lamp.Visual.Texture = open ? textures.DoorLampGreen : textures.DoorLampRed;
                lamp.Visual.Emissive = open ? 0.5f : 0.22f;
            }
        }

        private void UpdateHints(float dt, bool readInput)
        {
            if (!readInput || levelComplete || !vitals.IsAlive || OverlayOpen)
                return;

            // Hints are contextual: they appear after the player has stopped making
            // progress, not on a fixed timer while exploring. Movement resets the pause.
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

            if (stalledTimer >= 22f && hintCooldown <= 0f)
                ShowHint(false);
        }

        private void ShowHint(bool manual)
        {
            List<string> hints = BuildHints();
            if (hints.Count == 0)
                return;

            currentHint = hints[hintIndex % hints.Count];
            hintIndex++;
            hintTimer = 9f;
            hintCooldown = manual ? 14f : 22f;
            stalledTimer = 0f;
        }

        private List<string> BuildHints()
        {
            List<string> hints = new List<string>();
            if (stage < Level1Layout.StagePerimeter)
            {
                hints.Add("SIGUE LAS BALIZAS AZULES Y LAS MARCAS DEL SUELO.");
                hints.Add("LA ANTENA EMITE AL NORESTE DEL PUNTO DE LLEGADA.");
                hints.Add("EL PERIMETRO MILITAR ESTA AL ESTE, TRAS LA VERJA.");
            }
            else if (!context.HasPerimeterKeycard)
            {
                hints.Add("BUSCA UNA TARJETA DE SEGURIDAD EN EL PUESTO AVANZADO, JUNTO A LA VERJA.");
                hints.Add("EL REGISTRO DEL PERIMETRO CONTIENE LA CLAVE DE LA VERJA.");
            }
            else if (!gateKeypad.Solved)
            {
                hints.Add("USA LA TARJETA EN EL PANEL DE LA VERJA.");
                hints.Add("EL REGISTRO DEL PERIMETRO MENCIONA LA CLAVE 1959.");
            }
            else if (!map.Get(Level1Layout.BoothDoorX, Level1Layout.BoothDoorY).Open)
            {
                hints.Add("LA TARJETA DEL PERIMETRO ABRE EL PUESTO DE VIGILANCIA.");
                hints.Add("EL PUESTO 07 ESTA AL SUR DEL PATIO DE CONTROL.");
            }
            else if (!context.HasKeycard)
            {
                hints.Add("LA TARJETA PRINCIPAL ESTA SOBRE LA MESA DEL PUESTO 07.");
                hints.Add("REGISTRA LOS MONITORES Y LOS DOCUMENTOS DEL PUESTO.");
            }
            else if (!securityKeypad.Solved)
            {
                hints.Add("EL PANEL DE SEGURIDAD PIDE LA TARJETA PRINCIPAL Y UNA CLAVE.");
                hints.Add("EL REGISTRO DE LOS TRABAJADORES MENCIONA LA CLAVE 0751.");
            }
            else if (!protocolKnown)
            {
                hints.Add("BUSCA EL PROTOCOLO DE APERTURA EN EL PATIO DEL COMPLEJO.");
                hints.Add("SIGUE LAS BALIZAS HACIA LA ENTRADA SUBTERRANEA.");
            }
            else if (!finalSequence.Solved)
            {
                hints.Add("EL PANEL FINAL PIDE LA SECUENCIA DEL PROTOCOLO.");
                hints.Add("EL PROTOCOLO INDICA: C - A - B.");
            }
            else
            {
                hints.Add("LA ENTRADA SUBTERRANEA ESTA ABIERTA. DESCIENDE PARA COMPLETAR LA MISION.");
            }
            return hints;
        }

        private void ResetHints()
        {
            stalledTimer = 0f;
            hintTimer = 0f;
            hintCooldown = 8f;
            hintIndex = 0;
            currentHint = null;
        }

        private void Advance(int nextStage)
        {
            if (nextStage > stage)
            {
                stage = nextStage;
                ResetHints();
                SaveCheckpoint();
            }
        }

        private float completionTimer = -1f;

        private void CompleteLevel()
        {
            if (levelComplete) return;
            levelComplete = true;
            stage = Level1Layout.StageComplete;
            completionTimer = 4f;
            Sector51SaveSystem.QueueLoad(new Sector51SaveData
            {
                sceneName = "Level2_Laboratory",
                stage = 0,
                playerX = 3.5f,
                playerY = 8.5f,
                playerAngle = 0f,
                hasPerimeterKeycard = context.HasPerimeterKeycard,
                hasMainKeycard = context.HasKeycard,
                battery = flashlight.Battery,
                health = vitals.Health,
                flashlightEnabled = flashlight.Enabled
            });
            SetMessage("NIVEL 1 COMPLETADO - ACCEDIENDO AL SUBNIVEL...", 8f);
            audio.Play("complete");
        }

        private void ReturnToMainMenu()
        {
            if (!levelComplete && vitals.IsAlive)
                SaveCheckpoint();
            Sector51GameBoot.ReturnToMainMenu();
        }

        private void SaveCheckpoint()
        {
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
                gateCodeKnown = gateCodeKnown,
                securityCodeKnown = securityCodeKnown,
                protocolKnown = protocolKnown,
                gateOpen = map.Get(Level1Layout.GateX, Level1Layout.GateY).Open,
                boothOpen = map.Get(Level1Layout.BoothDoorX, Level1Layout.BoothDoorY).Open,
                securityOpen = map.Get(Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY).Open,
                bunkerOpen = map.Get(Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY).Open,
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

            stage = Mathf.Clamp(data.stage, 0, Level1Layout.StageComplete);
            context.HasPerimeterKeycard = data.hasPerimeterKeycard || stage >= Level1Layout.StageGate;
            context.HasKeycard = data.hasMainKeycard || stage >= Level1Layout.StageSecurity;
            gateCodeKnown = data.gateCodeKnown || data.gateOpen || stage >= Level1Layout.StageBooth;
            securityCodeKnown = data.securityCodeKnown || data.securityOpen || stage >= Level1Layout.StageProtocol;
            protocolKnown = data.protocolKnown || stage >= Level1Layout.StageSequence;

            if (gateCodeKnown) gateKeypad.RestoreSolved();
            if (securityCodeKnown) securityKeypad.RestoreSolved();
            if (data.bunkerOpen || stage >= Level1Layout.StageDoorOpen) finalSequence.RestoreSolved();

            map.SetDoorOpen(Level1Layout.GateX, Level1Layout.GateY, data.gateOpen || gateKeypad.Solved);
            map.SetDoorOpen(Level1Layout.BoothDoorX, Level1Layout.BoothDoorY, data.boothOpen || stage >= Level1Layout.StageKeycard);
            map.SetDoorOpen(Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY, data.securityOpen || securityKeypad.Solved);
            map.SetDoorOpen(Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY, data.bunkerOpen || finalSequence.Solved);

            ConsumeVisual("keycard_perimeter", context.HasPerimeterKeycard);
            ConsumeVisual("keycard_main", context.HasKeycard);

            vitals.SetHealthForDebug(data.health > 0f ? data.health : PlayerVitals.MaxHealth);
            flashlight.SetBatteryForDebug(Mathf.Clamp(data.battery, 0f, Flashlight.MaxBattery));
            flashlight.ToggleForDebug(data.flashlightEnabled && flashlight.Battery > 0f);

            Vector2 pos = new Vector2(data.playerX, data.playerY);
            if (pos.sqrMagnitude < 0.01f || !player.CanStand(pos, map, context.Billboards))
                pos = CheckpointPositionForStage(stage);
            player.Teleport(pos, data.playerAngle * Mathf.Deg2Rad);
            lastHintPosition = player.Position;
            levelComplete = stage >= Level1Layout.StageComplete;
            SetMessage(levelComplete ? "NIVEL 1 COMPLETADO" : "PUNTO DE CONTROL RECUPERADO", 4f);
        }

        private void ConsumeVisual(string id, bool consumed)
        {
            if (!consumed) return;
            if (visuals.TryGetValue(id, out Billboard visual) && visual != null)
                visual.Visible = false;
        }

        private Vector2 CheckpointPositionForStage(int s)
        {
            if (s >= Level1Layout.StageDoorOpen) return new Vector2(55.5f, 11.5f);
            if (s >= Level1Layout.StageProtocol) return new Vector2(43.2f, 23.5f);
            if (s >= Level1Layout.StageSecurity) return new Vector2(35.5f, 23.5f);
            if (s >= Level1Layout.StageBooth) return new Vector2(32.0f, 10.5f);
            if (s >= Level1Layout.StageGate) return new Vector2(24.0f, 10.5f);
            if (s >= Level1Layout.StagePerimeter) return new Vector2(18.0f, 10.5f);
            return built.PlayerSpawn;
        }

        private void SetMessage(string text, float duration)
        {
            currentMessage = text;
            messageTimer = duration;
        }

        private string GetObjective()
        {
            switch (stage)
            {
                case 0:
                case 1: return "OBJETIVO: LOCALIZAR EL PERIMETRO MILITAR";
                case 2: return "OBJETIVO: BUSCA UNA TARJETA DE SEGURIDAD";
                case 3: return "OBJETIVO: ABRIR LA VERJA CON EL PANEL";
                case 4: return "OBJETIVO: ENTRAR AL PUESTO DE VIGILANCIA";
                case 5: return "OBJETIVO: BUSCA LA TARJETA PRINCIPAL";
                case 6: return "OBJETIVO: AUTORIZAR LA PUERTA DE SEGURIDAD";
                case 7: return "OBJETIVO: LOCALIZAR EL PROTOCOLO DE APERTURA";
                case 8: return "OBJETIVO: ACTIVAR EL PANEL DE ENTRADA";
                case 9: return "OBJETIVO: ENTRA AL COMPLEJO SUBTERRANEO";
                default: return "NIVEL 1 COMPLETADO";
            }
        }

        private HudState BuildHudState()
        {
            bool cameraAlert = false;
            for (int i = 0; i < cameras.Count; i++)
                cameraAlert |= cameras[i].Alert;

            AccessKeypad activeKeypad = gateKeypad.Open ? gateKeypad
                : securityKeypad.Open ? securityKeypad : null;
            ButtonSequencePuzzle activeSequence = finalSequence.Open ? finalSequence : null;

            return new HudState
            {
                Health = vitals.Health,
                Battery = flashlight.Battery,
                FlashlightOn = flashlight.Enabled,
                InteractPrompt = levelComplete ? null : interaction.Prompt,
                Objective = GetObjective(),
                Message = currentMessage,
                MessageTimer = messageTimer,
                Hint = currentHint,
                HintTimer = hintTimer,
                EnemyAlert = false,
                SecurityAlert = cameraAlert,
                Paused = paused,
                Alive = vitals.IsAlive,
                Elapsed = elapsed,
                ControlsTimer = controlsTimer,
                DamageFlash = vitals.DamageFlash,
                Completed = levelComplete,
                Keypad = activeKeypad,
                Sequence = activeSequence,
                CompletionLine2 = "R CONTINUAR  /  ACCESO AL SUBNIVEL",
                PauseLineExtra = "M VOLVER AL MENU PRINCIPAL"
            };
        }

        private void SetupDisplay()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.transform.position = new Vector3(0f, 0f, -10f);

            Transform existing = transform.Find("Sector51_Screen");
            if (existing != null)
                Destroy(existing.gameObject);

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
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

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

            public DoorLampView(Billboard visual, int x, int y)
            {
                Visual = visual;
                X = x;
                Y = y;
            }
        }

        // Deterministic hooks for Play Mode validation. No gameplay code depends on them.
        public string GetDebugSnapshot()
        {
            int alerts = 0;
            for (int i = 0; i < cameras.Count; i++) if (cameras[i].Alert) alerts++;
            return string.Format(
                "pos={0:0.00},{1:0.00};angle={2:0.0};pitch={3:0.000};hp={4:0.0};battery={5:0.0};" +
                "flash={6};stage={7};perimeterCard={8};mainCard={9};gateOpen={10};boothOpen={11};" +
                "securityOpen={12};bunkerOpen={13};gateCode={14};securityCode={15};protocol={16};" +
                "sequence={17};gateKeypad={18};securityKeypad={19};cameraAlerts={20};prompt={21};" +
                "msg={22};hint={23};paused={24};complete={25};overlay={26};frame={27}",
                player.Position.x, player.Position.y, player.Angle * Mathf.Rad2Deg, player.VerticalLook,
                vitals.Health, flashlight.Battery, flashlight.Enabled, stage,
                context.HasPerimeterKeycard, context.HasKeycard,
                map.Get(Level1Layout.GateX, Level1Layout.GateY).Open,
                map.Get(Level1Layout.BoothDoorX, Level1Layout.BoothDoorY).Open,
                map.Get(Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY).Open,
                map.Get(Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY).Open,
                gateCodeKnown, securityCodeKnown, protocolKnown, finalSequence.Solved,
                gateKeypad.Solved, securityKeypad.Solved, alerts, interaction.Prompt ?? "-",
                currentMessage ?? "-", currentHint ?? "-", paused, levelComplete,
                OverlayOpen ? "open" : "-", Time.frameCount);
        }

        public string DebugInspectWorld()
        {
            return string.Format("size={0}x{1};doors=4;props={2};cameras={3};lights={4};" +
                "beacons={5};buffer={6}x{7};fps={8}",
                map.Width, map.Height, context.Billboards.Count, cameras.Count, built.Lights.Count,
                guideBeacons.Count, surface.Width, surface.Height, Application.targetFrameRate);
        }

        public string DebugDoorState()
        {
            return string.Format("gate={0};booth={1};security={2};bunker={3}",
                map.Get(Level1Layout.GateX, Level1Layout.GateY).Open,
                map.Get(Level1Layout.BoothDoorX, Level1Layout.BoothDoorY).Open,
                map.Get(Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY).Open,
                map.Get(Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY).Open);
        }

        public string DebugCameraStates()
        {
            string result = "";
            for (int i = 0; i < cameras.Count; i++)
                result += cameras[i].Id + "=" + (cameras[i].Alert ? "ALERT" : "idle") + " ";
            return result.Trim();
        }

        public string DebugKeypadInfo(bool security)
        {
            AccessKeypad keypad = security ? securityKeypad : gateKeypad;
            return string.Format("id={0};open={1};solved={2};entered={3};status={4};attempts={5}",
                keypad.Id, keypad.Open, keypad.Solved, keypad.Entered, keypad.Status, keypad.Attempts);
        }

        public string DebugKeypadType(bool security, string digits)
        {
            AccessKeypad keypad = security ? securityKeypad : gateKeypad;
            if (!keypad.Open) keypad.Begin();
            for (int i = 0; i < digits.Length; i++)
                keypad.TypeDigit(digits[i]);
            return "entered=" + keypad.Entered + ";status=" + keypad.Status;
        }

        public string DebugKeypadConfirm(bool security)
        {
            AccessKeypad keypad = security ? securityKeypad : gateKeypad;
            if (!keypad.Open) keypad.Begin();
            bool solved = keypad.Confirm();
            if (solved) ApplyKeypadSolved(keypad);
            return "solved=" + solved + ";status=" + keypad.Status;
        }

        public string DebugSequenceInfo()
        {
            return string.Format("open={0};solved={1};cursor={2};entered={3};status={4};attempts={5}",
                finalSequence.Open, finalSequence.Solved, finalSequence.Cursor,
                finalSequence.Progress, finalSequence.Status, finalSequence.Attempts);
        }

        public string DebugSequencePress(string buttons)
        {
            if (!finalSequence.Open) finalSequence.Begin();
            for (int i = 0; i < buttons.Length; i++)
            {
                int target = char.ToUpperInvariant(buttons[i]) - 'A';
                if (target < 0 || target >= ButtonSequencePuzzle.ButtonCount)
                    continue;
                finalSequence.MoveCursor(target - finalSequence.Cursor);
                finalSequence.Press();
            }
            if (finalSequence.Solved) ApplySequenceSolved();
            return "solved=" + finalSequence.Solved + ";status=" + finalSequence.Status;
        }

        public string DebugForceHint()
        {
            ShowHint(true);
            return currentHint ?? "-";
        }

        public string DebugNextHint()
        {
            List<string> hints = BuildHints();
            return hints.Count == 0 ? "-" : hints[0];
        }

        public string DebugSimulateStall()
        {
            lastHintPosition = player.Position;
            stalledTimer = 30f;
            hintCooldown = 0f;
            UpdateHints(0f, true);
            return currentHint ?? "-";
        }

        public string DebugHintState()
        {
            return string.Format("stalled={0:0.0};cooldown={1:0.0};timer={2:0.0};index={3};hint={4}",
                stalledTimer, hintCooldown, hintTimer, hintIndex, currentHint ?? "-");
        }

        public void DebugTeleport(float x, float y, float angleDegrees)
        {
            player.Teleport(new Vector2(x, y), angleDegrees * Mathf.Deg2Rad);
            lastHintPosition = player.Position;
        }

        public void DebugSetFlashlight(bool on) => flashlight.ToggleForDebug(on);
        public void DebugSetBattery(float value) => flashlight.SetBatteryForDebug(value);
        public void DebugSetPaused(bool value) => paused = value;
        public void DebugSetStage(int value)
        {
            stage = Mathf.Clamp(value, 0, Level1Layout.StageComplete);
            SaveCheckpoint();
        }

        public string DebugSaveState()
        {
            SaveCheckpoint();
            return Sector51SaveSystem.HasSave() ? "saved" : "none";
        }

        public string DebugClearSave()
        {
            Sector51SaveSystem.Clear();
            return "cleared";
        }

        public string DebugHasSave()
        {
            return Sector51SaveSystem.HasSave() ? "true" : "false";
        }
        public void DebugLook(float deltaX, float deltaY) => player.ApplyMouseLook(new Vector2(deltaX, deltaY));

        public bool DebugMove(float dx, float dy)
        {
            Vector2 target = player.Position + new Vector2(dx, dy);
            if (!player.CanStand(target, map, context.Billboards)) return false;
            player.Teleport(target, player.Angle);
            return true;
        }

        public string DebugInteract() => interaction.InteractNow(player.Position, player.Angle, context);

        public void DebugStep(float seconds) => Tick(Mathf.Clamp(seconds, 0f, 0.25f), false);
    }
}
