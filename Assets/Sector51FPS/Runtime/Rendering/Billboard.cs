using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Visual representation of a logical world object. Always screen-facing, never a 3D mesh.
    /// </summary>
    public sealed class Billboard
    {
        public string Id;
        public Vector2 Position;
        public PixelTexture Texture;
        public float Height;
        public float VerticalOffset;
        public float Emissive;
        public bool Visible = true;
        public bool BlocksMovement;

        public Billboard(string id, Vector2 position, PixelTexture texture, float height,
            float verticalOffset = 0f, float emissive = 0f, bool blocksMovement = false)
        {
            Id = id;
            Position = position;
            Texture = texture;
            Height = height;
            VerticalOffset = verticalOffset;
            Emissive = emissive;
            BlocksMovement = blocksMovement;
        }
    }
}
