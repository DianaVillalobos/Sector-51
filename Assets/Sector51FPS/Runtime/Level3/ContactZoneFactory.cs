using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    public enum ContactPropKind
    {
        Terminal,
        Document,
        Battery,
        Crate,
        Barrel,
        Desk,
        Sign,
        AccessPanel,
        Generator,
        CableBox,
        DoorLamp,
        AlarmBeacon,
        SecurityCamera,
        GuideBeacon,
        GroundArrow,
        CrackedFloor,
        Sandbags,
        Stela,
        Resonator,
        CentralStructure,
        CrystalSample,
        Rubble
    }

    public sealed class ContactProp
    {
        public string Id;
        public ContactPropKind Kind;
        public Vector2 Position;
        public float Height;
        public float VerticalOffset;
        public float Emissive;
        public bool Blocks;
        public string Label;
        public string SubLabel;
        public int Accent;
        public int Variant;
    }

    public static class Level3Layout
    {
        public const int EntryDoorX = 9; public const int EntryDoorY = 25;
        public const int BioDoorX = 16; public const int BioDoorY = 30;
        public const int BioHiddenDoorX = 15; public const int BioHiddenDoorY = 40;
        public const int ShortcutNorthDoorX = 31; public const int ShortcutNorthDoorY = 34;
        public const int TelemetryDoorX = 16; public const int TelemetryDoorY = 20;
        public const int VaultDoorX = 26; public const int VaultDoorY = 12;
        public const int VaultShortcutDoorX = 31; public const int VaultShortcutDoorY = 13;
        public const int SanctumDoorX = 41; public const int SanctumDoorY = 25;

        public const int StageArrival = 0;
        public const int StageTelemetryPower = 1; // Checkpoint 1
        public const int StageVaultCore = 2;
        public const int StageSanctumOpen = 3;    // Checkpoint 2
        public const int StagePylonsReady = 4;
        public const int StageComplete = 5;
    }

    public sealed class Level3BuildResult
    {
        public GridMap Map;
        public Vector2 PlayerSpawn;
        public float PlayerAngle;
        public readonly List<ContactProp> Props = new List<ContactProp>();
        public readonly List<LightSource> Lights = new List<LightSource>();
        public readonly List<CameraDefinition> Cameras = new List<CameraDefinition>();
    }

    /// <summary>
    /// Level 3 (Zona de Contacto) layout: 72x52 hybrid human/alien subterranean complex
    /// with looping research wings, blocked cave-ins, hidden transmissions, 4 glyph stelae,
    /// and the monumental Central Structure chamber.
    /// </summary>
    public static class ContactZoneFactory
    {
        public static Level3BuildResult Create()
        {
            const int width = 72;
            const int height = 52;
            GridMap map = new GridMap(width, height);
            Level3BuildResult result = new Level3BuildResult { Map = map };

            // Zone 0: Entry shaft & connecting corridor
            BuildRoom(map, 1, 22, 9, 28, 0); Carve(map, 2, 23, 8, 27, 0);
            BuildRoom(map, 9, 23, 12, 27, 0); Carve(map, 10, 24, 11, 26, 0);

            // Zone 1: Excavation hub + collapsed tunnel stub (blocked route #1)
            BuildRoom(map, 12, 20, 21, 30, 0); Carve(map, 13, 21, 20, 29, 0);
            BuildRoom(map, 21, 23, 23, 27, 2); Carve(map, 22, 24, 22, 26, 0);

            // Zone 2: North Wing — Bio-Containment, Hidden Alcove, North Monolith Chamber
            BuildRoom(map, 14, 30, 18, 33, 2); Carve(map, 15, 31, 17, 32, 0);
            BuildRoom(map, 12, 33, 21, 40, 2); Carve(map, 13, 34, 20, 39, 0);
            BuildRoom(map, 12, 40, 17, 46, 1); Carve(map, 13, 41, 16, 45, 0);
            BuildRoom(map, 21, 35, 24, 38, 1); Carve(map, 22, 36, 23, 37, 0);
            BuildRoom(map, 24, 34, 36, 47, 1); Carve(map, 25, 35, 35, 46, 0);

            // Zone 3: South Wing — Telemetry, Vault Corridor, Sealed Vault
            BuildRoom(map, 14, 17, 18, 20, 2); Carve(map, 15, 18, 17, 19, 0);
            BuildRoom(map, 12, 9, 23, 17, 2); Carve(map, 13, 10, 22, 16, 0);
            BuildRoom(map, 23, 10, 26, 14, 2); Carve(map, 24, 11, 25, 13, 0);
            BuildRoom(map, 26, 4, 36, 13, 3); Carve(map, 27, 5, 35, 12, 0);

            // Zone 4: Deep Excavation, North-South Connectors, Hidden Fissure, South Shrine
            BuildRoom(map, 29, 30, 33, 34, 1); Carve(map, 30, 31, 32, 33, 0);
            BuildRoom(map, 24, 20, 41, 30, 1); Carve(map, 25, 21, 40, 29, 0);
            BuildRoom(map, 25, 14, 29, 20, 1); Carve(map, 26, 15, 28, 19, 0);
            BuildRoom(map, 30, 13, 40, 20, 3); Carve(map, 31, 14, 39, 19, 0);

            // Zone 5: Monumental Central Chamber (La Estructura Central)
            BuildRoom(map, 41, 13, 68, 39, 3); Carve(map, 42, 14, 67, 38, 0);
            BuildPillar(map, 48, 30, 49, 31, 1);
            BuildPillar(map, 48, 19, 49, 20, 1);
            BuildPillar(map, 60, 30, 61, 31, 3);
            BuildPillar(map, 60, 19, 61, 20, 3);

            // Open archways and place framed doors AFTER all rooms are built
            SetDoor(map, result, Level3Layout.EntryDoorX, Level3Layout.EntryDoorY);
            map.Set(12, 25, TileKind.Floor, 0);
            map.Set(21, 25, TileKind.Floor, 0); // leads into collapsed rubble stub
            SetDoor(map, result, Level3Layout.BioDoorX, Level3Layout.BioDoorY);
            map.Set(16, 33, TileKind.Floor, 0);
            SetDoor(map, result, Level3Layout.BioHiddenDoorX, Level3Layout.BioHiddenDoorY);
            map.Set(21, 36, TileKind.Floor, 0);
            map.Set(24, 36, TileKind.Floor, 0);
            SetDoor(map, result, Level3Layout.ShortcutNorthDoorX, Level3Layout.ShortcutNorthDoorY);
            map.Set(31, 30, TileKind.Floor, 0);
            SetDoor(map, result, Level3Layout.TelemetryDoorX, Level3Layout.TelemetryDoorY);
            map.Set(16, 17, TileKind.Floor, 0);
            map.Set(23, 12, TileKind.Floor, 0);
            SetDoor(map, result, Level3Layout.VaultDoorX, Level3Layout.VaultDoorY);
            SetDoor(map, result, Level3Layout.VaultShortcutDoorX, Level3Layout.VaultShortcutDoorY);
            map.Set(27, 20, TileKind.Floor, 0);
            map.Set(35, 20, TileKind.Floor, 0);
            SetDoor(map, result, Level3Layout.SanctumDoorX, Level3Layout.SanctumDoorY);

            // Wall screens & emergency panels on verified solid walls
            SetAlarmWall(map, result, 9, 24);
            SetAlarmWall(map, result, 9, 26);
            SetScreen(map, result, 12, 22);
            SetScreen(map, result, 21, 28);
            SetScreen(map, result, 20, 40);
            SetAlarmWall(map, result, 24, 42);
            SetScreen(map, result, 12, 13);
            SetAlarmWall(map, result, 36, 8);
            SetScreen(map, result, 41, 22);
            SetAlarmWall(map, result, 41, 28);
            SetAlarmWall(map, result, 68, 26);
            SetAlarmWall(map, result, 55, 13);
            SetAlarmWall(map, result, 55, 39);

            result.PlayerSpawn = new Vector2(3.5f, 25.5f);
            result.PlayerAngle = 0f;

            // Zone 0: Arrival
            AddSign(result, "sign_entry", 5.2f, 27.3f, "ZONA DE CONTACTO", "SUBNIVEL -3", 2);
            AddProp(result, "radio_entry", ContactPropKind.Terminal, 7.3f, 27.2f, 0.66f, 0f, 0.24f);
            AddProp(result, "doc_entry", ContactPropKind.Document, 5.5f, 23.6f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "battery_entry", ContactPropKind.Battery, 3.2f, 27.2f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "crate_entry", ContactPropKind.Crate, 2.8f, 23.8f, 0.5f, 0f, 0f);
            AddProp(result, "guide_entry", ContactPropKind.GuideBeacon, 10.8f, 25.5f, 0.34f, 0f, 0.30f);

            // Zone 1: Excavation Hub & Rubble Blocked Route
            AddSign(result, "sign_hub_bio", 15.2f, 29.2f, "ALA NORTE", "BIO-CONTENCION", 2);
            AddSign(result, "sign_hub_tel", 15.2f, 21.3f, "ALA SUR", "TELEMETRIA", 0);
            AddSign(result, "sign_rubble", 20.2f, 26.6f, "TUNEL COLAPSADO", "BUSCA DESVIO", 1);
            AddProp(result, "rubble_hub", ContactPropKind.Rubble, 22.4f, 25.5f, 0.88f, 0f, 0.04f, true);
            AddProp(result, "terminal_hub", ContactPropKind.Terminal, 13.6f, 28.8f, 0.68f, 0f, 0.22f);
            AddProp(result, "doc_hub", ContactPropKind.Document, 18.6f, 22.0f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "sandbags_hub", ContactPropKind.Sandbags, 19.6f, 24.4f, 0.32f, 0f, 0f);
            AddProp(result, "arrow_hub_n", ContactPropKind.GroundArrow, 16.5f, 28.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_hub_s", ContactPropKind.GroundArrow, 16.5f, 22.5f, 0.3f, -0.4f, 0.04f);

            // Zone 2: North Wing (Bio-Lab, Hidden Alcove, Monolith Chamber + Stelae I & II)
            AddProp(result, "desk_bio", ContactPropKind.Desk, 17.5f, 38.0f, 0.42f, 0.02f, 0.04f);
            AddProp(result, "terminal_bio", ContactPropKind.Terminal, 17.5f, 38.8f, 0.68f, 0.34f, 0.26f);
            AddProp(result, "crystal_sample", ContactPropKind.CrystalSample, 14.2f, 38.6f, 0.38f, 0f, 0.32f);
            AddProp(result, "doc_bio", ContactPropKind.Document, 19.2f, 34.8f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "battery_bio", ContactPropKind.Battery, 13.8f, 34.8f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "hidden_trans_1", ContactPropKind.Terminal, 14.5f, 44.8f, 0.68f, 0f, 0.28f);
            AddProp(result, "battery_hidden_1", ContactPropKind.Battery, 13.6f, 42.0f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "crate_hidden_1", ContactPropKind.Crate, 15.8f, 42.0f, 0.48f, 0f, 0f);

            AddProp(result, "stela_1", ContactPropKind.Stela, 27.5f, 44.8f, 1.05f, 0f, 0.30f, true, 2); // ONDA
            AddProp(result, "stela_2", ContactPropKind.Stela, 33.5f, 44.8f, 1.05f, 0f, 0.30f, true, 0); // PULSO
            AddProp(result, "doc_stela_north", ContactPropKind.Document, 30.5f, 36.2f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "alarm_north", ContactPropKind.AlarmBeacon, 25.8f, 45.2f, 0.35f, 0.62f, 0.28f);
            AddSign(result, "sign_shortcut_n", 30.0f, 35.0f, "ATAJO NORTE", "ABRIR DESDE AQUI", 3);

            // Zone 3: South Wing (Telemetry, CablePuzzle, Vault Keypad, Stela III, Resonance Core)
            AddProp(result, "terminal_telemetry", ContactPropKind.Terminal, 19.5f, 15.6f, 0.72f, 0f, 0.24f);
            AddProp(result, "cablebox_telemetry", ContactPropKind.CableBox, 14.2f, 11.2f, 0.54f, 0f, 0.20f);
            AddProp(result, "generator_telemetry", ContactPropKind.Generator, 21.0f, 14.5f, 0.84f, 0f, 0.08f, true);
            AddProp(result, "doc_vault_clue_b", ContactPropKind.Document, 18.0f, 10.6f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "hidden_trans_2", ContactPropKind.Terminal, 13.6f, 15.6f, 0.68f, 0f, 0.26f);
            AddProp(result, "battery_telemetry", ContactPropKind.Battery, 21.6f, 10.6f, 0.16f, 0.02f, 0.30f);

            AddSign(result, "sign_vault", 24.8f, 13.4f, "BOVEDA SELLADA", "CLAVE + ENERGIA", 1);
            AddProp(result, "access_vault", ContactPropKind.AccessPanel, 25.3f, 13.3f, 0.66f, 0f, 0.26f);
            AddProp(result, "resonance_core", ContactPropKind.CrystalSample, 31.0f, 6.2f, 0.44f, 0.05f, 0.38f);
            AddProp(result, "doc_vance_diary", ContactPropKind.Document, 28.2f, 6.0f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "stela_3", ContactPropKind.Stela, 34.2f, 6.5f, 1.05f, 0f, 0.30f, true, 3); // NUCLEO
            AddProp(result, "battery_vault", ContactPropKind.Battery, 34.2f, 11.4f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "crate_vault", ContactPropKind.Crate, 28.0f, 11.2f, 0.5f, 0f, 0f);

            // Zone 4: Deep Excavation, Hidden Fissure, South Shrine (Stela IV) & Glyph Altar
            AddProp(result, "rubble_deep", ContactPropKind.Rubble, 25.2f, 25.5f, 0.85f, 0f, 0.02f, true);
            AddProp(result, "hidden_trans_3", ContactPropKind.Terminal, 27.5f, 15.8f, 0.66f, 0f, 0.26f);
            AddProp(result, "battery_fissure", ContactPropKind.Battery, 26.6f, 17.5f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "stela_4", ContactPropKind.Stela, 37.5f, 16.5f, 1.05f, 0f, 0.30f, true, 1); // ORBITA
            AddProp(result, "doc_stela_south", ContactPropKind.Document, 33.5f, 16.5f, 0.2f, 0.02f, 0.14f);
            AddProp(result, "glyph_altar", ContactPropKind.AccessPanel, 39.2f, 26.8f, 0.72f, 0f, 0.30f);
            AddSign(result, "sign_sanctum", 40.0f, 23.6f, "SANTUARIO CENTRAL", "CUATRO GLIFOS", 2);
            AddProp(result, "guide_deep", ContactPropKind.GuideBeacon, 38.5f, 25.5f, 0.34f, 0f, 0.30f);
            AddProp(result, "crack_deep", ContactPropKind.CrackedFloor, 32.5f, 25.5f, 0.44f, -0.44f, 0f);

            // Zone 5: Central Structure Chamber
            AddProp(result, "central_structure", ContactPropKind.CentralStructure, 55.0f, 26.0f, 1.65f, 0f, 0.26f, true);
            AddProp(result, "central_core", ContactPropKind.AccessPanel, 53.3f, 26.0f, 0.72f, 0f, 0.34f);
            AddProp(result, "pylon_alpha", ContactPropKind.Resonator, 55.0f, 35.2f, 1.05f, 0f, 0.22f, true);
            AddProp(result, "pylon_beta", ContactPropKind.Resonator, 46.5f, 16.5f, 1.05f, 0f, 0.22f, true);
            AddProp(result, "pylon_gamma", ContactPropKind.Resonator, 63.5f, 16.5f, 1.05f, 0f, 0.22f, true);
            AddProp(result, "terminal_sanctum", ContactPropKind.Terminal, 44.5f, 24.0f, 0.68f, 0f, 0.26f);
            AddProp(result, "doc_final_sequence", ContactPropKind.Document, 44.5f, 27.2f, 0.2f, 0.02f, 0.16f);
            AddProp(result, "battery_sanctum_n", ContactPropKind.Battery, 55.0f, 37.2f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "battery_sanctum_s", ContactPropKind.Battery, 55.0f, 15.0f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "barrel_sanctum", ContactPropKind.Barrel, 43.8f, 21.5f, 0.36f, 0f, 0.02f);
            AddProp(result, "sandbags_sanctum", ContactPropKind.Sandbags, 45.5f, 29.0f, 0.32f, 0f, 0f);
            AddProp(result, "alarm_sanctum", ContactPropKind.AlarmBeacon, 66.2f, 26.0f, 0.35f, 0.62f, 0.30f);

            // Eerie sci-fi horror lighting (Warm=red, Cool=cyan, Red+Cool=violet, Amber=failing human lamps)
            result.Lights.Add(new LightSource(4.5f, 25.5f, 4.8f, 0.24f, true, true, false, false)); // arrival cyan-violet
            result.Lights.Add(new LightSource(16.5f, 25.5f, 6.0f, 0.20f, false, false, false, true)); // hub amber
            result.Lights.Add(new LightSource(21.5f, 25.5f, 3.2f, 0.24f, true, false, false, false)); // rubble red
            result.Lights.Add(new LightSource(16.5f, 36.5f, 5.5f, 0.20f, false, true, false, false)); // bio-lab cool
            result.Lights.Add(new LightSource(14.5f, 43.5f, 4.0f, 0.24f, true, true, false, false)); // hidden alcove violet
            result.Lights.Add(new LightSource(30.0f, 41.0f, 7.0f, 0.24f, true, true, false, false)); // north monolith violet
            result.Lights.Add(new LightSource(17.5f, 13.0f, 5.5f, 0.16f, true, false, false, false)); // telemetry dim red
            var telPowerLight = new LightSource(17.5f, 13.0f, 6.5f, 0.26f, false, true, false, false); telPowerLight.RequiresAuxPower = true; result.Lights.Add(telPowerLight);
            result.Lights.Add(new LightSource(31.0f, 8.5f, 6.0f, 0.22f, true, true, false, false)); // vault violet
            result.Lights.Add(new LightSource(27.5f, 16.5f, 3.6f, 0.20f, true, false, false, false)); // fissure red
            result.Lights.Add(new LightSource(35.5f, 16.5f, 5.5f, 0.24f, true, true, false, false)); // south shrine violet
            result.Lights.Add(new LightSource(33.0f, 25.5f, 6.5f, 0.20f, false, true, false, false)); // deep excavation cool
            result.Lights.Add(new LightSource(55.0f, 26.0f, 11.0f, 0.24f, true, true, false, false)); // central structure violet aura
            result.Lights.Add(new LightSource(55.0f, 35.2f, 5.0f, 0.20f, false, true, false, false)); // alpha pylon
            result.Lights.Add(new LightSource(46.5f, 16.5f, 5.0f, 0.20f, false, true, false, false)); // beta pylon
            result.Lights.Add(new LightSource(63.5f, 16.5f, 5.0f, 0.20f, false, true, false, false)); // gamma pylon
            var coreAwakeLight = new LightSource(55.0f, 26.0f, 15.0f, 0.42f, false, true, false, true); coreAwakeLight.RequiresPower = true; result.Lights.Add(coreAwakeLight);

            // Security cameras in human-built sectors
            result.Cameras.Add(new CameraDefinition { Id = "contact_cam_north", Position = new Vector2(25.2f, 39.5f), Facing = new Vector2(1f, 0f), Range = 7.0f, FieldOfView = 55f, Sweep = 32f, Phase = 0.4f });
            result.Cameras.Add(new CameraDefinition { Id = "contact_cam_south", Position = new Vector2(38.5f, 18.8f), Facing = new Vector2(-1f, 0f), Range = 6.5f, FieldOfView = 55f, Sweep = 30f, Phase = 1.6f });

            return result;
        }

        private static void AddSign(Level3BuildResult result, string id, float x, float y, string line1, string line2, int accent)
        {
            AddProp(result, id, ContactPropKind.Sign, x, y, 0.5f, 0f, 0.14f);
            ContactProp prop = result.Props[result.Props.Count - 1];
            prop.Label = line1;
            prop.SubLabel = line2;
            prop.Accent = accent;
        }

        private static void AddProp(Level3BuildResult result, string id, ContactPropKind kind,
            float x, float y, float height, float verticalOffset = 0f, float emissive = 0f, bool blocks = false, int variant = 0)
        {
            result.Props.Add(new ContactProp
            {
                Id = id, Kind = kind, Position = new Vector2(x, y),
                Height = height, VerticalOffset = verticalOffset,
                Emissive = emissive, Blocks = blocks, Variant = variant
            });
        }

        private static void Carve(GridMap map, int x0, int y0, int x1, int y1, int variant)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    map.Set(x, y, TileKind.Floor, variant);
        }

        private static void BuildRoom(GridMap map, int x0, int y0, int x1, int y1, int variant)
        {
            for (int x = x0; x <= x1; x++) { map.Set(x, y0, TileKind.Wall, variant); map.Set(x, y1, TileKind.Wall, variant); }
            for (int y = y0; y <= y1; y++) { map.Set(x0, y, TileKind.Wall, variant); map.Set(x1, y, TileKind.Wall, variant); }
        }

        private static void BuildPillar(GridMap map, int x0, int y0, int x1, int y1, int variant)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    map.Set(x, y, TileKind.Wall, variant);
        }

        private static void SetDoor(GridMap map, Level3BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.Door, 0, false);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 2.4f, 0.22f, true, true, false, false));
        }

        private static void SetScreen(GridMap map, Level3BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.ScreenWall, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3.0f, 0.20f, false, true, false, false));
        }

        private static void SetAlarmWall(GridMap map, Level3BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.EmergencyLight, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3.4f, 0.26f, true, false, false, false));
        }
    }
}
