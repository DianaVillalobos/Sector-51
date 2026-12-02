using UnityEngine;

namespace Sector51.FPS
{
    public enum TileKind
    {
        Floor,
        Wall,
        Door,
        EmergencyLight,
        ScreenWall
    }

    public struct MapTile
    {
        public TileKind Kind;
        public int Variant;
        public bool Open;

        public MapTile(TileKind kind, int variant = 0, bool open = false)
        {
            Kind = kind;
            Variant = variant;
            Open = open;
        }
    }

    /// <summary>
    /// Logical 2D world. Nothing in this class knows about the pseudo-3D presentation.
    /// </summary>
    public sealed class GridMap
    {
        private readonly MapTile[] tiles;

        public int Width { get; }
        public int Height { get; }

        public GridMap(int width, int height)
        {
            Width = Mathf.Max(2, width);
            Height = Mathf.Max(2, height);
            tiles = new MapTile[Width * Height];
            for (int i = 0; i < tiles.Length; i++)
                tiles[i] = new MapTile(TileKind.Wall, 0);
        }

        public MapTile Get(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return new MapTile(TileKind.Wall, 0);
            return tiles[y * Width + x];
        }

        public void Set(int x, int y, TileKind kind, int variant = 0, bool open = false)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height)
                return;
            tiles[y * Width + x] = new MapTile(kind, variant, open);
        }

        public void SetDoorOpen(int x, int y, bool open)
        {
            MapTile tile = Get(x, y);
            if (tile.Kind != TileKind.Door)
                return;
            tile.Open = open;
            tiles[y * Width + x] = tile;
        }

        public bool IsBlocking(int x, int y)
        {
            MapTile tile = Get(x, y);
            switch (tile.Kind)
            {
                case TileKind.Floor:
                    return false;
                case TileKind.Door:
                    return !tile.Open;
                default:
                    return true;
            }
        }

        public bool CanOccupy(Vector2 position, float radius)
        {
            int minX = Mathf.FloorToInt(position.x - radius);
            int maxX = Mathf.FloorToInt(position.x + radius);
            int minY = Mathf.FloorToInt(position.y - radius);
            int maxY = Mathf.FloorToInt(position.y + radius);
            float radiusSq = radius * radius;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!IsBlocking(x, y))
                        continue;

                    float closestX = Mathf.Clamp(position.x, x, x + 1f);
                    float closestY = Mathf.Clamp(position.y, y, y + 1f);
                    float dx = position.x - closestX;
                    float dy = position.y - closestY;
                    if (dx * dx + dy * dy < radiusSq)
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Axis-separated circular collision. Returns false if no movement was possible.
        /// </summary>
        public bool TryMove(Vector2 current, Vector2 delta, float radius, out Vector2 result)
        {
            result = current;
            bool moved = false;

            Vector2 candidate = new Vector2(result.x + delta.x, result.y);
            if (CanOccupy(candidate, radius))
            {
                result = candidate;
                moved |= Mathf.Abs(delta.x) > 0.00001f;
            }

            candidate = new Vector2(result.x, result.y + delta.y);
            if (CanOccupy(candidate, radius))
            {
                result = candidate;
                moved |= Mathf.Abs(delta.y) > 0.00001f;
            }

            return moved;
        }

        public bool HasLineOfSight(Vector2 from, Vector2 to)
        {
            float distance = Vector2.Distance(from, to);
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / 0.12f));
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                Vector2 sample = Vector2.Lerp(from, to, t);
                if (IsBlocking(Mathf.FloorToInt(sample.x), Mathf.FloorToInt(sample.y)))
                    return false;
            }
            return true;
        }
    }
}
