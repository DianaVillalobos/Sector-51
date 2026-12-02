using System;
using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Stalker / ambush enemy for Level 3 ("El Imitador").
    /// Disguises itself as a harmless terminal/device until Alex approaches or loses caution,
    /// then reveals its true form and hunts. Reuses GridMap movement & PlayerVitals damage.
    /// </summary>
    public sealed class MimicBrain
    {
        public enum State
        {
            Disguised,
            Chase,
            Search,
            Attack
        }

        private const float Radius = 0.24f;

        private readonly Vector2[] ambushPoints;
        private readonly PixelTexture disguisedTexture;
        private readonly PixelTexture revealedTexture;
        private readonly Action<string, float> message;
        private readonly Action<string> playCue;
        private readonly float revealRange;
        private readonly float chaseRange;
        private readonly float chaseSpeed;
        private readonly float attackRange;
        private readonly float attackDamage;
        private readonly float attackInterval;

        private int ambushIndex;
        private float attackCooldown;
        private float searchTimer;
        private Vector2 lastKnown;

        public string Id { get; }
        public Vector2 Position { get; private set; }
        public Billboard Visual { get; }
        public State CurrentState { get; private set; } = State.Disguised;
        public bool IsRevealed => CurrentState != State.Disguised;
        public bool IsAlert => CurrentState == State.Chase || CurrentState == State.Attack;
        public float DistanceToPlayer { get; private set; }

        public MimicBrain(string id, Vector2 spawn, Billboard visual, Vector2[] ambushPoints,
            PixelTexture disguisedTexture, PixelTexture revealedTexture,
            Action<string, float> message, Action<string> playCue,
            float revealRange = 4.2f, float chaseRange = 9.5f, float chaseSpeed = 2.15f,
            float attackRange = 1.05f, float attackDamage = 18f, float attackInterval = 1.15f)
        {
            Id = id;
            Position = spawn;
            Visual = visual;
            this.ambushPoints = ambushPoints;
            this.disguisedTexture = disguisedTexture;
            this.revealedTexture = revealedTexture;
            this.message = message;
            this.playCue = playCue;
            this.revealRange = revealRange;
            this.chaseRange = chaseRange;
            this.chaseSpeed = chaseSpeed;
            this.attackRange = attackRange;
            this.attackDamage = attackDamage;
            this.attackInterval = attackInterval;
            lastKnown = spawn;
            ApplyDisguiseVisual();
        }

        public void ForceReveal()
        {
            if (CurrentState != State.Disguised) return;
            Reveal(Position);
        }

        public void Tick(float dt, Vector2 playerPosition, GridMap map, PlayerVitals vitals)
        {
            attackCooldown = Mathf.Max(0f, attackCooldown - dt);
            DistanceToPlayer = Vector2.Distance(Position, playerPosition);

            bool hasLos = map.HasLineOfSight(Position, playerPosition);

            if (CurrentState == State.Disguised)
            {
                if (DistanceToPlayer <= revealRange && hasLos)
                    Reveal(playerPosition);
                return;
            }

            bool seesTarget = DistanceToPlayer <= chaseRange && hasLos;
            if (seesTarget)
            {
                lastKnown = playerPosition;
                searchTimer = 4.2f;
                CurrentState = DistanceToPlayer <= attackRange ? State.Attack : State.Chase;
            }
            else if (CurrentState == State.Chase || CurrentState == State.Attack)
            {
                CurrentState = State.Search;
            }

            if (CurrentState == State.Chase)
            {
                MoveToward(playerPosition, chaseSpeed, dt, map);
            }
            else if (CurrentState == State.Attack)
            {
                if (DistanceToPlayer > attackRange * 0.9f)
                    MoveToward(playerPosition, chaseSpeed, dt, map);
                if (DistanceToPlayer <= attackRange && attackCooldown <= 0f)
                {
                    vitals.Damage(attackDamage);
                    attackCooldown = attackInterval;
                    message?.Invoke("CONTACTO: EL IMITADOR ATACA", 1.8f);
                    playCue?.Invoke("alarm");
                }
            }
            else if (CurrentState == State.Search)
            {
                searchTimer -= dt;
                MoveToward(lastKnown, chaseSpeed * 0.78f, dt, map);
                if (searchTimer <= 0f || Vector2.Distance(Position, lastKnown) < 0.35f)
                {
                    if (ambushPoints != null && ambushPoints.Length > 0)
                    {
                        ambushIndex = (ambushIndex + 1) % ambushPoints.Length;
                        Vector2 nextAmbush = ambushPoints[ambushIndex];
                        if (Vector2.Distance(nextAmbush, playerPosition) > revealRange + 1.2f &&
                            !map.HasLineOfSight(nextAmbush, playerPosition))
                        {
                            Position = nextAmbush;
                        }
                    }
                    CurrentState = State.Disguised;
                    ApplyDisguiseVisual();
                }
            }

            Visual.Position = Position;
            Visual.Emissive = IsAlert ? 0.24f : 0.14f;
        }

        public void Teleport(Vector2 position)
        {
            Position = position;
            CurrentState = State.Disguised;
            ApplyDisguiseVisual();
        }

        private void Reveal(Vector2 target)
        {
            lastKnown = target;
            searchTimer = 4.2f;
            CurrentState = DistanceToPlayer <= attackRange ? State.Attack : State.Chase;
            if (Visual != null)
            {
                Visual.Texture = revealedTexture;
                Visual.Height = 0.94f;
                Visual.Emissive = 0.24f;
            }
            message?.Invoke("! ALERTA: IMITADOR REVELADO !", 3.2f);
            playCue?.Invoke("alarm");
        }

        private void ApplyDisguiseVisual()
        {
            if (Visual == null) return;
            Visual.Position = Position;
            Visual.Texture = disguisedTexture;
            Visual.Height = 0.70f;
            Visual.Emissive = 0.14f;
        }

        private void MoveToward(Vector2 target, float speed, float dt, GridMap map)
        {
            Vector2 delta = target - Position;
            float distance = delta.magnitude;
            if (distance < 0.001f) return;

            Vector2 step = (delta / distance) * Mathf.Min(speed * dt, distance);
            if (map.TryMove(Position, step, Radius, out Vector2 next))
                Position = next;
        }
    }
}
