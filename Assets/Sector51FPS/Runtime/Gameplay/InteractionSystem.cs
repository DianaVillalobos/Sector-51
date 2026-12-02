using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sector51.FPS
{
    public sealed class InteractionSystem
    {
        private const float Reach = 1.75f;
        private readonly List<IInteractable> targets;
        private float cooldown;

        public string Prompt { get; private set; }
        public IInteractable Current { get; private set; }

        public InteractionSystem(List<IInteractable> targets)
        {
            this.targets = targets;
        }

        public void Clear()
        {
            Prompt = null;
            Current = null;
        }

        public void Tick(Vector2 playerPosition, float angle, float dt, bool readInput, GameContext context)
        {
            cooldown = Mathf.Max(0f, cooldown - dt);
            Current = FindTarget(playerPosition, angle, context);
            Prompt = Current != null ? Current.GetPrompt(context) : null;

            if (readInput && Current != null && cooldown <= 0f)
            {
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                {
                    Current.Interact(context);
                    cooldown = 0.25f;
                }
            }
        }

        public string InteractNow(Vector2 playerPosition, float angle, GameContext context)
        {
            IInteractable target = FindTarget(playerPosition, angle, context);
            if (target == null)
                return "SIN OBJETO";

            target.Interact(context);
            return target.Id;
        }

        private IInteractable FindTarget(Vector2 playerPosition, float angle, GameContext context)
        {
            Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            IInteractable best = null;
            float bestScore = float.MaxValue;

            for (int i = 0; i < targets.Count; i++)
            {
                IInteractable target = targets[i];
                if (target == null || !target.Available)
                    continue;

                Vector2 toTarget = target.Position - playerPosition;
                float distance = toTarget.magnitude;
                if (distance > Reach || distance < 0.001f)
                    continue;

                float alignment = Vector2.Dot(forward, toTarget / distance);
                if (alignment < 0.45f)
                    continue;

                if (target.RequiresLineOfSight && !context.Map.HasLineOfSight(playerPosition, target.Position))
                    continue;

                float score = distance - alignment * 0.6f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = target;
                }
            }

            return best;
        }
    }
}
