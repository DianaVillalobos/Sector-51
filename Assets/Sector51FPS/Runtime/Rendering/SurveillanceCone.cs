using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Floor-projected surveillance cone used by the raycasting renderer.
    /// Level 1 refreshes the list every frame from its SecurityCamera instances.
    /// </summary>
    public struct SurveillanceCone
    {
        public Vector2 Position;
        public float Angle;
        public float HalfAngle;
        public float Range;
        public bool Alert;
    }
}
