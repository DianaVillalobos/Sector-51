using UnityEngine;
using UnityEngine.InputSystem;

namespace Sector51.FPS
{
    public sealed class Flashlight
    {
        public const float MaxBattery = 100f;
        // 1.6 f/s gives ~62.5 s of continuous light (37.5% longer than the previous 2.2 f/s).
        private const float DrainPerSecond = 1.6f;

        private float flickerPhase;

        public bool Enabled { get; private set; } = true;
        public float Battery { get; private set; } = MaxBattery;
        public float Intensity { get; private set; } = 1f;
        public float Range { get; } = 11f;

        public void Tick(float dt, bool readInput)
        {
            if (readInput)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null && keyboard.fKey.wasPressedThisFrame && Battery > 0f)
                    Enabled = !Enabled;
            }

            if (Enabled)
            {
                Battery = Mathf.Max(0f, Battery - DrainPerSecond * dt);
                if (Battery <= 0f)
                    Enabled = false;

                flickerPhase += dt * 23f;
                float noise = Mathf.Sin(flickerPhase * 3.1f) * 0.04f + Mathf.Sin(flickerPhase * 7.7f) * 0.025f;
                float lowBatteryPenalty = Battery < 18f ? Mathf.Sin(flickerPhase * 11f) * 0.09f : 0f;
                Intensity = Mathf.Clamp01(0.94f + noise + lowBatteryPenalty);
            }
            else
            {
                Intensity = 0f;
            }
        }

        public void ToggleForDebug(bool on)
        {
            if (on && Battery <= 0f)
                return;
            Enabled = on;
        }

        public void AddBattery(float amount)
        {
            Battery = Mathf.Min(MaxBattery, Battery + amount);
            if (Battery > 0f && !Enabled)
                Enabled = true;
        }

        public void SetBatteryForDebug(float value)
        {
            Battery = Mathf.Clamp(value, 0f, MaxBattery);
            if (Battery <= 0f)
                Enabled = false;
        }
    }
}
