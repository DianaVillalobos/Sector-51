using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Lightweight surveillance camera: sweeps, checks distance/LOS/FOV and raises an alert.
    /// It does not summon the enemy automatically, so the first level stays exploration-focused.
    /// </summary>
    public sealed class SecurityCamera
    {
        private readonly float baseAngle;
        private readonly float sweep;
        private readonly float phase;
        private readonly float range;
        private readonly float halfFov;
        private readonly Billboard visual;
        private float cooldown;
        private float alertTimer;

        public string Id { get; }
        public Vector2 Position { get; }
        public float Range => range;
        public float HalfFieldOfView => halfFov;
        public bool Alert { get; private set; }
        public bool DetectedThisFrame { get; private set; }
        public float CurrentAngle { get; private set; }

        public SecurityCamera(CameraDefinition definition, Billboard visual)
        {
            Id = definition.Id;
            Position = definition.Position;
            visual.Position = definition.Position;
            this.visual = visual;
            baseAngle = Mathf.Atan2(definition.Facing.y, definition.Facing.x);
            sweep = definition.Sweep * Mathf.Deg2Rad;
            phase = definition.Phase;
            range = definition.Range;
            halfFov = definition.FieldOfView * 0.5f * Mathf.Deg2Rad;
        }

        public void Tick(float dt, float elapsed, Vector2 playerPosition, GridMap map)
        {
            DetectedThisFrame = false;
            cooldown = Mathf.Max(0f, cooldown - dt);
            alertTimer = Mathf.Max(0f, alertTimer - dt);
            CurrentAngle = baseAngle + Mathf.Sin(elapsed * 0.7f + phase) * sweep;

            Vector2 toPlayer = playerPosition - Position;
            float distance = toPlayer.magnitude;
            bool sees = distance < range && distance > 0.01f;
            if (sees)
            {
                float targetAngle = Mathf.Atan2(toPlayer.y, toPlayer.x);
                float delta = Mathf.Abs(Mathf.DeltaAngle(CurrentAngle * Mathf.Rad2Deg,
                    targetAngle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                sees = delta < halfFov && map.HasLineOfSight(Position, playerPosition);
            }

            if (sees && cooldown <= 0f)
            {
                DetectedThisFrame = true;
                cooldown = 5f;
                alertTimer = 2.6f;
            }

            Alert = alertTimer > 0f;
            if (visual != null)
            {
                float blink = Alert ? (Mathf.FloorToInt(elapsed * 6f) % 2 == 0 ? 0.62f : 0.2f) : 0.1f;
                visual.Emissive = blink;
            }
        }
    }
}
