using UnityEngine;

namespace Sector51.FPS
{
    public enum LevelTextureTheme
    {
        Chamber,
        Desert,
        Lab,
        ContactZone
    }

    /// <summary>
    /// Deterministic in-project pixel art. No external or paid assets are used.
    /// The chamber theme is the default, so TestChamber keeps its exact look.
    /// </summary>
    public sealed class TextureLibrary
    {
        private readonly LevelTextureTheme theme;

        public readonly PixelTexture[] Walls = new PixelTexture[4];
        public readonly PixelTexture[] DesertWalls = new PixelTexture[4];
        public readonly PixelTexture[] LabWalls = new PixelTexture[4];
        public readonly PixelTexture[] ContactWalls = new PixelTexture[4];
        public PixelTexture Door;
        public PixelTexture Emergency;
        public PixelTexture ScreenWall;
        public PixelTexture Floor;
        public PixelTexture Ceiling;

        public PixelTexture Terminal;
        public PixelTexture Battery;
        public PixelTexture Keycard;
        public PixelTexture Crate;
        public PixelTexture Alien;
        public PixelTexture Enemy;
        public PixelTexture Monolith;
        public PixelTexture ScreenProp;

        // Desert billboards (null in chamber theme).
        public PixelTexture Antenna;
        public PixelTexture Cactus;
        public PixelTexture Rock;
        public PixelTexture Wreck;
        public PixelTexture Watchtower;
        public PixelTexture SecurityCamera;
        public PixelTexture Sign;
        public PixelTexture Document;
        public PixelTexture AlarmBeacon;
        public PixelTexture BunkerExit;
        public PixelTexture Jeep;
        public PixelTexture Truck;
        public PixelTexture Barrel;
        public PixelTexture Sandbags;
        public PixelTexture Floodlight;
        public PixelTexture Generator;
        public PixelTexture GeneratorLit;
        public PixelTexture Cable;
        public PixelTexture CableBox;
        public PixelTexture DoorLampGreen;
        public PixelTexture DoorLampRed;
        public PixelTexture BrokenCamera;
        public PixelTexture Toolbox;
        public PixelTexture FencePost;
        public PixelTexture GuideBeacon;
        public PixelTexture PaintedArrow;
        public PixelTexture TrackDecal;
        public PixelTexture SmallRock;
        public PixelTexture LargeRock;
        public PixelTexture Dune;
        public PixelTexture CrackedFloor;
        public PixelTexture Desk;
        public PixelTexture AccessPanel;
        public readonly PixelTexture[] Stelae = new PixelTexture[4];
        public PixelTexture ResonatorIdle;
        public PixelTexture ResonatorActive;
        public PixelTexture CentralCoreIdle;
        public PixelTexture CentralCoreActive;
        public PixelTexture CrystalSample;
        public PixelTexture Rubble;
        public PixelTexture MimicDisguised;
        public PixelTexture MimicRevealed;

