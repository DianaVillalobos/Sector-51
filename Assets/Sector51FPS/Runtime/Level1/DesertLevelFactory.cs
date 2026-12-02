using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    public enum DesertPropKind
    {
        Antenna,
        RadioTerminal,
        Cactus,
        Rock,
        Wreck,
        Watchtower,
        SecurityCamera,
        Sign,
        Document,
        Battery,
        Keycard,
        Terminal,
        Crate,
        AlarmBeacon,
        BunkerExit,
        Jeep,
        Truck,
        Barrel,
        Sandbags,
        Floodlight,
        Generator,
        Cable,
        CableBox,
        BrokenCamera,
        Toolbox,
        FencePost,
        GuideBeacon,
        GroundArrow,
        TrackDecal,
        SmallRock,
        LargeRock,
        Dune,
        CrackDecal,
        Desk,
        AccessPanel,
        AccessButton
    }

    public sealed class DesertProp
    {
        public string Id;
        public DesertPropKind Kind;
        public Vector2 Position;
        public float Height;
        public float VerticalOffset;
        public float Emissive;
        public bool Blocks;
        public string Label;
        public string SubLabel;
        public int Accent;
    }

    public sealed class CameraDefinition
    {
        public string Id;
        public Vector2 Position;
        public Vector2 Facing;
        public float Range;
        public float FieldOfView;
        public float Sweep;
        public float Phase;
    }

    /// <summary>Logical doors and their position in the objective chain.</summary>
    public static class Level1Layout
    {
        public const int GateX = 25;
        public const int GateY = 11;
        public const int BoothDoorX = 33;
        public const int BoothDoorY = 19;
        public const int SecurityDoorX = 41;
        public const int SecurityDoorY = 23;
        public const int BunkerDoorX = 56;
        public const int BunkerDoorY = 12;

        public const int StageAntenna = 1;
        public const int StagePerimeter = 2;
        public const int StageGate = 3;
        public const int StageBooth = 4;
        public const int StageKeycard = 5;
        public const int StageSecurity = 6;
        public const int StageProtocol = 7;
        public const int StageSequence = 8;
        public const int StageDoorOpen = 9;
        public const int StageComplete = 10;

        public static readonly Vector2 ExitTrigger = new Vector2(56.5f, 6.0f);
        public static readonly Vector2 PerimeterKeycardPosition = new Vector2(22.2f, 6.4f);
        public static readonly Vector2 GatePanelPosition = new Vector2(24.1f, 11.6f);
        public static readonly Vector2 MainKeycardPosition = new Vector2(33.6f, 24.6f);
        public static readonly Vector2 SecurityPanelPosition = new Vector2(39.7f, 22.3f);
        public static readonly Vector2 ProtocolPosition = new Vector2(49.8f, 15.2f);
        public static readonly Vector2 FinalPanelPosition = new Vector2(54.7f, 13.2f);
        public static readonly Vector2 ButtonAPosition = new Vector2(51.6f, 16.4f);
        public static readonly Vector2 ButtonBPosition = new Vector2(53.0f, 16.4f);
        public static readonly Vector2 ButtonCPosition = new Vector2(54.4f, 16.4f);
        public static readonly Vector2 SafeSpotAPosition = new Vector2(37.0f, 16.5f);
        public static readonly Vector2 SafeSpotBPosition = new Vector2(48.5f, 18.2f);
        public static readonly Vector2 SafeSpotCPosition = new Vector2(43.0f, 28.2f);
    }

    public sealed class Level1BuildResult
    {
        public GridMap Map;
        public Vector2 PlayerSpawn;
        public float PlayerAngle;
        public readonly List<DesertProp> Props = new List<DesertProp>();
        public readonly List<LightSource> Lights = new List<LightSource>();
        public readonly List<CameraDefinition> Cameras = new List<CameraDefinition>();
    }

    /// <summary>
    /// Level 1 area layout. Pure 2D data: sand, fence, rooms, lights and billboard placements.
    /// The route is a single readable path: desert -> perimeter -> guard post -> underground entrance.
    /// The test chamber factory is left untouched.
    /// </summary>
    public static class DesertLevelFactory
    {
        public static Level1BuildResult Create()
        {
            const int width = 64;
            const int height = 48;
            GridMap map = new GridMap(width, height);
            Level1BuildResult result = new Level1BuildResult { Map = map };

            // ---------------------------------------------------------------
            // ZONE 1 - Arrival. A wide starting pocket narrows into a marked
            // service road and an antenna turnout, with no alternate branches.
            // ---------------------------------------------------------------
            Carve(map, 2, 5, 9, 17, 0);
            Carve(map, 9, 8, 24, 13, 1);
            Carve(map, 13, 13, 21, 18, 1);
            Carve(map, 21, 5, 24, 8, 1); // small access kiosk beside the gate

            // The perimeter is one continuous fence. The gate is the only way in.
            FenceLine(map, 25, 2, 30, true);
            SetDoor(map, result, Level1Layout.GateX, Level1Layout.GateY);

            // ---------------------------------------------------------------
            // ZONE 2 - Military perimeter. A broad, fenced checkpoint yard.
            // ---------------------------------------------------------------
            Carve(map, 26, 7, 31, 15, 1);
            Carve(map, 31, 7, 41, 14, 1);
            Carve(map, 31, 14, 35, 19, 1);
            Carve(map, 36, 15, 38, 17, 1); // safe alcove outside the first camera sweep

            // ---------------------------------------------------------------
            // ZONE 3 - Guard post. One office with two doors: the outer door
            // opens after perimeter authorization; the security door needs the
            // main keycard and the code in the dossier.
            // ---------------------------------------------------------------
            BuildRoom(map, 30, 19, 41, 27, 3);
            Carve(map, 31, 20, 40, 26, 0);
            SetDoor(map, result, Level1Layout.BoothDoorX, Level1Layout.BoothDoorY);
            SetScreen(map, result, 40, 21);
            SetScreen(map, result, 40, 25);
            SetDoor(map, result, Level1Layout.SecurityDoorX, Level1Layout.SecurityDoorY);

            // ---------------------------------------------------------------
            // ZONE 4 - Final approach and underground entrance. A short service
            // corridor leads to a floodlit courtyard and the sealed complex door.
            // ---------------------------------------------------------------
            Carve(map, 42, 22, 45, 25, 1);
            Carve(map, 42, 26, 44, 29, 1); // safe nook after the security door
            Carve(map, 44, 15, 47, 25, 1);
            Carve(map, 47, 12, 60, 19, 1);
            BuildRoom(map, 51, 3, 61, 12, 3);
            Carve(map, 52, 4, 60, 11, 0);
            SetDoor(map, result, Level1Layout.BunkerDoorX, Level1Layout.BunkerDoorY);
            SetAlarmWall(map, result, 52, 4);
            SetAlarmWall(map, result, 60, 4);
            SetAlarmWall(map, result, 51, 8);
            SetAlarmWall(map, result, 61, 8);

            // Static cover shapes keep the outdoor areas readable without creating
            // hidden routes. They are all on the edges of the main path.
            map.Set(12, 8, TileKind.Wall, 0);
            map.Set(19, 13, TileKind.Wall, 0);
            map.Set(30, 8, TileKind.Wall, 0);
            map.Set(39, 12, TileKind.Wall, 0);
            map.Set(46, 17, TileKind.Wall, 0);
            map.Set(58, 14, TileKind.Wall, 0);

            result.PlayerSpawn = new Vector2(5.5f, 10.5f);
            result.PlayerAngle = 0f;

            // --- ZONE 1: desert landmarks, first radio and perimeter clue. ---
            AddProp(result, "antenna_01", DesertPropKind.Antenna, 18.5f, 17.2f, 1.62f, 0f, 0.18f);
            AddProp(result, "antenna_console", DesertPropKind.RadioTerminal, 17.2f, 16.9f, 0.74f, 0f, 0.30f);
            AddProp(result, "radio_start", DesertPropKind.RadioTerminal, 6.4f, 14.8f, 0.66f, 0f, 0.22f);
            AddSign(result, "sign_start", 6.5f, 10.5f, "SECTOR 01", "ACCESO RESTRINGIDO", 0);
            AddSign(result, "sign_antenna", 14.5f, 14.2f, "ANTENA 51", "SENAL ACTIVA", 2);
            AddSign(result, "sign_perimeter", 23.2f, 9.6f, "PERIMETRO", "CONTROL DE ACCESO", 1);

            AddProp(result, "keycard_perimeter", DesertPropKind.Keycard,
                Level1Layout.PerimeterKeycardPosition, 0.14f, 0.03f, 0.30f);
            AddProp(result, "document_perimeter_code", DesertPropKind.Document, 23.1f, 7.3f,
                0.2f, 0.02f, 0.14f);
            AddProp(result, "gate_panel", DesertPropKind.AccessPanel,
                Level1Layout.GatePanelPosition, 0.66f, 0f, 0.26f);

            AddProp(result, "wreck_01", DesertPropKind.Wreck, 4.5f, 15.5f, 0.62f, 0f, 0f, false);
            AddProp(result, "wreck_02", DesertPropKind.Wreck, 11.2f, 12.3f, 0.55f, 0f, 0f, false);
            AddProp(result, "jeep_01", DesertPropKind.Jeep, 7.0f, 7.0f, 0.62f, 0f, 0f, false);
            AddProp(result, "tower_01", DesertPropKind.Watchtower, 20.0f, 17.8f, 1.8f, 0f, 0.08f);
            AddProp(result, "tower_02", DesertPropKind.Watchtower, 40.5f, 8.2f, 1.8f, 0f, 0.08f);
            AddProp(result, "tower_03", DesertPropKind.Watchtower, 58.5f, 19.2f, 1.8f, 0f, 0.08f);
            AddProp(result, "floodlight_01", DesertPropKind.Floodlight, 24.2f, 14.0f, 1.35f, 0f, 0.14f);
            AddProp(result, "floodlight_02", DesertPropKind.Floodlight, 26.5f, 7.2f, 1.35f, 0f, 0.14f);
            AddProp(result, "floodlight_03", DesertPropKind.Floodlight, 40.5f, 13.5f, 1.35f, 0f, 0.14f);
            AddProp(result, "floodlight_04", DesertPropKind.Floodlight, 56.5f, 13.2f, 1.35f, 0f, 0.16f);
            AddProp(result, "alarm_01", DesertPropKind.AlarmBeacon, 30.6f, 14.4f, 0.35f, 0.62f, 0.28f);
            AddProp(result, "alarm_02", DesertPropKind.AlarmBeacon, 55.8f, 18.4f, 0.35f, 0.62f, 0.28f);
            AddProp(result, "broken_camera_01", DesertPropKind.BrokenCamera, 14.0f, 13.4f, 0.28f, 0.55f, 0.05f);
            AddProp(result, "broken_camera_02", DesertPropKind.BrokenCamera, 30.0f, 16.8f, 0.28f, 0.55f, 0.05f);

            AddProp(result, "battery_desert", DesertPropKind.Battery, 6.8f, 8.0f, 0.16f, 0.02f, 0.32f);
            AddProp(result, "battery_perimeter", DesertPropKind.Battery, 30.2f, 9.5f, 0.16f, 0.02f, 0.32f);
            AddProp(result, "document_desert", DesertPropKind.Document, 8.0f, 15.5f, 0.2f, 0.02f, 0.12f);

            // --- ZONE 2: checkpoint, perimeter log and surveillance. ---
            AddSign(result, "sign_control", 27.2f, 13.8f, "CONTROL DE ACCESO", "PUESTO 07", 2);
            AddSign(result, "sign_surveillance", 39.0f, 13.8f, "ZONA VIGILADA", "CAMARAS ACTIVAS", 1);
            AddSign(result, "sign_safe_a", 37.0f, 15.2f, "ZONA SEGURA", "ESPERE AQUI", 3);
            AddProp(result, "sandbags_safe_a", DesertPropKind.Sandbags,
                Level1Layout.SafeSpotAPosition, 0.3f, 0f, 0f);
            AddProp(result, "document_perimeter_log", DesertPropKind.Document, 27.6f, 8.2f,
                0.2f, 0.02f, 0.14f);
            AddProp(result, "perimeter_radio", DesertPropKind.RadioTerminal, 26.9f, 14.4f,
                0.66f, 0f, 0.22f);
            AddProp(result, "sandbags_01", DesertPropKind.Sandbags, 27.0f, 12.0f, 0.3f, 0f, 0f);
            AddProp(result, "sandbags_02", DesertPropKind.Sandbags, 32.0f, 8.0f, 0.3f, 0f, 0f);
            AddProp(result, "sandbags_03", DesertPropKind.Sandbags, 39.0f, 10.0f, 0.3f, 0f, 0f);
            AddProp(result, "barrel_01", DesertPropKind.Barrel, 28.2f, 7.8f, 0.36f, 0f, 0.02f);
            AddProp(result, "barrel_02", DesertPropKind.Barrel, 40.0f, 9.0f, 0.36f, 0f, 0.02f);
            AddProp(result, "crate_a", DesertPropKind.Crate, 38.2f, 8.0f, 0.55f, 0f, 0f, false);
            AddProp(result, "crate_b", DesertPropKind.Crate, 40.0f, 14.0f, 0.52f, 0f, 0f, false);
            AddProp(result, "wreck_03", DesertPropKind.Wreck, 29.5f, 9.0f, 0.58f, 0f, 0f, false);
            AddProp(result, "toolbox_01", DesertPropKind.Toolbox, 33.0f, 9.5f, 0.24f, 0.02f, 0.08f);

            // --- ZONE 3: guard post office. ---
            AddSign(result, "sign_booth", 33.0f, 17.7f, "PUESTO DE VIGILANCIA", "OFICINA 07", 2);
            AddSign(result, "sign_security", 39.9f, 21.0f, "PUERTA DE SEGURIDAD", "AUTORIZACION", 1);
            AddProp(result, "keycard_main", DesertPropKind.Keycard,
                Level1Layout.MainKeycardPosition, 0.14f, 0.03f, 0.30f);
            AddProp(result, "terminal_security", DesertPropKind.Terminal, 38.0f, 24.0f,
                0.74f, 0f, 0.26f);
            AddProp(result, "desk_a", DesertPropKind.Desk, 35.8f, 21.8f, 0.42f, 0.02f, 0.04f);
            AddProp(result, "desk_b", DesertPropKind.Desk, 38.2f, 21.8f, 0.42f, 0.02f, 0.04f);
            AddProp(result, "desk_c", DesertPropKind.Desk, 36.0f, 25.7f, 0.42f, 0.02f, 0.04f);
            AddProp(result, "crt_a", DesertPropKind.Terminal, 35.8f, 22.6f, 0.62f, 0.38f, 0.22f);
            AddProp(result, "crt_b", DesertPropKind.Terminal, 38.2f, 22.6f, 0.62f, 0.38f, 0.22f);
            AddProp(result, "radio_booth", DesertPropKind.RadioTerminal, 35.0f, 25.8f,
                0.66f, 0f, 0.22f);
            AddProp(result, "document_workers", DesertPropKind.Document, 39.0f, 25.6f,
                0.2f, 0.02f, 0.14f);
            AddProp(result, "battery_booth", DesertPropKind.Battery, 32.0f, 21.0f,
                0.16f, 0.02f, 0.32f);
            AddProp(result, "security_panel", DesertPropKind.AccessPanel,
                Level1Layout.SecurityPanelPosition, 0.66f, 0f, 0.26f);
            AddProp(result, "booth_locker", DesertPropKind.Crate, 40.0f, 26.4f, 0.52f, 0f, 0.08f, false);
            AddProp(result, "booth_lockbox", DesertPropKind.Toolbox, 32.0f, 23.6f, 0.24f, 0.02f, 0.08f);
            AddProp(result, "battery_corridor", DesertPropKind.Battery, 46.0f, 20.5f,
                0.16f, 0.02f, 0.32f);

            // --- ZONE 4: final checkpoint, protocol and sealed doorway. ---
            AddSign(result, "sign_corridor", 44.6f, 24.8f, "SALIDA", "SUBNIVEL 51", 1);
            AddSign(result, "sign_safe_c", 43.0f, 25.7f, "ZONA SEGURA", "ESPERE AQUI", 3);
            AddProp(result, "crate_safe_c", DesertPropKind.Crate,
                Level1Layout.SafeSpotCPosition, 0.5f, 0f, 0f, false);
            AddSign(result, "sign_final", 52.0f, 13.0f, "ENTRADA AL COMPLEJO", "NIVEL -2", 1);
            AddSign(result, "sign_protocol", 49.0f, 16.6f, "PROTOCOLO DE APERTURA", "LEER REGISTRO", 0);
            AddSign(result, "sign_safe_b", 48.6f, 17.4f, "ZONA SEGURA", "ESPERE AQUI", 3);
            AddProp(result, "sandbags_safe_b", DesertPropKind.Sandbags,
                Level1Layout.SafeSpotBPosition, 0.3f, 0f, 0f);
            AddProp(result, "document_protocol", DesertPropKind.Document,
                Level1Layout.ProtocolPosition, 0.2f, 0.02f, 0.16f);
            AddProp(result, "final_radio", DesertPropKind.RadioTerminal, 48.2f, 17.2f,
                0.66f, 0f, 0.24f);
            AddProp(result, "button_a", DesertPropKind.AccessButton,
                Level1Layout.ButtonAPosition, 0.36f, 0f, 0.30f);
            AddProp(result, "button_b", DesertPropKind.AccessButton,
                Level1Layout.ButtonBPosition, 0.36f, 0f, 0.30f);
            AddProp(result, "button_c", DesertPropKind.AccessButton,
                Level1Layout.ButtonCPosition, 0.36f, 0f, 0.30f);
            SetButtonArt(result, "button_a", "A", 2);
            SetButtonArt(result, "button_b", "B", 0);
            SetButtonArt(result, "button_c", "C", 1);

            AddProp(result, "final_panel", DesertPropKind.AccessPanel,
                Level1Layout.FinalPanelPosition, 0.72f, 0f, 0.28f);
            AddProp(result, "truck_final", DesertPropKind.Truck, 58.0f, 17.5f, 0.8f, 0f, 0f, false);
            AddProp(result, "crate_c", DesertPropKind.Crate, 57.4f, 13.5f, 0.55f, 0f, 0f, false);
            AddProp(result, "crate_d", DesertPropKind.Crate, 59.0f, 15.5f, 0.5f, 0f, 0f, false);
            AddProp(result, "barrel_03", DesertPropKind.Barrel, 56.5f, 18.4f, 0.36f, 0f, 0.02f);
            AddProp(result, "barrel_04", DesertPropKind.Barrel, 58.8f, 12.8f, 0.36f, 0f, 0.02f);
            AddProp(result, "sandbags_04", DesertPropKind.Sandbags, 50.5f, 18.5f, 0.3f, 0f, 0f);
            AddProp(result, "crack_04", DesertPropKind.CrackDecal, 54.0f, 15.0f, 0.42f, -0.44f, 0f);

            // --- Underground transition room (still Level 1; not the lab). ---
            AddProp(result, "bunker_exit", DesertPropKind.BunkerExit,
                Level1Layout.ExitTrigger, 0.9f, 0f, 0.26f);
            AddProp(result, "document_bunker", DesertPropKind.Document, 54.6f, 9.5f,
                0.2f, 0.02f, 0.14f);
            AddSign(result, "sign_lab", 59.0f, 6.5f, "SUBNIVEL 51", "NIVEL -2", 1);
            AddProp(result, "battery_deep", DesertPropKind.Battery, 57.8f, 4.8f,
                0.16f, 0.02f, 0.32f);
            AddProp(result, "bunker_crate", DesertPropKind.Crate, 52.5f, 5.0f, 0.5f, 0f, 0f, false);

            // --- Optional desert dressing; it frames the route without hiding it. ---
            AddProp(result, "wreck_04", DesertPropKind.Wreck, 12.5f, 8.2f, 0.55f, 0f, 0f, false);
            AddProp(result, "cactus_01", DesertPropKind.Cactus, 3.5f, 16.5f, 0.55f);
            AddProp(result, "cactus_02", DesertPropKind.Cactus, 8.5f, 6.5f, 0.5f);
            AddProp(result, "cactus_03", DesertPropKind.Cactus, 13.5f, 17.5f, 0.52f);
            AddProp(result, "cactus_04", DesertPropKind.Cactus, 20.5f, 6.0f, 0.5f);
            AddProp(result, "cactus_05", DesertPropKind.Cactus, 39.0f, 17.5f, 0.5f);
            AddProp(result, "cactus_06", DesertPropKind.Cactus, 51.5f, 18.5f, 0.5f);
            AddProp(result, "rock_01", DesertPropKind.Rock, 3.5f, 13.0f, 0.42f);
            AddProp(result, "rock_02", DesertPropKind.Rock, 12.2f, 9.5f, 0.46f);
            AddProp(result, "rock_03", DesertPropKind.Rock, 18.5f, 13.2f, 0.44f);
            AddProp(result, "rock_04", DesertPropKind.Rock, 33.5f, 7.8f, 0.4f);
            AddProp(result, "rock_05", DesertPropKind.Rock, 43.5f, 23.5f, 0.45f);
            AddProp(result, "rock_06", DesertPropKind.Rock, 55.0f, 11.5f, 0.45f);
            AddProp(result, "dune_01", DesertPropKind.Dune, 4.5f, 6.5f, 0.5f, -0.42f, 0f);
            AddProp(result, "dune_02", DesertPropKind.Dune, 16.5f, 9.5f, 0.48f, -0.42f, 0f);
            AddProp(result, "dune_03", DesertPropKind.Dune, 32.5f, 12.8f, 0.46f, -0.42f, 0f);
            AddProp(result, "dune_04", DesertPropKind.Dune, 48.5f, 13.5f, 0.48f, -0.42f, 0f);
            AddProp(result, "smallrock_01", DesertPropKind.SmallRock, 10.5f, 6.5f, 0.2f, -0.14f, 0f);
            AddProp(result, "smallrock_02", DesertPropKind.SmallRock, 21.5f, 10.5f, 0.2f, -0.14f, 0f);
            AddProp(result, "smallrock_03", DesertPropKind.SmallRock, 34.5f, 13.5f, 0.2f, -0.14f, 0f);
            AddProp(result, "smallrock_04", DesertPropKind.SmallRock, 46.5f, 20.5f, 0.2f, -0.14f, 0f);
            AddProp(result, "large_rock_01", DesertPropKind.LargeRock, 3.5f, 8.5f, 0.4f, 0f, 0f);
            AddProp(result, "large_rock_02", DesertPropKind.LargeRock, 37.5f, 11.5f, 0.42f, 0f, 0f);
            AddProp(result, "large_rock_03", DesertPropKind.LargeRock, 57.5f, 17.8f, 0.4f, 0f, 0f);
            AddProp(result, "crack_01", DesertPropKind.CrackDecal, 20.5f, 11.5f, 0.42f, -0.44f, 0f);
            AddProp(result, "crack_02", DesertPropKind.CrackDecal, 32.5f, 11.5f, 0.42f, -0.44f, 0f);
            AddProp(result, "crack_03", DesertPropKind.CrackDecal, 45.5f, 21.5f, 0.42f, -0.44f, 0f);

            // --- Painted route markers, tyre ruts and pulsing guide beacons. ---
            AddProp(result, "arrow_01", DesertPropKind.GroundArrow, 7.5f, 10.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_02", DesertPropKind.GroundArrow, 14.5f, 11.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_03", DesertPropKind.GroundArrow, 20.5f, 11.0f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_04", DesertPropKind.GroundArrow, 27.0f, 12.0f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_05", DesertPropKind.GroundArrow, 33.0f, 14.8f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_06", DesertPropKind.GroundArrow, 44.5f, 23.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_07", DesertPropKind.GroundArrow, 47.5f, 16.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_08", DesertPropKind.GroundArrow, 53.0f, 14.0f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "tracks_01", DesertPropKind.TrackDecal, 10.5f, 14.5f, 0.38f, -0.42f, 0.02f);
            AddProp(result, "tracks_02", DesertPropKind.TrackDecal, 29.0f, 13.2f, 0.38f, -0.42f, 0.02f);
            AddProp(result, "tracks_03", DesertPropKind.TrackDecal, 48.5f, 15.5f, 0.38f, -0.42f, 0.02f);
            AddProp(result, "guide_01", DesertPropKind.GuideBeacon, 9.5f, 11.5f, 0.34f, 0f, 0.32f);
            AddProp(result, "guide_02", DesertPropKind.GuideBeacon, 20.8f, 12.4f, 0.34f, 0f, 0.32f);
            AddProp(result, "guide_03", DesertPropKind.GuideBeacon, 26.8f, 12.5f, 0.34f, 0f, 0.32f);
            AddProp(result, "guide_04", DesertPropKind.GuideBeacon, 32.8f, 14.8f, 0.34f, 0f, 0.32f);
            AddProp(result, "guide_05", DesertPropKind.GuideBeacon, 42.8f, 23.8f, 0.34f, 0f, 0.32f);
            AddProp(result, "guide_06", DesertPropKind.GuideBeacon, 46.8f, 17.5f, 0.34f, 0f, 0.32f);
            AddProp(result, "guide_07", DesertPropKind.GuideBeacon, 52.8f, 14.5f, 0.34f, 0f, 0.32f);
            AddProp(result, "fencepost_01", DesertPropKind.FencePost, 25.0f, 9.5f, 0.5f, 0f, 0.02f);
            AddProp(result, "fencepost_02", DesertPropKind.FencePost, 25.0f, 7.5f, 0.5f, 0f, 0.02f);
            AddProp(result, "fencepost_03", DesertPropKind.FencePost, 25.0f, 13.5f, 0.5f, 0f, 0.02f);
            AddProp(result, "fencepost_04", DesertPropKind.FencePost, 25.0f, 15.5f, 0.5f, 0f, 0.02f);
            AddProp(result, "fencepost_05", DesertPropKind.FencePost, 25.0f, 17.5f, 0.5f, 0f, 0.02f);

            // Static lighting: cold night pools, amber checkpoints and red camera zones.
            result.Lights.Add(new LightSource(7.0f, 11.0f, 10f, 0.14f, false, true));
            result.Lights.Add(new LightSource(15.0f, 11.0f, 9f, 0.13f, false, true));
            result.Lights.Add(new LightSource(18.5f, 16.0f, 5f, 0.26f, true));
            result.Lights.Add(new LightSource(22.5f, 6.8f, 3.5f, 0.22f, false));
            result.Lights.Add(new LightSource(25.5f, 11.5f, 4.2f, 0.34f, true));
            result.Lights.Add(new LightSource(29.0f, 11.0f, 8f, 0.16f, false, true));
            result.Lights.Add(new LightSource(36.0f, 10.0f, 4f, 0.25f, true));
            result.Lights.Add(new LightSource(33.0f, 16.5f, 5f, 0.20f, false, true));
            result.Lights.Add(new LightSource(40.0f, 13.0f, 5f, 0.18f, false, true));
            result.Lights.Add(new LightSource(33.0f, 22.0f, 5f, 0.22f, false));
            result.Lights.Add(new LightSource(38.0f, 24.0f, 4f, 0.28f, false));
            result.Lights.Add(new LightSource(41.5f, 23.5f, 3.5f, 0.20f, true));
            result.Lights.Add(new LightSource(44.0f, 20.0f, 6f, 0.16f, false, true));
            result.Lights.Add(new LightSource(47.0f, 16.0f, 5f, 0.16f, false, true));
            result.Lights.Add(new LightSource(50.0f, 16.0f, 8f, 0.18f, false, true));
            result.Lights.Add(new LightSource(55.0f, 16.0f, 7f, 0.18f, true));
            result.Lights.Add(new LightSource(56.0f, 12.5f, 4.8f, 0.32f, true));
            result.Lights.Add(new LightSource(53.0f, 18.6f, 4f, 0.25f, true));
            result.Lights.Add(new LightSource(56.5f, 6.0f, 4f, 0.20f, true));
            result.Lights.Add(new LightSource(54.5f, 9.5f, 3f, 0.16f, false, true));

            // Sweeping surveillance cameras. Their cones are drawn on the floor by
            // the renderer, so the player can read the safe window before moving.
            result.Cameras.Add(new CameraDefinition
            {
                Id = "cam_01",
                Position = new Vector2(36.0f, 10.0f),
                Facing = new Vector2(-1f, 0f),
                Range = 9f,
                FieldOfView = 58f,
                Sweep = 34f,
                Phase = 0.4f
            });
            result.Cameras.Add(new CameraDefinition
            {
                Id = "cam_02",
                Position = new Vector2(38.0f, 15.0f),
                Facing = new Vector2(0f, -1f),
                Range = 6.5f,
                FieldOfView = 55f,
                Sweep = 36f,
                Phase = 2.1f
            });
            result.Cameras.Add(new CameraDefinition
            {
                Id = "cam_03",
                Position = new Vector2(44.2f, 20.2f),
                Facing = new Vector2(0f, -1f),
                Range = 6f,
                FieldOfView = 55f,
                Sweep = 36f,
                Phase = 1.1f
            });
            result.Cameras.Add(new CameraDefinition
            {
                Id = "cam_04",
                Position = new Vector2(50.5f, 18.5f),
                Facing = new Vector2(0f, -1f),
                Range = 8f,
                FieldOfView = 60f,
                Sweep = 48f,
                Phase = 3.2f
            });

            return result;
        }

        private static void SetButtonArt(Level1BuildResult result, string id, string label, int accent)
        {
            for (int i = 0; i < result.Props.Count; i++)
            {
                DesertProp prop = result.Props[i];
                if (prop.Id != id)
                    continue;
                prop.Label = label;
                prop.Accent = accent;
                return;
            }
        }

        private static void AddSign(Level1BuildResult result, string id, float x, float y,
            string line1, string line2, int accent)
        {
            AddProp(result, id, DesertPropKind.Sign, x, y, 0.5f, 0f, 0.12f);
            DesertProp prop = result.Props[result.Props.Count - 1];
            prop.Label = line1;
            prop.SubLabel = line2;
            prop.Accent = accent;
        }

        private static void AddProp(Level1BuildResult result, string id, DesertPropKind kind,
            float x, float y, float height, float verticalOffset = 0f, float emissive = 0f, bool blocks = false)
        {
            result.Props.Add(new DesertProp
            {
                Id = id,
                Kind = kind,
                Position = new Vector2(x, y),
                Height = height,
                VerticalOffset = verticalOffset,
                Emissive = emissive,
                Blocks = blocks
            });
        }

        private static void AddProp(Level1BuildResult result, string id, DesertPropKind kind,
            Vector2 position, float height, float verticalOffset = 0f, float emissive = 0f, bool blocks = false)
        {
            AddProp(result, id, kind, position.x, position.y, height, verticalOffset, emissive, blocks);
        }

        private static void Carve(GridMap map, int x0, int y0, int x1, int y1, int variant)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    map.Set(x, y, TileKind.Floor, variant);
        }

        private static void BuildRoom(GridMap map, int x0, int y0, int x1, int y1, int variant)
        {
            for (int x = x0; x <= x1; x++)
            {
                map.Set(x, y0, TileKind.Wall, variant);
                map.Set(x, y1, TileKind.Wall, variant);
            }
            for (int y = y0; y <= y1; y++)
            {
                map.Set(x0, y, TileKind.Wall, variant);
                map.Set(x1, y, TileKind.Wall, variant);
            }
        }

        private static void FenceLine(GridMap map, int fixedValue, int from, int to, bool vertical)
        {
            for (int i = from; i <= to; i++)
            {
                if (vertical) map.Set(fixedValue, i, TileKind.Wall, 1);
                else map.Set(i, fixedValue, TileKind.Wall, 1);
            }
        }

        private static void SetDoor(GridMap map, Level1BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.Door, 0, false);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 2.2f, 0.2f, true));
        }

        private static void SetScreen(GridMap map, Level1BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.ScreenWall, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3f, 0.22f, false));
        }

        private static void SetAlarmWall(GridMap map, Level1BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.EmergencyLight, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3.6f, 0.3f, true));
        }
    }
}
