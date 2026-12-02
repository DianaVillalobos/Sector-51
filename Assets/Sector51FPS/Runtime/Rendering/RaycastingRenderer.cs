using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Pseudo-3D raycast renderer over the logical 2D grid.
    /// Produces walls, textured floor/ceiling, depth-tested billboards, simulated flashlight
    /// lighting, fog, scanlines and vignette into a low-resolution pixel buffer.
    /// </summary>
    public sealed class RaycastingRenderer
    {
        private const float PlaneScale = 0.72f;
        private const float ProjectionScale = 0.92f;

        private readonly FrameBuffer surface;
        private readonly GridMap map;
        private readonly TextureLibrary textures;
        private LightField lights;
        private readonly float[] depth;
        private readonly float[] rayDirX;
        private readonly float[] rayDirY;
        private readonly float[] coneByX;
        private readonly float[] lightRowIntensity;
        private readonly float[] lightRowWarm;
        private readonly float[] lightRowCool;
        private readonly float[] lightRowAmber;
        private readonly int[] postVignette;
        private readonly bool ambientDust;
        private readonly byte[] noiseTable;
        private readonly int[] grainOffset;
        private readonly List<SpriteProjection> projections = new List<SpriteProjection>();

        private static readonly Color32 FogColor = PixelColor.C(8, 12, 18);
        private static readonly Color32 WarmLight = PixelColor.C(255, 91, 52);
        private static readonly Color32 CoolLight = PixelColor.C(78, 132, 200);
        private static readonly Color32 AmberLight = PixelColor.C(236, 206, 116);
        private static readonly Color32 ScanCone = PixelColor.C(208, 136, 46);
        private static readonly Color32 AlertCone = PixelColor.C(226, 52, 42);

        /// <summary>Floor cones refreshed by Level 1. TestChamber leaves the list empty.</summary>
        public readonly List<SurveillanceCone> SurveillanceCones = new List<SurveillanceCone>();

        public float CenterWallDistance { get; private set; }
        public float FloorMs { get; private set; }
        public float WallMs { get; private set; }
        public float BillboardMs { get; private set; }
        public float PostMs { get; private set; }

        public RaycastingRenderer(FrameBuffer surface, GridMap map, TextureLibrary textures,
            LightField lights, bool ambientDust = false)
        {
            this.surface = surface;
            this.map = map;
            this.textures = textures;
            this.lights = lights;
            this.ambientDust = ambientDust;

            int width = surface.Width;
            depth = new float[width];
            rayDirX = new float[width];
            rayDirY = new float[width];
            coneByX = new float[width];
            lightRowIntensity = new float[width + 1];
            lightRowWarm = new float[width + 1];
            lightRowCool = new float[width + 1];
            lightRowAmber = new float[width + 1];

            postVignette = new int[width * surface.Height];
            noiseTable = new byte[postVignette.Length];
            float halfW = width * 0.5f;
            float halfH = surface.Height * 0.5f;
            for (int y = 0; y < surface.Height; y++)
            {
                float dy = (y - halfH) / halfH;
                float dy2 = dy * dy;
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - halfW) / halfW;
                    float radius = Mathf.Clamp01(dx * dx + dy2);
                    postVignette[row + x] = (int)((1f - 0.42f * radius) * 256f);
                    noiseTable[row + x] = (byte)(PixelColor.Hash(x, y, 3) % 15);
                }
            }

            grainOffset = new int[15];
            for (int i = 0; i < grainOffset.Length; i++)
                grainOffset[i] = (int)((i - 7) * 0.006f * 256f);
        }

        /// <summary>Rebakes static lighting after Level 1 changes its power state.</summary>
        public void RebuildLights(IReadOnlyList<LightSource> sources)
        {
            lights.Rebuild(sources);
        }

        /// <summary>pitch is a -1..1 horizon offset for gentle vertical mouse look; 0 keeps TestChamber unchanged.</summary>
        public void Render(Vector2 position, float angle, float viewBob, Flashlight flashlight,
            IReadOnlyList<Billboard> billboards, int frame, float pitch = 0f)
        {
            float dirX = Mathf.Cos(angle);
            float dirY = Mathf.Sin(angle);
            float planeX = -dirY * PlaneScale;
            float planeY = dirX * PlaneScale;
            float horizon = surface.Height * 0.5f + viewBob + pitch * surface.Height * 0.5f;

            for (int x = 0; x < surface.Width; x++)
            {
                float cameraX = 2f * x / surface.Width - 1f;
                rayDirX[x] = dirX + planeX * cameraX;
                rayDirY[x] = dirY + planeY * cameraX;
                float edgeFalloff = Mathf.Clamp01(1f - Mathf.Abs(cameraX) * 0.72f);
                coneByX[x] = flashlight.Enabled ? Mathf.Pow(edgeFalloff, 0.65f) : 0f;
            }

            Stopwatch watch = Stopwatch.StartNew();
            DrawFloorAndCeiling(position, dirX, dirY, planeX, planeY, horizon, flashlight);
            FloorMs = (float)watch.Elapsed.TotalMilliseconds;

            watch.Restart();
            DrawWalls(position, horizon, flashlight);
            WallMs = (float)watch.Elapsed.TotalMilliseconds;

            watch.Restart();
            DrawBillboards(position, dirX, dirY, planeX, planeY, horizon, flashlight, billboards);
            BillboardMs = (float)watch.Elapsed.TotalMilliseconds;

            watch.Restart();
            ApplyCrtPostProcess(frame);
            PostMs = (float)watch.Elapsed.TotalMilliseconds;
        }

        private void DrawFloorAndCeiling(Vector2 position, float dirX, float dirY,
            float planeX, float planeY, float horizon, Flashlight flashlight)
        {
            float leftX = dirX - planeX;
            float leftY = dirY - planeY;
            float rightX = dirX + planeX;
            float rightY = dirY + planeY;
            float halfHeight = surface.Height * 0.5f;
            int width = surface.Width;

            for (int y = 0; y < surface.Height; y++)
            {
                bool isFloor = y < horizon;
                float p = isFloor ? (horizon - y - 0.5f) : (y - horizon + 0.5f);
                int row = y * width;

                if (p < 0.75f)
                {
                    Color32 horizonColor = PixelColor.C(7, 10, 15);
                    for (int x = 0; x < width; x++)
                        surface.Pixels[row + x] = horizonColor;
                    continue;
                }

                float rowDistance = halfHeight / p;
                if (rowDistance > 26f)
                {
                    for (int x = 0; x < width; x++)
                        surface.Pixels[row + x] = FogColor;
                    continue;
                }

                float stepX = rowDistance * (rightX - leftX) / width;
                float stepY = rowDistance * (rightY - leftY) / width;
                float worldX = position.x + rowDistance * leftX;
                float worldY = position.y + rowDistance * leftY;
                PixelTexture texture = isFloor ? textures.Floor : textures.Ceiling;
                float distanceFade = Mathf.Clamp01(1f - rowDistance / flashlight.Range);

                // Static light varies slowly: sample every 16th column and interpolate.
                for (int sample = 0; ; sample++)
                {
                    int sampleX = sample << 4;
                    if (sampleX > width)
                        sampleX = width;
                    LightSample light = lights.Sample(worldX + sampleX * stepX, worldY + sampleX * stepY);
                    lightRowIntensity[sampleX] = light.Intensity;
                    lightRowWarm[sampleX] = light.Warm;
                    lightRowCool[sampleX] = light.Cool;
                    lightRowAmber[sampleX] = light.Amber;
                    if (sampleX >= width)
                        break;
                }

                float shade = isFloor ? 1f : 0.72f;
                float coneBase = distanceFade * flashlight.Intensity * shade;
                int fogQ8 = FogWeight(rowDistance);
                Color32[] texturePixels = texture.Pixels;
                int textureWidth = texture.Width;
                int textureHeight = texture.Height;
                Color32[] destination = surface.Pixels;
                float texPosX = (worldX - FastFloor(worldX)) * textureWidth;
                float texPosY = (worldY - FastFloor(worldY)) * textureHeight;
                float texStepX = stepX * textureWidth;
                float texStepY = stepY * textureHeight;

                for (int x = 0; x < width; x++)
                {
                    int texX = (int)texPosX;
                    int texY = (int)texPosY;
                    if (texX >= textureWidth) texX -= textureWidth;
                    else if (texX < 0) texX += textureWidth;
                    if (texY >= textureHeight) texY -= textureHeight;
                    else if (texY < 0) texY += textureHeight;
                    Color32 source = texturePixels[texY * textureWidth + texX];

                    int block = x & ~15;
                    int next = block + 16;
                    if (next > width) next = width;
                    float blend = (x - block) * 0.0625f;
                    float intensity = lightRowIntensity[block] +
                        (lightRowIntensity[next] - lightRowIntensity[block]) * blend;
                    float warm = lightRowWarm[block] +
                        (lightRowWarm[next] - lightRowWarm[block]) * blend;
                    float cool = lightRowCool[block] +
                        (lightRowCool[next] - lightRowCool[block]) * blend;
                    float amber = lightRowAmber[block] +
                        (lightRowAmber[next] - lightRowAmber[block]) * blend;

                    float cone = coneByX[x] * coneBase;
                    Color32 pixel = LitFast(source, cone, intensity, warm, 0f, fogQ8, cool, amber);
                    if (isFloor && TryGetConeTint(worldX, worldY, out Color32 coneTint, out float coneAmount))
                        pixel = PixelColor.Mix(pixel, coneTint, coneAmount);
                    destination[row + x] = pixel;

                    texPosX += texStepX;
                    if (texPosX >= textureWidth) texPosX -= textureWidth;
                    else if (texPosX < 0f) texPosX += textureWidth;
                    texPosY += texStepY;
                    if (texPosY >= textureHeight) texPosY -= textureHeight;
                    else if (texPosY < 0f) texPosY += textureHeight;
                    worldX += stepX;
                    worldY += stepY;
                }
            }
        }

        private bool TryGetConeTint(float x, float y, out Color32 tint, out float amount)
        {
            tint = ScanCone;
            amount = 0f;
            int count = SurveillanceCones.Count;
            if (count == 0)
                return false;

            float now = Time.time;
            for (int i = 0; i < count; i++)
            {
                SurveillanceCone cone = SurveillanceCones[i];
                float dx = x - cone.Position.x;
                float dy = y - cone.Position.y;
                float distanceSq = dx * dx + dy * dy;
                float rangeSq = cone.Range * cone.Range;
                if (distanceSq > rangeSq || distanceSq < 0.04f)
                    continue;

                float angle = Mathf.Atan2(dy, dx);
                float delta = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg,
                    cone.Angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                if (delta > cone.HalfAngle)
                    continue;

                float distance = Mathf.Sqrt(distanceSq);
                float fade = 1f - distance / cone.Range;
                float edge = 1f - delta / cone.HalfAngle;
                float pulse = 0.78f + 0.22f * Mathf.Sin(now * 4.2f + i * 1.7f);
                float edgeBand = edge < 0.16f ? 0.22f : 0f;
                amount = Mathf.Clamp01(0.1f + fade * 0.2f + edgeBand) * pulse;
                tint = cone.Alert ? AlertCone : ScanCone;
                return amount > 0.02f;
            }

            return false;
        }

        private void DrawWalls(Vector2 position, float horizon, Flashlight flashlight)
        {
            int width = surface.Width;
            int height = surface.Height;
            float distanceFadeBase = flashlight.Range;

            for (int x = 0; x < width; x++)
            {
                float rayX = rayDirX[x];
                float rayY = rayDirY[x];
                int mapX = Mathf.FloorToInt(position.x);
                int mapY = Mathf.FloorToInt(position.y);

                float deltaX = Mathf.Abs(rayX) < 0.000001f ? 1e8f : Mathf.Abs(1f / rayX);
                float deltaY = Mathf.Abs(rayY) < 0.000001f ? 1e8f : Mathf.Abs(1f / rayY);
                float sideX;
                float sideY;
                int stepX;
                int stepY;

                if (rayX < 0f)
                {
                    sideX = (position.x - mapX) * deltaX;
                    stepX = -1;
                }
                else
                {
                    sideX = (mapX + 1f - position.x) * deltaX;
                    stepX = 1;
                }

                if (rayY < 0f)
                {
                    sideY = (position.y - mapY) * deltaY;
                    stepY = -1;
                }
                else
                {
                    sideY = (mapY + 1f - position.y) * deltaY;
                    stepY = 1;
                }

                int side = 0;
                MapTile tile = map.Get(mapX, mapY);
                bool hit = false;
                for (int guard = 0; guard < 128; guard++)
                {
                    if (sideX < sideY)
                    {
                        sideX += deltaX;
                        mapX += stepX;
                        side = 0;
                    }
                    else
                    {
                        sideY += deltaY;
                        mapY += stepY;
                        side = 1;
                    }

                    if (mapX < 0 || mapY < 0 || mapX >= map.Width || mapY >= map.Height)
                    {
                        tile = new MapTile(TileKind.Wall, 0);
                        hit = true;
                        break;
                    }

                    tile = map.Get(mapX, mapY);
                    if (map.IsBlocking(mapX, mapY))
                    {
                        hit = true;
                        break;
                    }
                }

                if (!hit)
                {
                    depth[x] = 64f;
                    continue;
                }

                float distance = side == 0 ? sideX - deltaX : sideY - deltaY;
                distance = Mathf.Max(0.05f, distance);
                depth[x] = distance;
                if (x == width / 2)
                    CenterWallDistance = distance;

                float wallHit = side == 0
                    ? position.y + distance * rayY
                    : position.x + distance * rayX;
                wallHit -= Mathf.Floor(wallHit);

                PixelTexture texture = textures.GetWall(tile);
                int texX = Mathf.FloorToInt(wallHit * texture.Width);
                if (texX < 0) texX = 0;
                else if (texX >= texture.Width) texX = texture.Width - 1;
                if ((side == 0 && rayX > 0f) || (side == 1 && rayY < 0f))
                    texX = texture.Width - texX - 1;

                float lineHeight = height * ProjectionScale / distance;
                int drawStart = Mathf.FloorToInt(horizon - lineHeight * 0.5f);
                int drawEnd = Mathf.CeilToInt(horizon + lineHeight * 0.5f);
                float distanceFade = Mathf.Clamp01(1f - distance / distanceFadeBase);
                float cone = coneByX[x] * distanceFade * flashlight.Intensity;
                LightSample staticLight = lights.Sample(position.x + rayX * distance, position.y + rayY * distance);
                float emissive = tile.Kind == TileKind.EmergencyLight ? 0.42f
                    : tile.Kind == TileKind.ScreenWall ? 0.3f
                    : tile.Kind == TileKind.Door ? 0.06f
                    : 0f;
                float sideShade = side == 1 ? 0.76f : 1f;
                int wallFogQ8 = FogWeight(distance);
                Color32[] texturePixels = texture.Pixels;
                int textureWidth = texture.Width;
                int textureHeight = texture.Height;

                for (int y = Mathf.Max(0, drawStart); y <= Mathf.Min(height - 1, drawEnd); y++)
                {
                    int texY = Mathf.FloorToInt((y - drawStart) / lineHeight * textureHeight);
                    if (texY < 0) texY = 0;
                    else if (texY >= textureHeight) texY = textureHeight - 1;
                    Color32 source = texturePixels[texY * textureWidth + texX];
                    surface.Set(x, y, LitFast(source, cone * sideShade, staticLight.Intensity,
                        staticLight.Warm, emissive, wallFogQ8, staticLight.Cool, staticLight.Amber));
                }
            }
        }

        private void DrawBillboards(Vector2 position, float dirX, float dirY,
            float planeX, float planeY, float horizon, Flashlight flashlight, IReadOnlyList<Billboard> billboards)
        {
            float det = planeX * dirY - dirX * planeY;
            if (Mathf.Abs(det) < 0.00001f)
                return;
            float invDet = 1f / det;

            projections.Clear();
            for (int i = 0; i < billboards.Count; i++)
            {
                Billboard billboard = billboards[i];
                if (billboard == null || !billboard.Visible || billboard.Texture == null)
                    continue;

                float relX = billboard.Position.x - position.x;
                float relY = billboard.Position.y - position.y;
                float transformX = invDet * (dirY * relX - dirX * relY);
                float transformY = invDet * (-planeY * relX + planeX * relY);
                if (transformY <= 0.12f || transformY > 28f)
                    continue;

                float screenX = surface.Width * 0.5f * (1f + transformX / transformY);
                float projected = surface.Height * ProjectionScale / transformY;
                float spriteHeight = projected * billboard.Height;
                float spriteWidth = spriteHeight * billboard.Texture.Width / billboard.Texture.Height;
                if (spriteWidth < 0.5f || spriteHeight < 0.5f)
                    continue;

                projections.Add(new SpriteProjection(billboard, transformY, screenX, spriteWidth, spriteHeight, projected));
            }

            projections.Sort((a, b) => b.Depth.CompareTo(a.Depth));

            for (int p = 0; p < projections.Count; p++)
            {
                SpriteProjection sprite = projections[p];
                PixelTexture texture = sprite.Billboard.Texture;
                float startX = sprite.ScreenX - sprite.Width * 0.5f;
                float startY = horizon - sprite.Projected * 0.5f + sprite.Projected * sprite.Billboard.VerticalOffset;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(startX));
                int x1 = Mathf.Min(surface.Width - 1, Mathf.CeilToInt(startX + sprite.Width));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(startY));
                int y1 = Mathf.Min(surface.Height - 1, Mathf.CeilToInt(startY + sprite.Height));
                if (x1 < x0 || y1 < y0)
                    continue;

                LightSample staticLight = lights.Sample(sprite.Billboard.Position.x, sprite.Billboard.Position.y);
                float distanceFade = Mathf.Clamp01(1f - sprite.Depth / flashlight.Range);
                int spriteFogQ8 = FogWeight(sprite.Depth);
                Color32[] texturePixels = texture.Pixels;
                int textureWidth = texture.Width;
                int textureHeight = texture.Height;

                for (int x = x0; x <= x1; x++)
                {
                    if (sprite.Depth >= depth[x])
                        continue;

                    int texX = Mathf.Clamp(Mathf.FloorToInt((x - startX) / sprite.Width * textureWidth), 0, textureWidth - 1);
                    float cone = flashlight.Enabled
                        ? coneByX[x] * distanceFade * flashlight.Intensity
                        : 0f;

                    for (int y = y0; y <= y1; y++)
                    {
                        int texY = Mathf.Clamp(Mathf.FloorToInt((y - startY) / sprite.Height * textureHeight), 0, textureHeight - 1);
                        Color32 source = texturePixels[texY * textureWidth + texX];
                        if (source.a == 0)
                            continue;

                        Color32 lit = LitFast(source, cone, staticLight.Intensity,
                            staticLight.Warm, sprite.Billboard.Emissive, spriteFogQ8,
                            staticLight.Cool, staticLight.Amber);
                        Color32 background = surface.Get(x, y);
                        int alpha = source.a;
                        if (alpha > 256) alpha = 256;
                        Color32 blended = PixelColor.MixQ8(background, lit, alpha);
                        blended.a = 255;
                        surface.Set(x, y, blended);
                    }
                }
            }
        }

        private static int FastFloor(float value)
        {
            int floor = (int)value;
            if (value < 0f && floor != value)
                floor--;
            return floor;
        }

        private static int FogWeight(float distance)
        {
            float fog = (distance - 3.2f) / 12.5f;
            if (fog < 0f) fog = 0f;
            else if (fog > 1f) fog = 1f;
            return (int)(fog * 0.68f * 256f);
        }

        private Color32 LitFast(Color32 source, float cone, float staticIntensity,
            float staticWarm, float emissive, int fogQ8, float staticCool = 0f, float staticAmber = 0f)
        {
            int luminance = (int)(29.44f + cone * 286.72f + staticIntensity * 209.92f + emissive * 256f + 0.5f);
            if (luminance < 14) luminance = 14;
            else if (luminance > 473) luminance = 473;

            Color32 result = PixelColor.ScaleQ8(source, luminance);
            if (staticWarm > 0.001f)
            {
                int warm = (int)(staticWarm * 40.96f);
                if (warm > 256) warm = 256;
                result = PixelColor.MixQ8(result, WarmLight, warm);
            }
            if (staticCool > 0.001f)
            {
                int cool = (int)(staticCool * 30.72f);
                if (cool > 256) cool = 256;
                result = PixelColor.MixQ8(result, CoolLight, cool);
            }
            if (staticAmber > 0.001f)
            {
                int amber = (int)(staticAmber * 38.40f);
                if (amber > 256) amber = 256;
                result = PixelColor.MixQ8(result, AmberLight, amber);
            }
            if (fogQ8 > 0)
                result = PixelColor.MixQ8(result, FogColor, fogQ8 > 256 ? 256 : fogQ8);
            return result;
        }

        private void ApplyCrtPostProcess(int frame)
        {
            int width = surface.Width;
            int height = surface.Height;
            Color32[] pixels = surface.Pixels;

            for (int y = 0; y < height; y++)
            {
                int scanline = y % 3 == 0 ? 230 : 256;
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    int index = row + x;
                    int multiplier = (scanline * postVignette[index] *
                        (256 + grainOffset[noiseTable[index]])) >> 16;
                    pixels[index] = PixelColor.ScaleQ8(pixels[index], multiplier);
                }
            }

            if (ambientDust)
            {
                Color32 dust = PixelColor.C(126, 138, 148);
                for (int i = 0; i < 52; i++)
                {
                    int x = (PixelColor.Hash(i, frame >> 3, 77) + frame * 2) % width;
                    int y = (PixelColor.Hash(i, frame >> 4, 181) + frame) % height;
                    int index = y * width + x;
                    pixels[index] = PixelColor.MixQ8(pixels[index], dust, 18 + (i & 7));
                }
            }
        }

        private struct SpriteProjection
        {
            public readonly Billboard Billboard;
            public readonly float Depth;
            public readonly float ScreenX;
            public readonly float Width;
            public readonly float Height;
            public readonly float Projected;

            public SpriteProjection(Billboard billboard, float depth, float screenX,
                float width, float height, float projected)
            {
                Billboard = billboard;
                Depth = depth;
                ScreenX = screenX;
                Width = width;
                Height = height;
                Projected = projected;
            }
        }
    }
}