        public TextureLibrary(LevelTextureTheme levelTheme = LevelTextureTheme.Chamber)
        {
            theme = levelTheme;
            for (int i = 0; i < Walls.Length; i++)
                Walls[i] = BuildWall(i);
            Door = BuildDoor();
            Emergency = BuildEmergency();
            ScreenWall = BuildScreenWall();
            Floor = BuildFloor();
            Ceiling = BuildCeiling();
            Terminal = BuildTerminal();
            Battery = BuildBattery();
            Keycard = BuildKeycard();
            Crate = BuildCrate();
            Alien = BuildAlien();
            Enemy = BuildEnemy();
            Monolith = BuildMonolith();
            ScreenProp = BuildScreenProp();

            if (theme == LevelTextureTheme.Desert)
            {
                for (int i = 0; i < DesertWalls.Length; i++)
                    DesertWalls[i] = DesertPixelArt.Wall(i);
                Floor = DesertPixelArt.Floor();
                Ceiling = DesertPixelArt.Ceiling();
                Door = DesertPixelArt.Door();
                Emergency = DesertPixelArt.Emergency();
                ScreenWall = DesertPixelArt.ScreenWall();
                Antenna = DesertPixelArt.Antenna();
                Cactus = DesertPixelArt.Cactus();
                Rock = DesertPixelArt.Rock();
                Wreck = DesertPixelArt.Wreck();
                Watchtower = DesertPixelArt.Watchtower();
                SecurityCamera = DesertPixelArt.SecurityCamera();
                Sign = DesertPixelArt.Sign();
                Document = DesertPixelArt.Document();
                AlarmBeacon = DesertPixelArt.AlarmBeacon();
                BunkerExit = DesertPixelArt.BunkerExit();
                Jeep = DesertPixelArt.Jeep();
                Truck = DesertPixelArt.Truck();
                Barrel = DesertPixelArt.Barrel();
                Sandbags = DesertPixelArt.Sandbags();
                Floodlight = DesertPixelArt.Floodlight();
                Generator = DesertPixelArt.Generator();
                GeneratorLit = DesertPixelArt.GeneratorLit();
                Cable = DesertPixelArt.Cable();
                CableBox = DesertPixelArt.CableBox();
                DoorLampGreen = DesertPixelArt.DoorLamp(true);
                DoorLampRed = DesertPixelArt.DoorLamp(false);
                BrokenCamera = DesertPixelArt.BrokenCamera();
                Toolbox = DesertPixelArt.Toolbox();
                FencePost = DesertPixelArt.FencePost();
                GuideBeacon = DesertPixelArt.GuideBeacon();
                PaintedArrow = DesertPixelArt.PaintedArrow(1);
                TrackDecal = DesertPixelArt.TrackDecal();
                SmallRock = DesertPixelArt.SmallRock();
                LargeRock = DesertPixelArt.LargeRock();
                Dune = DesertPixelArt.Dune();
                CrackedFloor = DesertPixelArt.CrackedFloor();
                Desk = DesertPixelArt.Desk();
                AccessPanel = DesertPixelArt.AccessPanel();
            }
            else if (theme == LevelTextureTheme.Lab)
            {
                for (int i = 0; i < LabWalls.Length; i++)
                    LabWalls[i] = DesertPixelArt.LabWall(i);
                Floor = DesertPixelArt.LabFloor();
                Ceiling = DesertPixelArt.LabCeiling();
                Door = DesertPixelArt.LabDoor();
                Emergency = DesertPixelArt.Emergency();
                ScreenWall = DesertPixelArt.ScreenWall();
                SecurityCamera = DesertPixelArt.SecurityCamera();
                Sign = DesertPixelArt.Sign();
                Document = DesertPixelArt.Document();
                AlarmBeacon = DesertPixelArt.AlarmBeacon();
                BunkerExit = DesertPixelArt.BunkerExit();
                Barrel = DesertPixelArt.Barrel();
                Sandbags = DesertPixelArt.Sandbags();
                Floodlight = DesertPixelArt.Floodlight();
                Generator = DesertPixelArt.Generator();
                GeneratorLit = DesertPixelArt.GeneratorLit();
                Cable = DesertPixelArt.Cable();
                CableBox = DesertPixelArt.CableBox();
                DoorLampGreen = DesertPixelArt.DoorLamp(true);
                DoorLampRed = DesertPixelArt.DoorLamp(false);
                Toolbox = DesertPixelArt.Toolbox();
                GuideBeacon = DesertPixelArt.GuideBeacon();
                PaintedArrow = DesertPixelArt.PaintedArrow(1);
                TrackDecal = DesertPixelArt.TrackDecal();
                CrackedFloor = DesertPixelArt.CrackedFloor();
                Desk = DesertPixelArt.Desk();
                AccessPanel = DesertPixelArt.AccessPanel();
                Monolith = BuildMonolith();
                Enemy = BuildEnemy();
            }
            else if (theme == LevelTextureTheme.ContactZone)
            {
                for (int i = 0; i < ContactWalls.Length; i++)
                    ContactWalls[i] = ContactZonePixelArt.Wall(i);
                Floor = ContactZonePixelArt.Floor();
                Ceiling = ContactZonePixelArt.Ceiling();
                Door = ContactZonePixelArt.Door();
                Emergency = DesertPixelArt.Emergency();
                ScreenWall = DesertPixelArt.ScreenWall();
                SecurityCamera = DesertPixelArt.SecurityCamera();
                Sign = DesertPixelArt.Sign();
                Document = DesertPixelArt.Document();
                AlarmBeacon = DesertPixelArt.AlarmBeacon();
                BunkerExit = DesertPixelArt.BunkerExit();
                Barrel = DesertPixelArt.Barrel();
                Sandbags = DesertPixelArt.Sandbags();
                Floodlight = DesertPixelArt.Floodlight();
                Generator = DesertPixelArt.Generator();
                GeneratorLit = DesertPixelArt.GeneratorLit();
                Cable = DesertPixelArt.Cable();
                CableBox = DesertPixelArt.CableBox();
                DoorLampGreen = DesertPixelArt.DoorLamp(true);
                DoorLampRed = DesertPixelArt.DoorLamp(false);
                Toolbox = DesertPixelArt.Toolbox();
                GuideBeacon = DesertPixelArt.GuideBeacon();
                PaintedArrow = DesertPixelArt.PaintedArrow(1);
                TrackDecal = DesertPixelArt.TrackDecal();
                CrackedFloor = DesertPixelArt.CrackedFloor();
                Desk = DesertPixelArt.Desk();
                AccessPanel = DesertPixelArt.AccessPanel();
                Monolith = BuildMonolith();
                Enemy = BuildEnemy();
                for (int i = 0; i < Stelae.Length; i++)
                    Stelae[i] = ContactZonePixelArt.Stela(i);
                ResonatorIdle = ContactZonePixelArt.Resonator(false);
                ResonatorActive = ContactZonePixelArt.Resonator(true);
                CentralCoreIdle = ContactZonePixelArt.CentralStructure(false);
                CentralCoreActive = ContactZonePixelArt.CentralStructure(true);
                CrystalSample = ContactZonePixelArt.CrystalSample();
                Rubble = ContactZonePixelArt.Rubble();
                MimicDisguised = ContactZonePixelArt.MimicDisguised();
                MimicRevealed = ContactZonePixelArt.MimicRevealed();
            }
        }

