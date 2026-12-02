using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    public enum LabPropKind
    {
        Terminal, Document, Battery, Keycard, Crate, Barrel, Desk, Sign, AccessPanel,
        AccessButton, Generator, GeneratorLit, CableBox, Cable, DoorLamp, AlarmBeacon,
        SecurityCamera, BunkerExit, GuideBeacon, GroundArrow, TrackDecal, CrackedFloor,
        Toolbox, Sandbags, Floodlight
    }

    public sealed class LabProp
    {
        public string Id;
        public LabPropKind Kind;
        public Vector2 Position;
        public float Height;
        public float VerticalOffset;
        public float Emissive;
        public bool Blocks;
        public string Label;
        public string SubLabel;
        public int Accent;
    }

    public static class Level2Layout
    {
        public const int EntryDoorX = 9; public const int EntryDoorY = 8;
        public const int GeneratorDoorX = 20; public const int GeneratorDoorY = 8;
        public const int AuxDoorX = 16; public const int AuxDoorY = 12;
        public const int SecurityDoorX = 28; public const int SecurityDoorY = 20;
        public const int MainDoorX = 38; public const int MainDoorY = 12;
        public const int ExtractionDoorX = 47; public const int ExtractionDoorY = 12;

        public const int StageArrival = 0;
        public const int StageAuxPower = 1;
        public const int StageResearch = 2;
        public const int StageMainPower = 3;
        public const int StageExtraction = 4;
        public const int StageComplete = 5;
    }

    public sealed class Level2BuildResult
    {
        public GridMap Map;
        public Vector2 PlayerSpawn;
        public float PlayerAngle;
        public readonly List<LabProp> Props = new List<LabProp>();
        public readonly List<LightSource> Lights = new List<LightSource>();
        public readonly List<CameraDefinition> Cameras = new List<CameraDefinition>();
    }

    public static class LabLevelFactory
    {
        public static Level2BuildResult Create()
        {
            const int width = 56;
            const int height = 30;
            GridMap map = new GridMap(width, height);
            Level2BuildResult result = new Level2BuildResult { Map = map };

            // Zone A: entry airlock -> central entry corridor -> aux control hub
            BuildRoom(map, 1, 5, 9, 11, 0); Carve(map, 2, 6, 8, 10, 0);        // entry airlock
            BuildRoom(map, 9, 6, 13, 10, 1); Carve(map, 10, 7, 12, 9, 0);      // entry corridor
            BuildRoom(map, 13, 5, 20, 12, 1); Carve(map, 14, 6, 19, 11, 0);    // aux control hub

            // Zone B1: service corridor -> aux generator room
            BuildRoom(map, 20, 6, 24, 10, 2); Carve(map, 21, 7, 23, 9, 0);     // service corridor
            BuildRoom(map, 24, 4, 31, 12, 2); Carve(map, 25, 5, 30, 11, 0);    // aux generator room

            // Zone B2: north research corridor -> research office
            BuildRoom(map, 14, 12, 18, 17, 1); Carve(map, 15, 13, 17, 16, 0);  // north corridor
            BuildRoom(map, 13, 17, 22, 23, 1); Carve(map, 14, 18, 21, 22, 0);  // research office

            // Zone C1: security corridor -> security terminal room
            BuildRoom(map, 22, 18, 28, 22, 3); Carve(map, 23, 19, 27, 21, 0);  // security corridor
            BuildRoom(map, 28, 17, 35, 24, 3); Carve(map, 29, 18, 34, 23, 0);  // terminal room

            // Zone C2: L-shaped main power corridor -> main power room
            BuildRoom(map, 30, 10, 34, 17, 2); Carve(map, 31, 11, 33, 16, 0);  // south corridor leg
            BuildRoom(map, 34, 10, 38, 14, 2); Carve(map, 34, 11, 37, 13, 0);  // east corridor leg
            BuildRoom(map, 38, 9, 44, 16, 2); Carve(map, 39, 10, 43, 15, 0);   // main power room

            // Zone D: extraction corridor -> containment & extraction hall
            BuildRoom(map, 44, 10, 47, 14, 3); Carve(map, 45, 11, 46, 13, 0);  // extraction corridor
            BuildRoom(map, 47, 5, 54, 16, 3); Carve(map, 48, 6, 53, 15, 0);    // containment hall

            // Open archways and place framed doors after all rooms are built
            SetDoor(map, result, Level2Layout.EntryDoorX, Level2Layout.EntryDoorY);
            map.Set(13, 8, TileKind.Floor, 0);
            SetDoor(map, result, Level2Layout.GeneratorDoorX, Level2Layout.GeneratorDoorY);
            map.Set(24, 8, TileKind.Floor, 0);
            SetDoor(map, result, Level2Layout.AuxDoorX, Level2Layout.AuxDoorY);
            map.Set(16, 17, TileKind.Floor, 0);
            map.Set(22, 20, TileKind.Floor, 0);
            SetDoor(map, result, Level2Layout.SecurityDoorX, Level2Layout.SecurityDoorY);
            map.Set(32, 17, TileKind.Floor, 0);
            SetDoor(map, result, Level2Layout.MainDoorX, Level2Layout.MainDoorY);
            map.Set(44, 12, TileKind.Floor, 0);
            SetDoor(map, result, Level2Layout.ExtractionDoorX, Level2Layout.ExtractionDoorY);

            // Wall screens and emergency light panels placed on solid walls only
            SetAlarmWall(map, result, 9, 7);
            SetAlarmWall(map, result, 9, 9);
            SetScreen(map, result, 16, 5);
            SetAlarmWall(map, result, 31, 8);
            SetScreen(map, result, 35, 20);
            SetScreen(map, result, 38, 14);
            SetAlarmWall(map, result, 47, 8);
            SetAlarmWall(map, result, 54, 12);
            SetAlarmWall(map, result, 50, 5);

            result.PlayerSpawn = new Vector2(3.5f, 8.5f);
            result.PlayerAngle = 0f;

            // Entry / arrival
            AddSign(result, "sign_lab_entry", 5.2f, 10.3f, "SUBNIVEL 51", "LABORATORIO", 2);
            AddProp(result, "doc_arrival", LabPropKind.Document, 5.5f, 6.7f, 0.2f, 0.02f, 0.12f);
            AddProp(result, "radio_arrival", LabPropKind.Terminal, 7.3f, 10.2f, 0.66f, 0f, 0.22f);
            AddProp(result, "battery_entry", LabPropKind.Battery, 3.2f, 10.2f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "crate_entry", LabPropKind.Crate, 2.7f, 6.7f, 0.5f, 0f, 0f, false);
            AddSign(result, "sign_aux", 12.2f, 9.4f, "ENERGIA AUXILIAR", "RESTAURAR", 0);

            // Aux control & generator / electrical puzzle
            AddProp(result, "terminal_aux", LabPropKind.Terminal, 14.8f, 10.8f, 0.72f, 0f, 0.24f);
            AddProp(result, "doc_aux", LabPropKind.Document, 15.5f, 6.8f, 0.2f, 0.02f, 0.12f);
            AddProp(result, "generator_aux", LabPropKind.Generator, 28.2f, 8.5f, 0.82f, 0f, 0.08f, true);
            AddProp(result, "cablebox_aux", LabPropKind.CableBox, 26.2f, 10.8f, 0.52f, 0f, 0.18f);
            AddProp(result, "battery_aux", LabPropKind.Battery, 29.8f, 5.8f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "lamp_aux", LabPropKind.DoorLamp, 15.4f, 11.6f, 0.18f, 0.05f, 0.20f);

            // Research / office
            AddProp(result, "desk_research", LabPropKind.Desk, 17.0f, 21.0f, 0.42f, 0.02f, 0.04f);
            AddProp(result, "terminal_research", LabPropKind.Terminal, 17.0f, 21.8f, 0.66f, 0.34f, 0.22f);
            AddProp(result, "doc_research", LabPropKind.Document, 19.0f, 18.6f, 0.2f, 0.02f, 0.12f);
            AddProp(result, "keycard_lab", LabPropKind.Keycard, 20.2f, 21.6f, 0.14f, 0.03f, 0.28f);
            AddProp(result, "radio_research", LabPropKind.Terminal, 14.8f, 21.5f, 0.62f, 0.34f, 0.20f);
            AddProp(result, "battery_research", LabPropKind.Battery, 14.8f, 18.6f, 0.16f, 0.02f, 0.30f);

            // Security / terminals / main power
            AddSign(result, "sign_security", 27.4f, 21.3f, "PUERTA DE SEGURIDAD", "TARJETA LAB", 1);
            AddProp(result, "lamp_security", LabPropKind.DoorLamp, 27.6f, 19.3f, 0.18f, 0.05f, 0.20f);
            AddProp(result, "terminal_security", LabPropKind.Terminal, 30.5f, 22.4f, 0.72f, 0f, 0.24f);
            AddProp(result, "doc_security", LabPropKind.Document, 33.8f, 18.8f, 0.2f, 0.02f, 0.12f);
            AddProp(result, "access_main", LabPropKind.AccessPanel, 37.4f, 13.4f, 0.66f, 0f, 0.24f);
            AddProp(result, "cablebox_main", LabPropKind.CableBox, 40.2f, 14.8f, 0.52f, 0f, 0.18f);
            AddProp(result, "generator_main", LabPropKind.Generator, 42.2f, 12.5f, 0.86f, 0f, 0.08f, true);
            AddProp(result, "lamp_main", LabPropKind.DoorLamp, 37.6f, 11.4f, 0.18f, 0.05f, 0.20f);
            AddProp(result, "battery_main", LabPropKind.Battery, 43.2f, 10.8f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "radio_main", LabPropKind.Terminal, 32.8f, 22.4f, 0.66f, 0f, 0.22f);

            // Containment / extraction
            AddSign(result, "sign_extract", 46.2f, 13.4f, "EXTRACCION", "ENERGIA PRINCIPAL", 1);
            AddProp(result, "lamp_extract", LabPropKind.DoorLamp, 46.6f, 11.4f, 0.18f, 0.05f, 0.20f);
            AddProp(result, "doc_extract", LabPropKind.Document, 48.8f, 14.8f, 0.2f, 0.02f, 0.12f);
            AddProp(result, "terminal_extract", LabPropKind.Terminal, 52.4f, 14.8f, 0.66f, 0f, 0.22f);
            AddProp(result, "exit_elevator", LabPropKind.BunkerExit, 50.5f, 6.8f, 0.9f, 0f, 0.24f);
            AddProp(result, "battery_extract", LabPropKind.Battery, 52.8f, 10.5f, 0.16f, 0.02f, 0.30f);
            AddProp(result, "alarm_containment", LabPropKind.AlarmBeacon, 50.5f, 11.5f, 0.35f, 0.62f, 0.28f);

            // Dressing / guidance (placed cleanly inside floor tiles)
            AddProp(result, "arrow_a", LabPropKind.GroundArrow, 10.5f, 8.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_b", LabPropKind.GroundArrow, 23.0f, 8.5f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_c", LabPropKind.GroundArrow, 25.0f, 20.0f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "arrow_d", LabPropKind.GroundArrow, 35.5f, 12.0f, 0.3f, -0.4f, 0.04f);
            AddProp(result, "guide_1", LabPropKind.GuideBeacon, 11.5f, 8.5f, 0.34f, 0f, 0.30f);
            AddProp(result, "guide_2", LabPropKind.GuideBeacon, 22.0f, 8.5f, 0.34f, 0f, 0.30f);
            AddProp(result, "guide_3", LabPropKind.GuideBeacon, 32.5f, 12.5f, 0.34f, 0f, 0.30f);
            AddProp(result, "guide_4", LabPropKind.GuideBeacon, 45.5f, 12.5f, 0.34f, 0f, 0.30f);
            AddProp(result, "crate_lab_a", LabPropKind.Crate, 25.7f, 5.8f, 0.5f, 0f, 0f, false);
            AddProp(result, "crate_lab_b", LabPropKind.Crate, 29.8f, 18.8f, 0.5f, 0f, 0f, false);
            AddProp(result, "barrel_lab_a", LabPropKind.Barrel, 29.8f, 10.8f, 0.36f, 0f, 0.02f);
            AddProp(result, "barrel_lab_b", LabPropKind.Barrel, 48.8f, 10.5f, 0.36f, 0f, 0.02f);
            AddProp(result, "sandbags_lab", LabPropKind.Sandbags, 41.2f, 10.8f, 0.3f, 0f, 0f);
            AddProp(result, "crack_a", LabPropKind.CrackedFloor, 16.5f, 14.5f, 0.42f, -0.44f, 0f);
            AddProp(result, "crack_b", LabPropKind.CrackedFloor, 32.0f, 18.6f, 0.42f, -0.44f, 0f);

            // Lighting - emergency lights keep corridors/doors readable; room lights activate with power.
            result.Lights.Add(new LightSource(4.5f, 8.5f, 4.5f, 0.24f, true));
            result.Lights.Add(new LightSource(11.5f, 8.5f, 4.2f, 0.22f, true));
            result.Lights.Add(new LightSource(16.5f, 8.5f, 4.5f, 0.14f, true));
            result.Lights.Add(new LightSource(22.0f, 8.5f, 3.8f, 0.16f, true));
            result.Lights.Add(new LightSource(16.5f, 15.0f, 3.8f, 0.14f, true));
            result.Lights.Add(new LightSource(25.5f, 20.0f, 4.0f, 0.14f, true));
            result.Lights.Add(new LightSource(35.5f, 12.5f, 4.0f, 0.14f, true));

            var aux1 = new LightSource(16.5f, 8.5f, 5.5f, 0.26f, false, false, false, false); aux1.RequiresAuxPower = true; result.Lights.Add(aux1);
            var aux2 = new LightSource(27.5f, 8.5f, 6.0f, 0.24f, true, false, false, false); aux2.RequiresAuxPower = true; result.Lights.Add(aux2);
            var aux3 = new LightSource(17.5f, 20.5f, 5.5f, 0.26f, false, false, false, false); aux3.RequiresAuxPower = true; result.Lights.Add(aux3);

            var terminalRoom = new LightSource(31.5f, 20.5f, 6.0f, 0.26f, false, true, false, false); terminalRoom.RequiresPower = true; result.Lights.Add(terminalRoom);
            var mainRoom = new LightSource(41.5f, 12.5f, 6.0f, 0.28f, true, false, false, false); mainRoom.RequiresPower = true; result.Lights.Add(mainRoom);
            var contRoom = new LightSource(50.5f, 11.0f, 7.0f, 0.26f, true, false, false, false); contRoom.RequiresPower = true; result.Lights.Add(contRoom);
            var exitRoom = new LightSource(50.5f, 6.8f, 4.5f, 0.30f, false, false, false, false); exitRoom.RequiresPower = true; result.Lights.Add(exitRoom);

            // Security cameras placed cleanly inside floor tiles
            result.Cameras.Add(new CameraDefinition { Id = "lab_cam_01", Position = new Vector2(21.2f, 20.0f), Facing = new Vector2(1f, 0f), Range = 6.5f, FieldOfView = 55f, Sweep = 28f, Phase = 0.5f });
            result.Cameras.Add(new CameraDefinition { Id = "lab_cam_02", Position = new Vector2(36.5f, 13.4f), Facing = new Vector2(-1f, 0f), Range = 6.5f, FieldOfView = 55f, Sweep = 30f, Phase = 1.8f });

            return result;
        }

        private static void AddSign(Level2BuildResult result, string id, float x, float y, string line1, string line2, int accent)
        {
            AddProp(result, id, LabPropKind.Sign, x, y, 0.5f, 0f, 0.12f);
            LabProp prop = result.Props[result.Props.Count - 1];
            prop.Label = line1; prop.SubLabel = line2; prop.Accent = accent;
        }

        private static void AddProp(Level2BuildResult result, string id, LabPropKind kind,
            float x, float y, float height, float verticalOffset = 0f, float emissive = 0f, bool blocks = false)
        {
            result.Props.Add(new LabProp { Id = id, Kind = kind, Position = new Vector2(x, y), Height = height, VerticalOffset = verticalOffset, Emissive = emissive, Blocks = blocks });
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

        private static void SetDoor(GridMap map, Level2BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.Door, 0, false);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 2.2f, 0.2f, true));
        }

        private static void SetScreen(GridMap map, Level2BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.ScreenWall, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3f, 0.2f, false, true, false, true));
        }

        private static void SetAlarmWall(GridMap map, Level2BuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.EmergencyLight, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3.5f, 0.28f, true));
        }
    }
}





