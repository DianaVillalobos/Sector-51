using System.Collections.Generic;
using UnityEngine;

namespace Sector51.FPS
{
    public enum PropKind
    {
        Terminal,
        Battery,
        Keycard,
        Crate,
        AlienMonolith,
        Screen,
        Enemy
    }

    public sealed class PropDefinition
    {
        public string Id;
        public PropKind Kind;
        public Vector2 Position;
        public float Height;
        public float VerticalOffset;
        public float Emissive;

        public PropDefinition(string id, PropKind kind, float x, float y, float height,
            float verticalOffset = 0f, float emissive = 0f)
        {
            Id = id;
            Kind = kind;
            Position = new Vector2(x, y);
            Height = height;
            VerticalOffset = verticalOffset;
            Emissive = emissive;
        }
    }

    public sealed class LightSource
    {
        public Vector2 Position;
        public float Radius;
        public float Strength;
        public bool Red;

        // Optional extensions used by Level 1. Their defaults keep TestChamber's
        // lighting byte-for-byte identical: red stays warm and everything else neutral.
        public bool Cool;
        public bool Amber;
        public bool RequiresPower;

        // Level 2 extension: lights fed by the auxiliary circuit before the main
        // generator is online. Defaults keep every existing level unchanged.
        public bool RequiresAuxPower;

        public LightSource(float x, float y, float radius, float strength, bool red,
            bool cool = false, bool amber = false, bool requiresPower = false)
        {
            Position = new Vector2(x, y);
            Radius = radius;
            Strength = strength;
            Red = red;
            Cool = cool;
            Amber = amber;
            RequiresPower = requiresPower;
        }
    }

    public sealed class MapBuildResult
    {
        public GridMap Map;
        public Vector2 PlayerSpawn;
        public float PlayerAngle;
        public Vector2 EnemySpawn;
        public readonly List<PropDefinition> Props = new List<PropDefinition>();
        public readonly List<LightSource> Lights = new List<LightSource>();
    }

    /// <summary>
    /// Test chamber only. The definitive levels are deliberately not implemented yet.
    /// </summary>
    public static class TestMapFactory
    {
        public static MapBuildResult Create()
        {
            const int width = 24;
            const int height = 24;
            GridMap map = new GridMap(width, height);
            MapBuildResult result = new MapBuildResult { Map = map };

            CarveRoom(map, 1, 1, 7, 7);
            CarveRoom(map, 9, 4, 14, 5);
            CarveRoom(map, 15, 2, 21, 8);
            CarveRoom(map, 10, 6, 12, 10);
            CarveRoom(map, 5, 12, 14, 17);
            CarveRoom(map, 18, 10, 22, 14);
            CarveRoom(map, 2, 19, 8, 22);

            // Structural doors. Closed by default; interaction opens them.
            SetDoor(map, result, 8, 4);
            SetDoor(map, result, 14, 4);
            SetDoor(map, result, 11, 11);
            SetDoor(map, result, 19, 9);
            SetDoor(map, result, 5, 18);

            // Pillars and cover create corners and occlusion tests.
            map.Set(17, 4, TileKind.Wall, 2);
            map.Set(19, 6, TileKind.Wall, 2);
            map.Set(8, 14, TileKind.Wall, 2);
            map.Set(11, 15, TileKind.Wall, 2);
            map.Set(6, 21, TileKind.Wall, 3);
            map.Set(20, 12, TileKind.Wall, 2);

            // Emergency wall lamps and CRT wall panels.
            SetLightWall(map, result, 8, 3);
            SetLightWall(map, result, 14, 3);
            SetLightWall(map, result, 15, 9);
            SetLightWall(map, result, 4, 11);
            SetLightWall(map, result, 13, 11);
            SetLightWall(map, result, 17, 9);
            SetScreenWall(map, result, 21, 4);
            SetScreenWall(map, result, 6, 11);
            SetScreenWall(map, result, 16, 18);

            result.PlayerSpawn = new Vector2(3.5f, 4.5f);
            result.PlayerAngle = 0f; // Looking east, toward the first door.
            result.EnemySpawn = new Vector2(18.5f, 5.5f);

            result.Props.Add(new PropDefinition("terminal_01", PropKind.Terminal, 6.4f, 4.5f, 0.72f, 0f, 0.18f));
            result.Props.Add(new PropDefinition("battery_01", PropKind.Battery, 6.3f, 2.4f, 0.16f, 0.02f, 0.35f));
            result.Props.Add(new PropDefinition("keycard_01", PropKind.Keycard, 17.4f, 6.6f, 0.13f, 0.03f, 0.2f));
            result.Props.Add(new PropDefinition("crate_start", PropKind.Crate, 5.4f, 6.3f, 0.5f));
            result.Props.Add(new PropDefinition("crate_lab", PropKind.Crate, 16.4f, 3.3f, 0.52f));
            result.Props.Add(new PropDefinition("crate_contact", PropKind.Crate, 12.7f, 15.4f, 0.55f));
            result.Props.Add(new PropDefinition("crate_storage", PropKind.Crate, 3.4f, 20.6f, 0.48f));
            result.Props.Add(new PropDefinition("monolith_01", PropKind.AlienMonolith, 9.4f, 14.8f, 1.32f, 0f, 0.12f));
            result.Props.Add(new PropDefinition("screen_floor", PropKind.Screen, 20.4f, 7.4f, 0.62f, 0.05f, 0.5f));
            result.Props.Add(new PropDefinition("enemy_01", PropKind.Enemy, result.EnemySpawn.x, result.EnemySpawn.y, 0.86f));

            result.Lights.Add(new LightSource(6.4f, 4.5f, 2.6f, 0.28f, false));
            result.Lights.Add(new LightSource(20.4f, 7.4f, 3.2f, 0.42f, false));
            result.Lights.Add(new LightSource(9.4f, 14.8f, 3.4f, 0.35f, false));
            result.Lights.Add(new LightSource(17.4f, 6.6f, 1.8f, 0.18f, false));

            return result;
        }

        private static void CarveRoom(GridMap map, int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    int variant = ((x * 7 + y * 13) % 5 == 0) ? 1 : 0;
                    map.Set(x, y, TileKind.Floor, variant);
                }
            }
        }

        private static void SetDoor(GridMap map, MapBuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.Door, 0, false);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 2.2f, 0.22f, true));
        }

        private static void SetLightWall(GridMap map, MapBuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.EmergencyLight, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 4.2f, 0.75f, true));
        }

        private static void SetScreenWall(GridMap map, MapBuildResult result, int x, int y)
        {
            map.Set(x, y, TileKind.ScreenWall, 0);
            result.Lights.Add(new LightSource(x + 0.5f, y + 0.5f, 3.4f, 0.5f, false));
        }
    }
}