        public PixelTexture GetWall(MapTile tile)
        {
            if (theme == LevelTextureTheme.Desert && tile.Kind == TileKind.Wall)
                return DesertWalls[Mathf.Abs(tile.Variant) % DesertWalls.Length];
            if (theme == LevelTextureTheme.Lab && tile.Kind == TileKind.Wall)
                return LabWalls[Mathf.Abs(tile.Variant) % LabWalls.Length];
            if (theme == LevelTextureTheme.ContactZone && tile.Kind == TileKind.Wall)
                return ContactWalls[Mathf.Abs(tile.Variant) % ContactWalls.Length];

            switch (tile.Kind)
            {
                case TileKind.Door: return Door;
                case TileKind.EmergencyLight: return Emergency;
                case TileKind.ScreenWall: return ScreenWall;
                default: return Walls[Mathf.Abs(tile.Variant) % Walls.Length];
            }
        }

        private static PixelTexture BuildWall(int variant)
        {
            PixelTexture tex = new PixelTexture(64, 64);
            Color32 baseColor = variant == 0 ? PixelColor.C(43, 52, 61)
                : variant == 1 ? PixelColor.C(36, 45, 55)
                : variant == 2 ? PixelColor.C(51, 56, 59)
                : PixelColor.C(34, 43, 53);

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = baseColor;
                    int noise = PixelColor.Hash(x >> 1, y >> 1, variant) % 19 - 9;
                    c = PixelColor.Scale(c, 1f + noise * 0.011f);

                    if (y % 16 == 0 || x % 32 == 0)
                        c = PixelColor.Scale(c, 0.55f);
                    else if (y % 16 == 1 || x % 32 == 1)
                        c = PixelColor.Scale(c, 1.16f);

                    bool rivet = (x % 32 == 4 || x % 32 == 28) && (y % 16 == 4 || y % 16 == 12);
                    if (rivet)
                        c = PixelColor.C(96, 104, 110);

                    if (PixelColor.Hash(x, y, 91 + variant) % 211 == 0)
                        c = PixelColor.Scale(c, 0.62f);

                    if (variant == 2 && y >= 8 && y <= 17)
                    {
                        c = (x + y) % 12 < 6 ? PixelColor.C(122, 92, 24) : PixelColor.C(28, 29, 31);
                        if (y == 8 || y == 17)
                            c = PixelColor.Scale(c, 0.7f);
                    }

                    if (variant == 3 && ((x >= 11 && x <= 14) || (x >= 47 && x <= 50)))
                    {
                        c = x == 11 || x == 47 ? PixelColor.C(62, 69, 75)
                            : x == 14 || x == 50 ? PixelColor.C(18, 22, 27)
                            : PixelColor.C(42, 49, 56);
                    }

                    tex.Set(x, y, c);
                }
            }

