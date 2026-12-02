using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sector51.FPS
{
    /// <summary>
    /// Logical first-person movement over the 2D grid. Alex is never represented visually.
    /// </summary>
    public sealed class FirstPersonController
    {
        private const float Radius = 0.22f;
        private const float WalkSpeed = 2.35f;
        private const float SprintSpeed = 3.9f;
        private const float KeyboardTurnSpeed = 105f;

        private readonly FpsTuningSettings tuning;
        private Vector2 smoothedMouseDelta;
        private bool mouseWasLocked;
        private float bobPhase;

        public Vector2 Position { get; private set; }
        public float Angle { get; private set; }
        public float ViewBob { get; private set; }
        public bool IsSprinting { get; private set; }

        /// <summary>Small vertical look offset used by the pseudo-3D horizon. -1..1.</summary>
        public float VerticalLook { get; private set; }

        public FirstPersonController(Vector2 spawn, float angle, FpsTuningSettings settings = null)
        {
            Position = spawn;
            Angle = angle;
            tuning = settings != null ? settings : FpsTuningSettings.Load();
        }

        public void Teleport(Vector2 position, float angle)
        {
            Position = position;
            Angle = angle;
            bobPhase = 0f;
            ViewBob = 0f;
            smoothedMouseDelta = Vector2.zero;
            mouseWasLocked = false;
        }

        /// <summary>
        /// Deterministic entry point for the same smoothing path used by the mouse.
        /// Used by validation hooks; arrow-key turning is deliberately not routed here.
        /// </summary>
        public void ApplyMouseLook(Vector2 delta)
        {
            ApplyMouseLookDelta(delta, 1f / 60f);
        }

        public void Tick(GridMap map, float dt, bool readInput, IReadOnlyList<Billboard> obstacles)
        {
            float turnInput = 0f;
            float forward = 0f;
            float strafe = 0f;

            if (readInput)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.leftArrowKey.isPressed)
                        turnInput -= 1f;
                    if (keyboard.rightArrowKey.isPressed)
                        turnInput += 1f;

                    forward = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                    strafe = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                    IsSprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                }

                Mouse mouse = Mouse.current;
                if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    // The first frame after locking can contain a large synthetic delta.
                    // Discard it and ease subsequent deltas to prevent camera jumps.
                    if (!mouseWasLocked)
                    {
                        smoothedMouseDelta = Vector2.zero;
                        mouseWasLocked = true;
                    }
                    else
                    {
                        ApplyMouseLookDelta(mouse.delta.ReadValue(), dt);
                    }
                }
                else
                {
                    mouseWasLocked = false;
                    smoothedMouseDelta = Vector2.zero;
                }
            }

            Angle += turnInput * KeyboardTurnSpeed * Mathf.Deg2Rad * dt;

            float cos = Mathf.Cos(Angle);
            float sin = Mathf.Sin(Angle);
            Vector2 forwardDir = new Vector2(cos, sin);
            Vector2 rightDir = new Vector2(-sin, cos);

            float length = Mathf.Clamp01(Mathf.Sqrt(forward * forward + strafe * strafe));
            Vector2 move = length > 0f
                ? (forwardDir * forward + rightDir * strafe).normalized * length
                : Vector2.zero;

            float speed = IsSprinting ? SprintSpeed : WalkSpeed;
            Vector2 delta = move * speed * dt;
            if (delta.sqrMagnitude > 0.000001f)
            {
                Vector2 xCandidate = new Vector2(Position.x + delta.x, Position.y);
                if (CanStand(xCandidate, map, obstacles))
                    Position = xCandidate;

                Vector2 yCandidate = new Vector2(Position.x, Position.y + delta.y);
                if (CanStand(yCandidate, map, obstacles))
                    Position = yCandidate;
            }

            bobPhase += dt * (IsSprinting ? 13f : 9f) * length;
            ViewBob = Mathf.Sin(bobPhase) * 1.4f * length;
        }

        private void ApplyMouseLookDelta(Vector2 raw, float dt)
        {
            float limit = tuning.maxMouseDeltaPixels;
            Vector2 clamped = new Vector2(Mathf.Clamp(raw.x, -limit, limit),
                Mathf.Clamp(raw.y, -limit, limit));

            // 0.28 of the remaining delta per frame at 60 fps, rescaled for other frame rates.
            float frameFollow = 1f - Mathf.Clamp01(tuning.mouseSmoothing);
            float follow = 1f - Mathf.Pow(1f - frameFollow, Mathf.Clamp(dt * 60f, 0f, 4f));
            smoothedMouseDelta.x = Mathf.Lerp(smoothedMouseDelta.x, clamped.x, follow);
            smoothedMouseDelta.y = Mathf.Lerp(smoothedMouseDelta.y, clamped.y, follow);

            float yawStep = smoothedMouseDelta.x * tuning.horizontalSensitivity;
            float maxYaw = tuning.maxYawStepDegrees * Mathf.Deg2Rad;
            yawStep = Mathf.Clamp(yawStep, -maxYaw, maxYaw);

            float pitchStep = -smoothedMouseDelta.y * tuning.verticalSensitivity;
            float maxPitch = tuning.maxPitchStepDegrees * Mathf.Deg2Rad;
            pitchStep = Mathf.Clamp(pitchStep, -maxPitch, maxPitch);

            Angle += yawStep;
            VerticalLook = Mathf.Clamp(VerticalLook + pitchStep,
                -tuning.maxVerticalLook, tuning.maxVerticalLook);
        }

        public bool CanStand(Vector2 position, GridMap map, IReadOnlyList<Billboard> obstacles)
        {
            if (!map.CanOccupy(position, Radius))
                return false;

            if (obstacles == null)
                return true;

            for (int i = 0; i < obstacles.Count; i++)
            {
                Billboard obstacle = obstacles[i];
                if (obstacle == null || !obstacle.Visible || !obstacle.BlocksMovement)
                    continue;
                if (Vector2.Distance(position, obstacle.Position) < Radius + 0.3f)
                    return false;
            }

            return true;
        }
    }
}
