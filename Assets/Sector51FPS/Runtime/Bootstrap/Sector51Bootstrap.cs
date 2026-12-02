using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sector51.FPS
{
    /// <summary>
    /// Scene entry point. Creates and wires independent systems; the scene itself only needs
    /// a camera, a 2D light and this component.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Sector51Bootstrap : MonoBehaviour
    {
        public static Sector51Bootstrap Instance { get; private set; }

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
        private EnemyBrain enemy;
        private Billboard enemyVisual;
        private readonly List<IInteractable> interactables = new List<IInteractable>();

        private float elapsed;
        private float messageTimer;
        private float controlsTimer = 8f;
        private string currentMessage;
        private bool paused;

        private void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;

            MapBuildResult built = TestMapFactory.Create();
            map = built.Map;
            lightField = new LightField(map, built.Lights);
            vitals = new PlayerVitals();
            flashlight = new Flashlight();
            player = new FirstPersonController(built.PlayerSpawn, built.PlayerAngle);
            textures = new TextureLibrary();
            surface = new FrameBuffer(480, 270);
            renderer = new RaycastingRenderer(surface, map, textures, lightField);
            hud = new HudRenderer(surface);

            context = new GameContext
            {
                Map = map,
                Flashlight = flashlight,
                Vitals = vitals,
                SetMessage = SetMessage
            };

            BuildProps(built);
            BuildDoors();

            enemyVisual = new Billboard("enemy_01", built.EnemySpawn, textures.Enemy, 0.86f, 0f, 0.06f);
            context.Billboards.Add(enemyVisual);
            enemy = new EnemyBrain(
                "enemy_01",
                built.EnemySpawn,
                enemyVisual,
                new[]
                {
                    new Vector2(18.5f, 5.5f),
                    new Vector2(20.4f, 5.5f),
                    new Vector2(20.4f, 7.4f),
                    new Vector2(16.4f, 7.4f)
                },
                SetMessage);

            interaction = new InteractionSystem(interactables);
            SetupDisplay();
            SetMessage("LA SENAL TE TRAJO AQUI", 5f);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                paused = !paused;
                if (paused)
                    Cursor.lockState = CursorLockMode.None;
            }

            if (!paused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;

            if (!vitals.IsAlive && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);

            Tick(dt, true);
        }

        private void Tick(float dt, bool readInput)
        {
            if (!paused)
            {
                elapsed += dt;
                controlsTimer = Mathf.Max(0f, controlsTimer - dt);
                messageTimer = Mathf.Max(0f, messageTimer - dt);

                player.Tick(map, dt, readInput, context.Billboards);
                flashlight.Tick(dt, readInput);
                vitals.Tick(dt);
                interaction.Tick(player.Position, player.Angle, dt, readInput, context);
                if (vitals.IsAlive)
                    enemy.Tick(dt, player.Position, map, vitals);
            }

            renderer.Render(player.Position, player.Angle, player.ViewBob, flashlight, context.Billboards, Time.frameCount);
            hud.Draw(BuildHudState());
            surface.Apply();
        }

        private void BuildProps(MapBuildResult built)
        {
            for (int i = 0; i < built.Props.Count; i++)
            {
                PropDefinition definition = built.Props[i];
                PixelTexture texture = GetPropTexture(definition.Kind);
                if (texture == null)
                    continue;

                bool blocks = definition.Kind == PropKind.Crate || definition.Kind == PropKind.AlienMonolith ||
                              definition.Kind == PropKind.Terminal;
                Billboard billboard = new Billboard(definition.Id, definition.Position, texture,
                    definition.Height, definition.VerticalOffset, definition.Emissive, blocks);
                context.Billboards.Add(billboard);

                if (definition.Kind != PropKind.Enemy)
                    interactables.Add(new PropInteractable(definition.Id, definition.Kind, billboard));
            }
        }

        private void BuildDoors()
        {
            interactables.Add(new DoorInteractable("door_start", 8, 4));
            interactables.Add(new DoorInteractable("door_lab", 14, 4));
            interactables.Add(new DoorInteractable("door_contact", 11, 11));
            interactables.Add(new DoorInteractable("door_utility", 19, 9));
            interactables.Add(new DoorInteractable("door_storage", 5, 18));
        }

        private PixelTexture GetPropTexture(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.Terminal: return textures.Terminal;
                case PropKind.Battery: return textures.Battery;
                case PropKind.Keycard: return textures.Keycard;
                case PropKind.Crate: return textures.Crate;
                case PropKind.AlienMonolith: return textures.Alien;
                case PropKind.Screen: return textures.ScreenProp;
                case PropKind.Enemy: return textures.Enemy;
                default: return null;
            }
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

        private void SetMessage(string text, float duration)
        {
            currentMessage = text;
            messageTimer = duration;
        }

        private HudState BuildHudState()
        {
            string objective = "OBJETIVO: ABRIR PASO AL LABORATORIO";
            if (map.Get(8, 4).Open)
                objective = "OBJETIVO: CRUZAR EL LABORATORIO";
            if (context.HasKeycard)
                objective = "OBJETIVO: LOCALIZAR ZONA DE CONTACTO";
            if (map.Get(11, 11).Open)
                objective = "OBJETIVO: EXAMINAR LA ESTRUCTURA";

            return new HudState
            {
                Health = vitals.Health,
                Battery = flashlight.Battery,
                FlashlightOn = flashlight.Enabled,
                InteractPrompt = interaction.Prompt,
                Objective = objective,
                Message = currentMessage,
                MessageTimer = messageTimer,
                EnemyAlert = enemy != null && enemy.IsAlert,
                Paused = paused,
                Alive = vitals.IsAlive,
                Elapsed = elapsed,
                ControlsTimer = controlsTimer,
                DamageFlash = vitals.DamageFlash
            };
        }

        // Deterministic inspection hooks used for automated validation in Play Mode.
        public string GetDebugSnapshot()
        {
            return string.Format(
                "pos={0:0.00},{1:0.00};angle={2:0.0};hp={3:0.0};battery={4:0.0};flash={5};" +
                "door1={6};keycard={7};enemy={8};enemyDist={9:0.00};prompt={10};wallCenter={11:0.00};" +
                "msg={12};paused={13};frame={14}",
                player.Position.x, player.Position.y, player.Angle * Mathf.Rad2Deg,
                vitals.Health, flashlight.Battery, flashlight.Enabled,
                map.Get(8, 4).Open, context.HasKeycard,
                enemy != null ? enemy.CurrentState.ToString() : "none",
                enemy != null ? enemy.DistanceToPlayer : -1f,
                interaction.Prompt ?? "-", renderer.CenterWallDistance,
                currentMessage ?? "-", paused, Time.frameCount);
        }

        public void DebugTeleport(float x, float y, float angleDegrees)
        {
            player.Teleport(new Vector2(x, y), angleDegrees * Mathf.Deg2Rad);
        }

        public void DebugEnemyTeleport(float x, float y)
        {
            enemy.Teleport(new Vector2(x, y));
        }

        public void DebugSetFlashlight(bool on)
        {
            flashlight.ToggleForDebug(on);
        }

        public void DebugSetBattery(float value)
        {
            flashlight.AddBattery(Mathf.Max(0f, value) - flashlight.Battery);
        }

        public void DebugSetPaused(bool value)
        {
            paused = value;
        }

        public bool DebugMove(float dx, float dy)
        {
            Vector2 target = player.Position + new Vector2(dx, dy);
            if (!player.CanStand(target, map, context.Billboards))
                return false;
            player.Teleport(target, player.Angle);
            return true;
        }

        public string DebugInteract()
        {
            return interaction.InteractNow(player.Position, player.Angle, context);
        }

        public void DebugStep(float seconds)
        {
            Tick(Mathf.Clamp(seconds, 0f, 0.25f), false);
        }

        public string DebugInspectWorld()
        {
            return string.Format("size={0}x{1};doors=5;props={2};fpsTarget={3};buffer={4}x{5}",
                map.Width, map.Height, context.Billboards.Count, Application.targetFrameRate,
                surface.Width, surface.Height);
        }
    }
}