            // Small stencilled sector marks.
            for (int i = 0; i < 8; i++)
                tex.Set(35 + i, 35, PixelColor.C(76, 88, 92));
            return tex;
        }

        private static PixelTexture BuildDoor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(39, 45, 52);
                    if ((x < 7 || x > 56 || y < 7 || y > 56) && (x + y) % 10 < 5)
                        c = PixelColor.C(123, 91, 22);
                    else if (x < 7 || x > 56 || y < 7 || y > 56)
                        c = PixelColor.C(25, 26, 28);

                    if (x >= 12 && x <= 51 && y >= 12 && y <= 51)
                    {
                        c = PixelColor.C(53, 60, 66);
                        if (x == 31 || x == 32)
                            c = PixelColor.C(17, 20, 24);
                        if (y == 12 || y == 51)
                            c = PixelColor.C(78, 85, 90);
                        if (y >= 21 && y <= 25 && x >= 18 && x <= 45)
                            c = PixelColor.C(31, 36, 41);
                    }

                    if (x >= 42 && x <= 46 && y >= 28 && y <= 33)
                        c = PixelColor.C(182, 45, 38);
                    if (x == 44 && y >= 29 && y <= 32)
                        c = PixelColor.C(255, 126, 92);

                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildEmergency()
        {
            PixelTexture tex = BuildWall(0);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 32) / 22f;
                    float dy = (y - 49) / 14f;
                    float halo = 1f - Mathf.Sqrt(dx * dx + dy * dy);
                    if (halo > 0f && halo < 0.62f)
                        tex.Set(x, y, PixelColor.Mix(tex.Sample(x, y), PixelColor.C(115, 24, 22), halo * 0.55f));

                    if (x >= 23 && x <= 41 && y >= 44 && y <= 55)
                    {
                        Color32 lamp = PixelColor.C(230, 62, 48);
                        if (x < 25 || x > 39 || y < 46 || y > 53)
                            lamp = PixelColor.C(93, 25, 24);
                        if ((x >= 28 && x <= 35 && y == 49) || (x == 32 && y >= 47 && y <= 51))
                            lamp = PixelColor.C(255, 154, 112);
                        tex.Set(x, y, lamp);
                    }
                }
            }
            return tex;
        }

        private static PixelTexture BuildScreenWall()
        {
            PixelTexture tex = BuildWall(1);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    if (x >= 11 && x <= 52 && y >= 18 && y <= 48)
                    {
                        Color32 c = PixelColor.C(18, 28, 28);
                        if (x >= 14 && x <= 49 && y >= 21 && y <= 45)
                        {
                            c = PixelColor.C(21, 66, 58);
                            if ((y >= 25 && y <= 26 && x >= 17 && x <= 44) ||
                                (y >= 31 && y <= 32 && x >= 17 && x <= 37) ||
                                (y >= 37 && y <= 38 && x >= 17 && x <= 41))
                                c = PixelColor.C(119, 230, 176);
                            if ((x + y) % 7 == 0)
                                c = PixelColor.Scale(c, 1.2f);
                        }
                        else if (x == 11 || x == 52 || y == 18 || y == 48)
                        {
                            c = PixelColor.C(59, 67, 66);
                        }
                        tex.Set(x, y, c);
                    }
                }
            }
            return tex;
        }

        private static PixelTexture BuildFloor()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(25, 30, 36);
                    int noise = PixelColor.Hash(x >> 1, y >> 1, 14) % 17 - 8;
                    c = PixelColor.Scale(c, 1f + noise * 0.014f);

                    if (y % 16 == 0 || x % 16 == 0)
                        c = PixelColor.C(14, 18, 23);
                    else if (y % 16 == 1 || x % 16 == 1)
                        c = PixelColor.Scale(c, 1.2f);

                    if ((x % 16 == 3 || x % 16 == 13) && (y % 16 == 3 || y % 16 == 13))
                        c = PixelColor.C(55, 61, 66);

                    if (PixelColor.Hash(x, y, 72) % 173 == 0)
                        c = PixelColor.C(45, 48, 47);

                    if (x >= 48 && x <= 63 && y >= 48 && y <= 54 && (x + y) % 8 < 4)
                        c = PixelColor.C(93, 72, 20);

                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildCeiling()
        {
            PixelTexture tex = new PixelTexture(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    Color32 c = PixelColor.C(17, 21, 27);
                    if (y % 21 == 0 || x % 32 == 0)
                        c = PixelColor.C(9, 12, 16);
                    if ((y >= 26 && y <= 37 && x >= 6 && x <= 57) && (y % 3 == 0))
                        c = PixelColor.C(39, 45, 50);
                    if (x >= 58 && x <= 61 && y % 16 >= 4 && y % 16 <= 11)
                        c = PixelColor.C(31, 37, 43);
                    if (x == 59 && y % 16 == 8)
                        c = PixelColor.C(116, 34, 29);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildTerminal()
        {
            PixelTexture tex = new PixelTexture(32, 48);
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    if (y < 6 && x >= 11 && x <= 20)
                        c = PixelColor.C(35, 40, 46);
                    if (y >= 6 && y <= 10 && x >= 8 && x <= 23)
                        c = PixelColor.C(48, 55, 61);
                    if (y >= 11 && y <= 36 && x >= 3 && x <= 28)
                        c = PixelColor.C(58, 65, 70);
                    if (y >= 14 && y <= 31 && x >= 6 && x <= 25)
                    {
                        c = PixelColor.C(17, 56, 52);
                        if ((y >= 17 && y <= 18 && x >= 9 && x <= 22) ||
                            (y >= 22 && y <= 23 && x >= 9 && x <= 19) ||
                            (y >= 27 && y <= 28 && x >= 9 && x <= 21))
                            c = PixelColor.C(128, 235, 181);
                        if ((x + y) % 5 == 0)
                            c = PixelColor.Scale(c, 1.15f);
                    }
                    if (y >= 33 && y <= 35 && x >= 6 && x <= 25)
                        c = PixelColor.C(24, 29, 33);
                    if (y == 34 && x >= 20 && x <= 23)
                        c = PixelColor.C(198, 62, 42);
                    if (x == 3 || x == 28 || y == 11 || y == 36)
                        c = PixelColor.Scale(c, 0.68f);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildBattery()
        {
            PixelTexture tex = new PixelTexture(18, 22);
            for (int y = 0; y < 22; y++)
            {
                for (int x = 0; x < 18; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    if (x >= 3 && x <= 14 && y >= 1 && y <= 20)
                    {
                        c = PixelColor.C(154, 121, 24);
                        if (x == 3 || x == 14 || y == 1 || y == 20)
                            c = PixelColor.C(63, 54, 20);
                        if (y >= 8 && y <= 14 && x >= 7 && x <= 11)
                        {
                            bool bolt = (y == 8 && x == 9) || (y == 9 && x >= 8 && x <= 10) ||
                                        (y == 10 && x == 9) || (y == 11 && x >= 7 && x <= 9) ||
                                        (y == 12 && x == 8) || (y == 13 && x == 7) || (y == 14 && x >= 6 && x <= 9);
                            if (bolt)
                                c = PixelColor.C(30, 29, 22);
                        }
                    }
                    if (x >= 7 && x <= 10 && y == 21)
                        c = PixelColor.C(106, 97, 55);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildKeycard()
        {
            PixelTexture tex = new PixelTexture(22, 16);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 22; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    if (x >= 1 && x <= 20 && y >= 2 && y <= 13)
                    {
                        c = PixelColor.C(43, 92, 128);
                        if (x == 1 || x == 20 || y == 2 || y == 13)
                            c = PixelColor.C(19, 42, 61);
                        if (y >= 4 && y <= 6 && x >= 3 && x <= 18)
                            c = PixelColor.C(191, 192, 163);
                        if (x >= 3 && x <= 9 && y >= 8 && y <= 12)
                            c = PixelColor.C(196, 158, 46);
                        if (y == 10 && x >= 12 && x <= 18)
                            c = PixelColor.C(126, 214, 220);
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildCrate()
        {
            PixelTexture tex = new PixelTexture(32, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    Color32 c = PixelColor.C(54, 60, 62);
                    if (x == 0 || x == 31 || y == 0 || y == 31)
                        c = PixelColor.C(24, 28, 30);
                    else if (x == 1 || x == 30 || y == 1 || y == 30)
                        c = PixelColor.C(79, 86, 87);
                    if ((x + y) % 32 < 2 || (x - y + 32) % 32 < 2)
                        c = PixelColor.C(38, 43, 45);
                    if (x >= 12 && x <= 19 && y >= 12 && y <= 18)
                        c = PixelColor.C(113, 88, 22);
                    if (PixelColor.Hash(x, y, 33) % 97 == 0)
                        c = PixelColor.Scale(c, 0.7f);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildAlien()
        {
            PixelTexture tex = new PixelTexture(48, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    float center = 24 + Mathf.Sin(y * 0.09f) * 3f;
                    float halfWidth = y > 48 ? 8f : y > 20 ? 10f + Mathf.Sin(y * 0.14f) * 2f : 5f;
                    if (Mathf.Abs(x - center) < halfWidth)
                    {
                        c = PixelColor.C(17, 14, 25);
                        if ((x + y) % 9 == 0)
                            c = PixelColor.C(48, 34, 66);
                        if ((x == 20 || x == 27) && y > 24 && y < 52 && y % 5 != 0)
                            c = PixelColor.C(112, 62, 168);
                    }
                    if (y >= 50 && y <= 54 && (x == 20 || x == 27))
                        c = PixelColor.C(201, 118, 255);
                    if (y >= 46 && y <= 49 && x >= 18 && x <= 21)
                        c = PixelColor.C(146, 79, 208);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildEnemy()
        {
            PixelTexture tex = new PixelTexture(40, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 40; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    if (y >= 46 && y <= 59 && x >= 12 && x <= 27)
                        c = PixelColor.C(36, 42, 39);
                    if (y >= 30 && y <= 47 && x >= 10 && x <= 29)
                        c = PixelColor.C(29, 35, 34);
                    if (y >= 8 && y <= 31 && x >= 11 && x <= 28)
                    {
                        c = PixelColor.C(24, 29, 29);
                        if ((x + y) % 7 == 0)
                            c = PixelColor.C(55, 48, 43);
                    }
                    if (y >= 24 && y <= 42 && (x == 8 || x == 31))
                        c = PixelColor.C(33, 39, 37);
                    if (y >= 51 && y <= 54 && (x == 15 || x == 24))
                        c = PixelColor.C(226, 62, 43);
                    if (y == 52 && x >= 14 && x <= 16)
                        c = PixelColor.C(255, 156, 104);
                    if (y >= 17 && y <= 20 && (x == 14 || x == 25))
                        c = PixelColor.C(102, 42, 36);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildMonolith()
        {
            PixelTexture tex = new PixelTexture(48, 80);
            for (int y = 0; y < 80; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    float taper = y > 65 ? (y - 65) * 0.8f : 0f;
                    if (x >= 6 + taper && x <= 41 - taper && y >= 0 && y <= 79)
                    {
                        c = PixelColor.C(13, 15, 21);
                        if (x == 6 + taper || x == 41 - taper)
                            c = PixelColor.C(31, 29, 43);
                        if (PixelColor.Hash(x, y, 12) % 41 == 0)
                            c = PixelColor.C(33, 26, 48);
                        if ((y % 13 == 5 || y % 17 == 9) && x >= 15 && x <= 32)
                        {
                            bool glyph = ((x + y) % 5 != 0) && ((x - y + 80) % 7 != 0);
                            if (glyph)
                                c = PixelColor.C(127, 78, 190);
                        }
                    }
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }

        private static PixelTexture BuildScreenProp()
        {
            PixelTexture tex = new PixelTexture(40, 32);
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 40; x++)
                {
                    Color32 c = PixelColor.C(0, 0, 0, 0);
                    if (y >= 2 && y <= 26 && x >= 3 && x <= 36)
                        c = PixelColor.C(47, 54, 58);
                    if (y >= 6 && y <= 22 && x >= 7 && x <= 32)
                    {
                        c = PixelColor.C(24, 73, 65);
                        if ((y >= 9 && y <= 10 && x >= 10 && x <= 29) ||
                            (y >= 14 && y <= 15 && x >= 10 && x <= 25) ||
                            (y >= 19 && y <= 20 && x >= 10 && x <= 28))
                            c = PixelColor.C(143, 240, 184);
                        if ((x + y) % 6 == 0)
                            c = PixelColor.Scale(c, 1.13f);
                    }
                    if (y >= 0 && y <= 2 && x >= 16 && x <= 23)
                        c = PixelColor.C(35, 40, 43);
                    tex.Set(x, y, c);
                }
            }
            return tex;
        }
    }
}
