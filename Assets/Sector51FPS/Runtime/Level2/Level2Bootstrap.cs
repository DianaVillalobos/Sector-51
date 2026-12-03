using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sector51.FPS
{
    [DisallowMultipleComponent]
    public sealed class Level2Bootstrap : MonoBehaviour
    {
        public static Level2Bootstrap Instance { get; private set; }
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
        private Level2BuildResult built;
        private readonly List<IInteractable> interactables = new List<IInteractable>();
        private readonly List<SecurityCamera> cameras = new List<SecurityCamera>();
        private readonly Dictionary<string, Billboard> visuals = new Dictionary<string, Billboard>();
        private readonly List<Billboard> guideBeacons = new List<Billboard>();
        private readonly List<DoorLampView> doorLamps = new List<DoorLampView>();

        private CablePuzzle auxPuzzle;
        private CablePuzzle mainPuzzle;
        private EnemyBrain fastEnemy;
        private Billboard enemyVisual;

        private int stage;
        private bool levelComplete;
        private bool auxPower;
        private bool mainPower;
        private bool researchKnown;
        private bool registryKnown;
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

        private float completionTimer = -1f;
        private bool OverlayOpen => (auxPuzzle != null && auxPuzzle.Open) || (mainPuzzle != null && mainPuzzle.Open);

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            FpsTuningSettings settings = tuning != null ? tuning : FpsTuningSettings.Load();
            built = LabLevelFactory.Create();
            map = built.Map;
            lightField = new LightField(map, BuildActiveLights());
            vitals = new PlayerVitals();
            flashlight = new Flashlight();
            player = new FirstPersonController(built.PlayerSpawn, built.PlayerAngle, settings);
            lastHintPosition = built.PlayerSpawn;
            textures = new TextureLibrary(LevelTextureTheme.Lab);
            surface = new FrameBuffer(480, 270);
            renderer = new RaycastingRenderer(surface, map, textures, lightField, false);
            hud = new HudRenderer(surface);
            auxPuzzle = new CablePuzzle(1);
            mainPuzzle = new CablePuzzle(2);
            context = new GameContext
            {
                Map = map, Flashlight = flashlight, Vitals = vitals,
                SetMessage = SetMessage, PlayCue = cue => audio?.Play(cue)
            };
            BuildProps();
            BuildDoorLamps();
            BuildInteractables();
            BuildCameras();
            BuildEnemy();
            interaction = new InteractionSystem(interactables);
            audio = GetComponent<Level1Audio>();
            if (audio == null) audio = gameObject.AddComponent<Level1Audio>();
            audio.Initialise(settings.enableProceduralAudio);
            SetupDisplay();
            TryRestoreCheckpoint();
            if (stage <= 0) SetMessage("LABORATORIO SUBTERRANEO: ENERGIA INESTABLE", 5f);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (!vitals.IsAlive)
            {
                // Freeze gameplay behind the death screen (same behaviour as Level 3).
                Cursor.lockState = CursorLockMode.None;
                if (auxPuzzle.Open) auxPuzzle.Close();
                if (mainPuzzle.Open) mainPuzzle.Close();
                interaction.Clear();
                Keyboard deadKb = Keyboard.current;
                if (deadKb != null && deadKb.mKey.wasPressedThisFrame) { ReturnToMainMenu(); return; }
                if (deadKb != null && deadKb.rKey.wasPressedThisFrame) { Sector51GameBoot.RestartFromLastCheckpoint(); return; }
                RenderFrame();
                return;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (OverlayOpen) { if (auxPuzzle.Open) auxPuzzle.Close(); if (mainPuzzle.Open) mainPuzzle.Close(); }
                else { paused = !paused; if (paused) Cursor.lockState = CursorLockMode.None; }
            }
            if (paused && !levelComplete && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            {
                ReturnToMainMenu();
                return;
            }
            if (!paused && !levelComplete && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;
            if (levelComplete)
            {
                if (completionTimer > 0f)
                {
                    completionTimer -= dt;
                    if (completionTimer <= 0f)
                    {
                        SceneManager.LoadScene("Level3_ContactZone");
                        return;
                    }
                }
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                {
                    SceneManager.LoadScene("Level3_ContactZone");
                    return;
                }
            }
            if (OverlayOpen && !paused) { TickOverlay(dt); RenderFrame(); return; }
            if (!paused && !levelComplete && Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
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
                    { SetMessage("CAMARA LAB " + (i + 1).ToString("00") + ": MOVIMIENTO DETECTADO", 2.5f); audio.Play("alarm"); }
                }
                if (fastEnemy != null && mainPower)
                    fastEnemy.Tick(dt, player.Position, map, vitals);
                UpdateHints(dt);
                UpdateVisuals();
            }
            else UpdateVisuals();
            RenderFrame();
        }

        private void RenderFrame()
        {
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
                renderer.SurveillanceCones.Add(new SurveillanceCone { Position = c.Position, Angle = c.CurrentAngle, HalfAngle = c.HalfFieldOfView, Range = c.Range, Alert = c.Alert });
            }
        }
        private void BuildProps()
        {
            for (int i = 0; i < built.Props.Count; i++)
            {
                LabProp d = built.Props[i];
                PixelTexture tex = GetPropTexture(d);
                if (tex == null) continue;
                bool blocks = d.Blocks || d.Kind == LabPropKind.Generator || d.Kind == LabPropKind.GeneratorLit;
                Billboard b = new Billboard(d.Id, d.Position, tex, d.Height, d.VerticalOffset, d.Emissive, blocks);
                context.Billboards.Add(b);
                visuals[d.Id] = b;
                if (d.Kind == LabPropKind.GuideBeacon) guideBeacons.Add(b);
            }
        }

        private PixelTexture GetPropTexture(LabProp d)
        {
            switch (d.Kind)
            {
                case LabPropKind.Terminal: return textures.Terminal;
                case LabPropKind.Document: return textures.Document;
                case LabPropKind.Battery: return textures.Battery;
                case LabPropKind.Keycard: return textures.Keycard;
                case LabPropKind.Crate: return textures.Crate;
                case LabPropKind.Barrel: return textures.Barrel;
                case LabPropKind.Desk: return textures.Desk;
                case LabPropKind.Sign: return !string.IsNullOrEmpty(d.Label) ? DesertPixelArt.LabelSign(d.Label, d.SubLabel, AccentColor(d.Accent)) : textures.Sign;
                case LabPropKind.AccessPanel: return textures.AccessPanel;
                case LabPropKind.AccessButton: return DesertPixelArt.AccessButton(d.Label, AccentColor(d.Accent));
                case LabPropKind.Generator: return textures.Generator;
                case LabPropKind.GeneratorLit: return textures.GeneratorLit;
                case LabPropKind.CableBox: return textures.CableBox;
                case LabPropKind.Cable: return textures.Cable;
                case LabPropKind.DoorLamp: return textures.DoorLampRed;
                case LabPropKind.AlarmBeacon: return textures.AlarmBeacon;
                case LabPropKind.SecurityCamera: return textures.SecurityCamera;
                case LabPropKind.BunkerExit: return textures.BunkerExit;
                case LabPropKind.GuideBeacon: return textures.GuideBeacon;
                case LabPropKind.GroundArrow: return textures.PaintedArrow;
                case LabPropKind.TrackDecal: return textures.TrackDecal;
                case LabPropKind.CrackedFloor: return textures.CrackedFloor;
                case LabPropKind.Toolbox: return textures.Toolbox;
                case LabPropKind.Sandbags: return textures.Sandbags;
                case LabPropKind.Floodlight: return textures.Floodlight;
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
            AddDoorLamp("lamp_entry", Level2Layout.EntryDoorX, Level2Layout.EntryDoorY, new Vector2(8.6f, 9.2f));
            AddDoorLamp("lamp_gen", Level2Layout.GeneratorDoorX, Level2Layout.GeneratorDoorY, new Vector2(19.6f, 9.2f));
            AddDoorLamp("lamp_aux", Level2Layout.AuxDoorX, Level2Layout.AuxDoorY, new Vector2(15.4f, 11.6f));
            AddDoorLamp("lamp_security", Level2Layout.SecurityDoorX, Level2Layout.SecurityDoorY, new Vector2(27.6f, 19.3f));
            AddDoorLamp("lamp_main", Level2Layout.MainDoorX, Level2Layout.MainDoorY, new Vector2(37.6f, 11.4f));
            AddDoorLamp("lamp_extract", Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY, new Vector2(46.6f, 11.4f));
        }

        private void AddDoorLamp(string id, int x, int y, Vector2 pos)
        {
            if (visuals.ContainsKey(id)) { doorLamps.Add(new DoorLampView(visuals[id], x, y)); return; }
            Billboard lamp = new Billboard(id, pos, textures.DoorLampRed, 0.18f, 0.05f, 0.22f);
            context.Billboards.Add(lamp); visuals[id] = lamp; doorLamps.Add(new DoorLampView(lamp, x, y));
        }

        private void BuildCameras()
        {
            for (int i = 0; i < built.Cameras.Count; i++)
            {
                CameraDefinition def = built.Cameras[i];
                Billboard v = new Billboard(def.Id + "_v", def.Position, textures.SecurityCamera, 0.36f, 0.72f, 0.12f);
                context.Billboards.Add(v); visuals[def.Id] = v;
                cameras.Add(new SecurityCamera(def, v));
            }
        }

        private void BuildEnemy()
        {
            Vector2 spawn = new Vector2(50.5f, 10.5f);
            enemyVisual = new Billboard("lab_enemy", spawn, textures.Enemy, 0.9f, 0f, 0.08f);
            context.Billboards.Add(enemyVisual);
            fastEnemyPatrol = new[] {
                new Vector2(50.5f, 10.5f), new Vector2(52.4f, 13.8f), new Vector2(48.8f, 13.8f), new Vector2(50.5f, 7.8f)
            };
            fastEnemy = new EnemyBrain("lab_enemy", spawn, enemyVisual, fastEnemyPatrol, SetMessage, 8.5f, 1.4f, 3.2f, 1.0f, 18f, 0.9f, "CONTACTO: CRIATURA RAPIDA");
        }
        private void BuildInteractables()
        {
            // Doors
            interactables.Add(new QuestDoorInteractable("door_entry", Level2Layout.EntryDoorX, Level2Layout.EntryDoorY,
                () => 99, 0, "PUERTA BLOQUEADA", c => true, c => "PUERTA BLOQUEADA"));
            interactables.Add(new QuestDoorInteractable("door_gen", Level2Layout.GeneratorDoorX, Level2Layout.GeneratorDoorY,
                () => 99, 0, "PUERTA BLOQUEADA", c => true, c => "PUERTA BLOQUEADA"));
            interactables.Add(new QuestDoorInteractable("door_aux", Level2Layout.AuxDoorX, Level2Layout.AuxDoorY,
                () => stage, Level2Layout.StageAuxPower, "RESTAURA LA ENERGIA AUXILIAR",
                c => auxPower, c => "LA ENERGIA AUXILIAR ES NECESARIA"));
            interactables.Add(new QuestDoorInteractable("door_security", Level2Layout.SecurityDoorX, Level2Layout.SecurityDoorY,
                () => stage, Level2Layout.StageResearch, "PUERTA DE SEGURIDAD BLOQUEADA",
                c => c.HasLabKeycard, c => "NECESITAS LA TARJETA DEL LABORATORIO"));
            interactables.Add(new QuestDoorInteractable("door_main", Level2Layout.MainDoorX, Level2Layout.MainDoorY,
                () => stage, Level2Layout.StageMainPower, "SALA DE ENERGIA PRINCIPAL BLOQUEADA",
                c => auxPower && c.HasLabKeycard,
                c => !auxPower ? "LA ENERGIA AUXILIAR ES NECESARIA" : (!c.HasLabKeycard ? "NECESITAS LA TARJETA DEL LABORATORIO" : "USA EL PANEL JUNTO A LA PUERTA")));
            interactables.Add(new QuestDoorInteractable("door_extract", Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY,
                () => stage, Level2Layout.StageExtraction, "EXTRACCION BLOQUEADA",
                c => mainPower, c => "LA ENERGIA PRINCIPAL ES NECESARIA"));

            // Entry / transmissions / documents
            AddQuest("radio_arrival", "E LEER TRANSMISION", null, "", c => true, c => {
                Advance(Level2Layout.StageAuxPower);
                SetMessage("TRANSMISION: EL LABORATORIO SIGUE CON VIDA. RESTAURA LA ENERGIA.", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_arrival", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("REGISTRO: LOS GENERADORES AUXILIARES QUEDARON DESCONECTADOS.", 4.5f); audio.Play("radio"); }, false);
            AddQuest("sign_lab_entry", "E LEER SENAL", null, "", c => true, c => SetMessage("SUBNIVEL 51 / LABORATORIO DE CONTENCION", 3f), false);
            AddQuest("sign_aux", "E LEER SENAL", null, "", c => true, c => SetMessage("ENERGIA AUXILIAR / CABLEADO DE EMERGENCIA", 3f), false);

            // Aux power puzzle
            AddQuest("terminal_aux", "E LEER TERMINAL", null, "", c => true, c => {
                researchKnown = true;
                SetMessage("TERMINAL: CABLES AUXILIARES: ROJO-1 AZUL-2 AMARILLO-3 VERDE-4.", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_aux", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("NOTA TECNICA: SIN ENERGIA AUXILIAR, LAS PUERTAS INTERNAS NO RESPONDEN.", 4.5f); audio.Play("radio"); }, false);
            AddQuest("cablebox_aux", "E USAR CAJA DE CABLES", null, "", c => true, c => {
                if (auxPuzzle.Solved) { SetMessage("ENERGIA AUXILIAR RESTAURADA", 3f); return; }
                auxPuzzle.Begin(); SetMessage("CONECTA LOS CABLES AUXILIARES", 3f); audio.Play("puzzle"); }, false);
            AddQuest("generator_aux", "E ACTIVAR GENERADOR", "E GENERADOR INACTIVO", "CONECTA PRIMERO LA CAJA DE CABLES",
                c => auxPuzzle.Solved, c => { EnableAuxPower(); }, false);

            // Research / keycard / documents
            AddQuest("desk_research", "E REVISAR MESA", null, "", c => true, c => SetMessage("MESA DE INVESTIGACION: INFORMES SOBRE EL SUJETO RAPIDO.", 4f), false);
            AddQuest("terminal_research", "E LEER TERMINAL", null, "", c => true, c => {
                registryKnown = true; SetMessage("REGISTRO: LA CRIATURA DEL CONTENEDOR REACCIONA A LA ENERGIA.", 5f); audio.Play("radio"); }, false);
            AddQuest("radio_research", "E LEER TRANSMISION", null, "", c => true, c => {
                SetMessage("TRANSMISION: NO LO DEJEN SALIR. ES MAS RAPIDO QUE NOSOTROS.", 5f); audio.Play("radio"); }, false);
            AddQuest("doc_research", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("DOCUMENTO: TARJETA DEL LABORATORIO EN LA OFICINA DE INVESTIGACION.", 4.5f); audio.Play("radio"); }, false);
            AddQuest("keycard_lab", "E RECOGER TARJETA", null, "", c => true, c => {
                context.HasLabKeycard = true; Advance(Level2Layout.StageResearch);
                SetMessage("TARJETA DEL LABORATORIO ADQUIRIDA", 3f); audio.Play("pickup"); });

            // Security/main power
            AddQuest("sign_security", "E LEER SENAL", null, "", c => true, c => SetMessage("ACCESO RESTRINGIDO / TARJETA DE LABORATORIO", 3f), false);
            AddQuest("terminal_security", "E LEER TERMINAL", null, "", c => true, c => {
                SetMessage("TERMINAL: ENERGIA PRINCIPAL BLOQUEADA POR CABLEADO C-4.", 4.5f); audio.Play("radio"); }, false);
            AddQuest("doc_security", "E LEER DOCUMENTO", null, "", c => true, c => {
                SetMessage("REGISTRO C-4: ROJO-3 AZUL-4 AMARILLO-2 VERDE-1.", 5f); audio.Play("radio"); }, false);
            AddQuest("radio_main", "E LEER TRANSMISION", null, "", c => true, c => {
                SetMessage("TRANSMISION: CON ENERGIA PRINCIPAL, LA EXTRACCION SE ABRE.", 4.5f); audio.Play("radio"); }, false);
            AddQuest("access_main", "E USAR PANEL", "E PANEL BLOQUEADO", "REQUIERE ENERGIA AUXILIAR Y TARJETA",
                c => auxPower && context.HasLabKeycard, c => {
                    if (stage < Level2Layout.StageMainPower)
                    {
                        Advance(Level2Layout.StageMainPower);
                        map.SetDoorOpen(Level2Layout.MainDoorX, Level2Layout.MainDoorY, true);
                        SetMessage("ACCESO CONCEDIDO. REPARA LA CAJA DE CABLES PRINCIPAL.", 4f);
                        audio.Play("power");
                    }
                    else
                    {
                        SetMessage(mainPower ? "ENERGIA PRINCIPAL ACTIVA" : "USA LA CAJA DE CABLES PRINCIPAL", 3f);
                        audio.Play("puzzle");
                    }
                }, false);
            AddQuest("cablebox_main", "E USAR CAJA DE CABLES", "E SIN ENERGIA", "RESTAURA ENERGIA AUXILIAR PRIMERO",
                c => auxPower, c => {
                    if (mainPuzzle.Solved) { SetMessage("CIRCUITO PRINCIPAL RESTAURADO", 3f); return; }
                    mainPuzzle.Begin(); SetMessage("CONECTA EL CABLEADO PRINCIPAL", 3f); audio.Play("puzzle"); }, false);
            AddQuest("generator_main", "E ACTIVAR GENERADOR", "E GENERADOR INACTIVO", "COMPLETA EL CABLEADO PRINCIPAL",
                c => mainPuzzle.Solved, c => { EnableMainPower(); }, false);

            // Extraction
            AddQuest("sign_extract", "E LEER SENAL", null, "", c => true, c => SetMessage("EXTRACCION / SOLO CON ENERGIA PRINCIPAL", 3f), false);
            AddQuest("doc_extract", "E LEER DOCUMENTO", null, "", c => true, c => SetMessage("DOCUMENTO: EL ELEVADOR ES LA UNICA SALIDA.", 4f), false);
            AddQuest("terminal_extract", "E LEER TERMINAL", null, "", c => true, c => SetMessage("TERMINAL: CONTENCION COMPROMETIDA. EVACUAR.", 4f), false);
            AddQuest("exit_elevator", "E USAR ELEVADOR", "E ELEVADOR SIN ENERGIA", "RESTAURA LA ENERGIA PRINCIPAL",
                c => mainPower, c => { CompleteLevel(); }, false);

            AddBattery("battery_entry", 35f);
            AddBattery("battery_aux", 35f);
            AddBattery("battery_research", 35f);
            AddBattery("battery_main", 40f);
            AddBattery("battery_extract", 40f);

            AddQuest("crate_entry", "E REVISAR CAJA", null, "", c => true, c => SetMessage("CAJA CON SUMINISTROS VACIOS.", 2.5f), false);
            AddQuest("crate_lab_a", "E REVISAR CAJA", null, "", c => true, c => SetMessage("CAJA: PIEZAS DEL GENERADOR.", 2.5f), false);
            AddQuest("crate_lab_b", "E REVISAR CAJA", null, "", c => true, c => SetMessage("CAJA: ARCHIVOS QUEMADOS.", 2.5f), false);
            AddQuest("barrel_lab_a", "E REVISAR BIDON", null, "", c => true, c => SetMessage("BIDON: COMBUSTIBLE PARA GENERADORES.", 2.5f), false);
            AddQuest("barrel_lab_b", "E REVISAR BIDON", null, "", c => true, c => SetMessage("BIDON SELLADO.", 2.5f), false);
            AddQuest("sandbags_lab", "E REVISAR SACOS", null, "", c => true, c => SetMessage("SACOS DE CONTENCION IMPROVISADA.", 2.5f), false);
        }

        private void AddBattery(string id, float amount)
        {
            AddQuest(id, "E RECOGER BATERIA", null, "", c => true, c => { context.Flashlight.AddBattery(amount); SetMessage("BATERIA +" + Mathf.RoundToInt(amount), 2.5f); audio.Play("pickup"); });
        }

        private void AddQuest(string visualId, string prompt, string lockedPrompt, string lockedMessage,
            System.Func<GameContext, bool> canInteract, System.Action<GameContext> onInteract, bool consumeOnUse = true)
        {
            visuals.TryGetValue(visualId, out Billboard visual);
            Vector2 position = visual != null ? visual.Position : Vector2.zero;
            interactables.Add(new QuestInteractable(visualId, position, prompt, lockedPrompt, lockedMessage, canInteract, onInteract, visual, consumeOnUse));
        }
        private void TickOverlay(float dt)
        {
            CablePuzzle p = auxPuzzle.Open ? auxPuzzle : mainPuzzle;
            p.Tick(dt);
            if (!p.Open || Keyboard.current == null) return;
            Keyboard kb = Keyboard.current;
            if (kb.upArrowKey.wasPressedThisFrame) p.MoveCursor(-1);
            if (kb.downArrowKey.wasPressedThisFrame) p.MoveCursor(1);
            if (kb.leftArrowKey.wasPressedThisFrame) p.ShiftSocket(-1);
            if (kb.rightArrowKey.wasPressedThisFrame) p.ShiftSocket(1);
            if (kb.eKey.wasPressedThisFrame)
            {
                bool solved = p.Confirm();
                audio.Play(solved ? "power" : "error");
                if (solved)
                {
                    if (p == auxPuzzle) { SetMessage("CABLEADO AUXILIAR COMPLETADO. ACTIVA EL GENERADOR.", 4f); }
                    else { SetMessage("CABLEADO PRINCIPAL COMPLETADO. ACTIVA EL GENERADOR.", 4f); }
                }
            }
        }

        private void EnableAuxPower()
        {
            if (auxPower) { SetMessage("GENERADOR AUXILIAR YA ACTIVO", 3f); return; }
            auxPower = true;
            context.PowerOn = false;
            RebuildLights();
            if (visuals.TryGetValue("generator_aux", out Billboard g)) g.Texture = textures.GeneratorLit;
            map.SetDoorOpen(Level2Layout.AuxDoorX, Level2Layout.AuxDoorY, true);
            Advance(Level2Layout.StageAuxPower);
            SetMessage("ENERGIA AUXILIAR RESTAURADA", 4f);
            audio.Play("power");
            SaveCheckpoint();
        }

        private void EnableMainPower()
        {
            if (mainPower) { SetMessage("ENERGIA PRINCIPAL YA ACTIVA", 3f); return; }
            mainPower = true;
            context.PowerOn = true;
            RebuildLights();
            if (visuals.TryGetValue("generator_main", out Billboard g)) g.Texture = textures.GeneratorLit;
            map.SetDoorOpen(Level2Layout.MainDoorX, Level2Layout.MainDoorY, true);
            map.SetDoorOpen(Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY, true);
            Advance(Level2Layout.StageExtraction);
            SetMessage("ENERGIA PRINCIPAL RESTAURADA. EXTRACCION ABIERTA.", 5f);
            audio.Play("power");
            SaveCheckpoint();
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
                if (s.RequiresPower) on = mainPower;
                else if (s.RequiresAuxPower) on = auxPower;
                if (on) active.Add(s);
            }
            return active;
        }

        private void UpdateDoorStages()
        {
            if (auxPower && !map.Get(Level2Layout.AuxDoorX, Level2Layout.AuxDoorY).Open)
                map.SetDoorOpen(Level2Layout.AuxDoorX, Level2Layout.AuxDoorY, true);
            if (mainPower)
            {
                if (!map.Get(Level2Layout.MainDoorX, Level2Layout.MainDoorY).Open) map.SetDoorOpen(Level2Layout.MainDoorX, Level2Layout.MainDoorY, true);
                if (!map.Get(Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY).Open) map.SetDoorOpen(Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY, true);
            }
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
                l.Visual.Emissive = open ? 0.5f : 0.22f;
            }
            if (visuals.TryGetValue("generator_aux", out Billboard ga))
                ga.Emissive = auxPower ? 0.4f + pulse * 0.2f : 0.06f;
            if (visuals.TryGetValue("generator_main", out Billboard gm))
                gm.Emissive = mainPower ? 0.4f + pulse * 0.2f : 0.06f;
            if (visuals.TryGetValue("exit_elevator", out Billboard ex))
                ex.Emissive = mainPower ? 0.3f + pulse * 0.25f : 0.08f;
        }

        private void UpdateHints(float dt)
        {
            if (levelComplete || !vitals.IsAlive || OverlayOpen) return;
            if (Vector2.Distance(player.Position, lastHintPosition) > 0.35f) { lastHintPosition = player.Position; stalledTimer = 0f; }
            else stalledTimer += dt;
            hintTimer = Mathf.Max(0f, hintTimer - dt);
            hintCooldown = Mathf.Max(0f, hintCooldown - dt);
            if (stalledTimer >= 22f && hintCooldown <= 0f) ShowHint(false);
        }

        private void ShowHint(bool manual)
        {
            List<string> hints = BuildHints();
            if (hints.Count == 0) return;
            currentHint = hints[hintIndex % hints.Count];
            hintIndex++; hintTimer = 9f; hintCooldown = manual ? 14f : 22f; stalledTimer = 0f;
        }

        private List<string> BuildHints()
        {
            List<string> h = new List<string>();
            if (!auxPower)
            {
                h.Add("LEE LA TRANSMISION Y EL TERMINAL AUXILIAR PARA RESTAURAR ENERGIA.");
                h.Add("USA LA CAJA DE CABLES Y LUEGO ACTIVA EL GENERADOR AUXILIAR.");
            }
            else if (!context.HasLabKeycard)
            {
                h.Add("BUSCA LA TARJETA DEL LABORATORIO EN LA OFICINA DE INVESTIGACION.");
                h.Add("REVISA TERMINALES Y DOCUMENTOS PARA ENCONTRAR LA TARJETA.");
            }
            else if (!mainPower)
            {
                h.Add("LA PUERTA DE SEGURIDAD LLEVA A LA SALA DE ENERGIA PRINCIPAL.");
                h.Add("LEE EL REGISTRO C-4 Y REPARA EL CABLEADO PRINCIPAL.");
            }
            else
            {
                h.Add("LA EXTRACCION ESTA ABIERTA. CUIDADO CON LA CRIATURA RAPIDA.");
                h.Add("LLEGA AL ELEVADOR PARA COMPLETAR EL NIVEL.");
            }
            return h;
        }

        private void ResetHints() { stalledTimer = 0f; hintTimer = 0f; hintCooldown = 8f; hintIndex = 0; currentHint = null; }
        private void Advance(int next) { if (next > stage) { stage = next; ResetHints(); SaveCheckpoint(); } }
        private void CompleteLevel()
        {
            if (levelComplete) return;
            levelComplete = true;
            stage = Level2Layout.StageComplete;
            completionTimer = 4f;
            Sector51SaveSystem.QueueLoad(new Sector51SaveData
            {
                sceneName = "Level3_ContactZone",
                stage = 0,
                playerX = 3.5f,
                playerY = 25.5f,
                playerAngle = 0f,
                hasPerimeterKeycard = context.HasPerimeterKeycard,
                hasMainKeycard = context.HasKeycard,
                hasLabKeycard = context.HasLabKeycard,
                labAuxPower = auxPower,
                labMainPower = mainPower,
                battery = flashlight.Battery,
                health = vitals.Health,
                flashlightEnabled = flashlight.Enabled
            });
            SetMessage("NIVEL 2 COMPLETADO - DESCENDIENDO A ZONA DE CONTACTO...", 8f);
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
                playerX = player.Position.x, playerY = player.Position.y,
                playerAngle = player.Angle * Mathf.Rad2Deg,
                hasPerimeterKeycard = context.HasPerimeterKeycard,
                hasMainKeycard = context.HasKeycard,
                hasLabKeycard = context.HasLabKeycard,
                labAuxPower = auxPower,
                labMainPower = mainPower,
                labResearchKnown = researchKnown,
                labRegistryKnown = registryKnown,
                labExtractionOpen = mainPower,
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
            stage = Mathf.Clamp(data.stage, 0, Level2Layout.StageComplete);
            context.HasPerimeterKeycard = data.hasPerimeterKeycard;
            context.HasKeycard = data.hasMainKeycard;
            context.HasLabKeycard = data.hasLabKeycard || stage >= Level2Layout.StageResearch;
            auxPower = data.labAuxPower || stage >= Level2Layout.StageAuxPower && data.labAuxPower;
            mainPower = data.labMainPower || stage >= Level2Layout.StageExtraction && data.labMainPower;
            researchKnown = data.labResearchKnown;
            registryKnown = data.labRegistryKnown;
            if (data.labAuxPower) { auxPuzzle.RestoreSolved(); auxPower = true; }
            if (data.labMainPower) { mainPuzzle.RestoreSolved(); mainPower = true; }
            if (auxPower)
            {
                map.SetDoorOpen(Level2Layout.AuxDoorX, Level2Layout.AuxDoorY, true);
                if (visuals.TryGetValue("generator_aux", out Billboard ga)) ga.Texture = textures.GeneratorLit;
            }
            if (stage >= Level2Layout.StageMainPower)
                map.SetDoorOpen(Level2Layout.MainDoorX, Level2Layout.MainDoorY, true);
            if (mainPower)
            {
                map.SetDoorOpen(Level2Layout.MainDoorX, Level2Layout.MainDoorY, true);
                map.SetDoorOpen(Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY, true);
                if (visuals.TryGetValue("generator_main", out Billboard gm)) gm.Texture = textures.GeneratorLit;
            }
            if (context.HasLabKeycard) ConsumeVisual("keycard_lab");
            ConsumeVisual("battery_entry", data.stage > Level2Layout.StageArrival); // approximate; batteries not tracked individually
            RebuildLights();
            vitals.SetHealthForDebug(data.health > 0f ? data.health : PlayerVitals.MaxHealth);
            flashlight.SetBatteryForDebug(Mathf.Clamp(data.battery, 0f, Flashlight.MaxBattery));
            flashlight.ToggleForDebug(data.flashlightEnabled && flashlight.Battery > 0f);
            Vector2 pos = new Vector2(data.playerX, data.playerY);
            if (pos.sqrMagnitude < 0.01f || !player.CanStand(pos, map, context.Billboards)) pos = CheckpointPosition(stage);
            // Never resume next to an active enemy or inside its patrol route (e.g. a save made
            // with M mid-chase): fall back to the nearest safe designed checkpoint position.
            if (IsUnsafeRespawn(pos)) pos = SafeCheckpointPosition(stage);
            player.Teleport(pos, data.playerAngle * Mathf.Deg2Rad);
            lastHintPosition = player.Position;
            levelComplete = stage >= Level2Layout.StageComplete;
            if (stage == 0 && !levelComplete)
            {
                // Persist the Level 1 -> Level 2 handoff (mirrors Level 3) so death/Continue
                // resume Level 2 instead of falling back to the last Level 1 checkpoint.
                SaveCheckpoint();
                SetMessage("LABORATORIO SUBTERRANEO: ENERGIA INESTABLE", 5f);
                return;
            }
            SetMessage(levelComplete ? "NIVEL 2 COMPLETADO" : "PUNTO DE CONTROL RECUPERADO", 4f);
        }

        private const float SafeRespawnRadius = 9f; // above the fast enemy's 8.5 detection range
        private Vector2[] fastEnemyPatrol;

        private bool IsUnsafeRespawn(Vector2 pos)
        {
            if (fastEnemy == null || !mainPower) return false; // same activation rule as Tick()
            if (Vector2.Distance(pos, fastEnemy.Position) < SafeRespawnRadius) return true;
            if (fastEnemyPatrol != null)
                foreach (Vector2 p in fastEnemyPatrol)
                    if (Vector2.Distance(pos, p) < SafeRespawnRadius) return true;
            return false;
        }

        // Walks back through the designed checkpoint positions (position only; stage and
        // progress flags are untouched) until one is clear of the enemy.
        private Vector2 SafeCheckpointPosition(int s)
        {
            for (int st = s; st >= 0; st--)
            {
                Vector2 candidate = CheckpointPosition(st);
                if (!IsUnsafeRespawn(candidate)) return candidate;
            }
            return built.PlayerSpawn;
        }

        private void ConsumeVisual(string id, bool consumed = true)
        {
            if (!consumed) return;
            if (visuals.TryGetValue(id, out Billboard v) && v != null) v.Visible = false;
        }

        private Vector2 CheckpointPosition(int s)
        {
            if (s >= Level2Layout.StageExtraction) return new Vector2(41.5f, 12.5f);
            if (s >= Level2Layout.StageMainPower) return new Vector2(36.5f, 12.0f);
            if (s >= Level2Layout.StageResearch) return new Vector2(25.0f, 20.0f);
            if (s >= Level2Layout.StageAuxPower) return new Vector2(16.5f, 8.5f);
            return built.PlayerSpawn;
        }

        private void SetMessage(string text, float duration) { currentMessage = text; messageTimer = duration; }

        private string GetObjective()
        {
            if (levelComplete) return "NIVEL 2 COMPLETADO";
            if (!auxPower) return "OBJETIVO: RESTAURAR ENERGIA AUXILIAR";
            if (!context.HasLabKeycard) return "OBJETIVO: ENCONTRAR TARJETA DEL LABORATORIO";
            if (!mainPower) return "OBJETIVO: RESTAURAR ENERGIA PRINCIPAL";
            return "OBJETIVO: LLEGAR AL ELEVADOR DE EXTRACCION";
        }

        private HudState BuildHudState()
        {
            bool cameraAlert = false;
            for (int i = 0; i < cameras.Count; i++) cameraAlert |= cameras[i].Alert;
            return new HudState
            {
                Health = vitals.Health, Battery = flashlight.Battery, FlashlightOn = flashlight.Enabled,
                InteractPrompt = levelComplete ? null : interaction.Prompt,
                Objective = GetObjective(), Message = currentMessage, MessageTimer = messageTimer,
                Hint = currentHint, HintTimer = hintTimer,
                EnemyAlert = fastEnemy != null && fastEnemy.IsAlert && mainPower,
                SecurityAlert = cameraAlert, Paused = paused, Alive = vitals.IsAlive,
                Elapsed = elapsed, ControlsTimer = controlsTimer, DamageFlash = vitals.DamageFlash,
                Completed = levelComplete, Puzzle = (auxPuzzle != null && auxPuzzle.Open) ? auxPuzzle : (mainPuzzle != null && mainPuzzle.Open ? mainPuzzle : null),
                IntroTitle = "LABORATORIO SUBTERRANEO",
                IntroSubtitle = "RESTAURA LA ENERGIA Y SOBREVIVE",
                CompletionTitle = "NIVEL 2 COMPLETADO",
                CompletionSubtitle = "LA SENAL VIENE DE MAS ABAJO",
                CompletionLine1 = "EXTRACCION ACTIVADA",
                CompletionLine2 = "R CONTINUAR  /  ZONA DE CONTACTO",
                PauseLineExtra = "M VOLVER AL MENU PRINCIPAL"
            };
        }

        private void SetupDisplay()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera"; cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            Transform existing = transform.Find("Sector51_Screen");
            if (existing != null) Destroy(existing.gameObject);
            GameObject canvasObject = new GameObject("Sector51_Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100; canvas.pixelPerfect = true;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
            GameObject imageObject = new GameObject("Frame", typeof(RectTransform), typeof(RawImage));
            imageObject.transform.SetParent(canvasObject.transform, false);
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            RawImage image = imageObject.GetComponent<RawImage>();
            image.texture = surface.Texture; image.color = Color.white; image.raycastTarget = false;
        }

        private sealed class DoorLampView
        {
            public readonly Billboard Visual; public readonly int X; public readonly int Y;
            public DoorLampView(Billboard v, int x, int y) { Visual = v; X = x; Y = y; }
        }

        public string GetDebugSnapshot()
        {
            int alerts = 0; for (int i = 0; i < cameras.Count; i++) if (cameras[i].Alert) alerts++;
            return string.Format("pos={0:0.00},{1:0.00};angle={2:0.0};hp={3:0.0};battery={4:0.0};flash={5};stage={6};aux={7};main={8};labCard={9};auxPuzzle={10};mainPuzzle={11};enemy={12};enemyDist={13:0.00};alerts={14};prompt={15};msg={16};complete={17};paused={18}",
                player.Position.x, player.Position.y, player.Angle * Mathf.Rad2Deg, vitals.Health, flashlight.Battery, flashlight.Enabled,
                stage, auxPower, mainPower, context.HasLabKeycard, auxPuzzle.Solved, mainPuzzle.Solved,
                fastEnemy != null ? fastEnemy.CurrentState.ToString() : "none", fastEnemy != null ? fastEnemy.DistanceToPlayer : -1f,
                alerts, interaction.Prompt ?? "-", currentMessage ?? "-", levelComplete, paused);
        }
        public string DebugInspectWorld() => string.Format("size={0}x{1};doors=6;props={2};cameras={3};lights={4};buffer={5}x{6}", map.Width, map.Height, context.Billboards.Count, cameras.Count, built.Lights.Count, surface.Width, surface.Height);
        public void DebugTeleport(float x, float y, float angleDeg) { player.Teleport(new Vector2(x, y), angleDeg * Mathf.Deg2Rad); lastHintPosition = player.Position; }
        public bool DebugMove(float dx, float dy) { Vector2 t = player.Position + new Vector2(dx, dy); if (!player.CanStand(t, map, context.Billboards)) return false; player.Teleport(t, player.Angle); return true; }
        public void DebugLook(float dx, float dy) => player.ApplyMouseLook(new Vector2(dx, dy));
        public string DebugInteract() => interaction.InteractNow(player.Position, player.Angle, context);
        public void DebugStep(float seconds) => Tick(Mathf.Clamp(seconds, 0f, 0.25f), false);
        public void DebugSetFlashlight(bool on) => flashlight.ToggleForDebug(on);
        public void DebugSetBattery(float value) => flashlight.SetBatteryForDebug(value);
        public void DebugSetPaused(bool value) => paused = value;
        public void DebugSetHealth(float value) => vitals.SetHealthForDebug(value);
    }
}


