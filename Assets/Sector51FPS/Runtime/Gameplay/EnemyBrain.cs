using System;
using UnityEngine;

namespace Sector51.FPS
{
    public sealed class EnemyBrain
    {
        public enum State
        {
            Patrol,
            Chase,
            Search,
            Attack
        }

        private const float Radius = 0.24f;

        private readonly Vector2[] patrolPoints;
        private readonly float detectionRange;
        private readonly float patrolSpeed;
        private readonly float chaseSpeed;
        private readonly float attackRange;
        private readonly float attackDamage;
        private readonly float attackInterval;
        private readonly string attackMessage;
        private int patrolIndex;
        private float attackCooldown;
        private float searchTimer;
        private Vector2 lastKnown;
        private Action<string, float> message;

        public string Id { get; }
        public Vector2 Position { get; private set; }
        public Billboard Visual { get; }
        public State CurrentState { get; private set; } = State.Patrol;
        public bool IsAlert => CurrentState == State.Chase || CurrentState == State.Attack;
        public float DistanceToPlayer { get; private set; }

        public EnemyBrain(string id, Vector2 spawn, Billboard visual, Vector2[] patrolPoints,
            Action<string, float> message, float detectionRange = 7.5f, float patrolSpeed = 0.85f,
            float chaseSpeed = 1.65f, float attackRange = 1.05f, float attackDamage = 16f,
            float attackInterval = 1.25f, string attackMessage = "CONTACTO: IMPACTO")
        {
            Id = id;
            Position = spawn;
            Visual = visual;
            this.patrolPoints = patrolPoints;
            this.message = message;
            this.detectionRange = detectionRange;
            this.patrolSpeed = patrolSpeed;
            this.chaseSpeed = chaseSpeed;
            this.attackRange = attackRange;
            this.attackDamage = attackDamage;
            this.attackInterval = attackInterval;
            this.attackMessage = attackMessage;
            lastKnown = spawn;
        }

        public void Tick(float dt, Vector2 playerPosition, GridMap map, PlayerVitals vitals)
        {
            attackCooldown = Mathf.Max(0f, attackCooldown - dt);
            DistanceToPlayer = Vector2.Distance(Position, playerPosition);

            bool canSee = DistanceToPlayer < detectionRange && map.HasLineOfSight(Position, playerPosition);
            if (canSee)
            {
                lastKnown = playerPosition;
                searchTimer = 3f;
                CurrentState = DistanceToPlayer < attackRange ? State.Attack : State.Chase;
            }
            else if (CurrentState == State.Chase || CurrentState == State.Attack)
            {
                CurrentState = State.Search;
            }

            if (CurrentState == State.Patrol)
            {
                MoveToward(patrolPoints[patrolIndex], patrolSpeed, dt, map);
                if (Vector2.Distance(Position, patrolPoints[patrolIndex]) < 0.35f)
                    patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            }
            else if (CurrentState == State.Chase)
            {
                MoveToward(playerPosition, chaseSpeed, dt, map);
            }
            else if (CurrentState == State.Attack)
            {
                if (DistanceToPlayer > attackRange * 0.9f)
                    MoveToward(playerPosition, chaseSpeed, dt, map);
                if (DistanceToPlayer < attackRange && attackCooldown <= 0f)
                {
                    vitals.Damage(attackDamage);
                    attackCooldown = attackInterval;
                    message?.Invoke(attackMessage, 1.5f);
                }
            }
            else
            {
                searchTimer -= dt;
                MoveToward(lastKnown, chaseSpeed * 0.72f, dt, map);
                if (searchTimer <= 0f || Vector2.Distance(Position, lastKnown) < 0.3f)
                {
                    CurrentState = State.Patrol;
                    patrolIndex = ClosestPatrolPoint();
                }
            }

            Visual.Position = Position;
            Visual.Emissive = CurrentState == State.Chase || CurrentState == State.Attack ? 0.2f : 0.06f;
        }

        public void Teleport(Vector2 position)
        {
            Position = position;
            Visual.Position = position;
            CurrentState = State.Patrol;
        }

        private void MoveToward(Vector2 target, float speed, float dt, GridMap map)
        {
            Vector2 delta = target - Position;
            if (delta.sqrMagnitude < 0.0001f)
                return;
            Vector2 step = delta.normalized * speed * dt;
            if (map.TryMove(Position, step, Radius, out Vector2 result))
                Position = result;
        }

        private int ClosestPatrolPoint()
        {
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                float distance = Vector2.Distance(Position, patrolPoints[i]);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }
    }
}
