using UnityEngine;

namespace Sector51.FPS
{
    public sealed class PlayerVitals
    {
        public const float MaxHealth = 100f;

        public float Health { get; private set; } = MaxHealth;
        public float DamageFlash { get; private set; }
        public bool IsAlive => Health > 0f;

        public void Damage(float amount)
        {
            if (!IsAlive)
                return;
            Health = Mathf.Max(0f, Health - amount);
            DamageFlash = 1f;
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f)
                return;
            Health = Mathf.Min(MaxHealth, Health + amount);
        }

        public void SetHealthForDebug(float value)
        {
            Health = Mathf.Clamp(value, 0f, MaxHealth);
            DamageFlash = 0f;
        }

        public void Tick(float dt)
        {
            DamageFlash = Mathf.Max(0f, DamageFlash - dt * 1.8f);
        }
    }
}
