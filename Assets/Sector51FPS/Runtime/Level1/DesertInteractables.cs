using System;
using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Level 1 interactables built on the existing IInteractable / InteractionSystem contract.
    /// Quest gating lives here so TestChamber's PropInteractable and DoorInteractable stay intact.
    /// </summary>
    public sealed class QuestInteractable : IInteractable
    {
        private readonly Func<GameContext, bool> canInteract;
        private readonly Action<GameContext> onInteract;
        private readonly Billboard visual;
        private readonly bool consumeOnUse;
        private bool consumed;

        public string Id { get; }
        public Vector2 Position { get; }
        public bool Available => !consumed;
        public bool RequiresLineOfSight => true;
        public string Prompt { get; }
        public string LockedPrompt { get; }
        public string LockedMessage { get; }

        public QuestInteractable(string id, Vector2 position, string prompt, string lockedPrompt,
            string lockedMessage, Func<GameContext, bool> canInteract, Action<GameContext> onInteract,
            Billboard visual = null, bool consumeOnUse = true)
        {
            Id = id;
            Position = position;
            Prompt = prompt;
            LockedPrompt = lockedPrompt;
            LockedMessage = lockedMessage;
            this.canInteract = canInteract;
            this.onInteract = onInteract;
            this.visual = visual;
            this.consumeOnUse = consumeOnUse;
        }

        public string GetPrompt(GameContext context)
        {
            return canInteract != null && !canInteract(context) ? LockedPrompt : Prompt;
        }

        public void Interact(GameContext context)
        {
            if (canInteract != null && !canInteract(context))
            {
                context.Message(LockedMessage, 3f);
                return;
            }

            onInteract?.Invoke(context);
            if (consumeOnUse)
            {
                consumed = true;
                if (visual != null) visual.Visible = false;
            }
        }
    }

    /// <summary>Door that only unlocks after a specific objective. Reuses GridMap door tiles.</summary>
    public sealed class QuestDoorInteractable : IInteractable
    {
        private readonly int x;
        private readonly int y;
        private readonly Func<int> stage;
        private readonly int requiredStage;
        private readonly Func<GameContext, bool> canOpen;
        private readonly Func<GameContext, string> lockedMessageProvider;
        private readonly Action onOpened;

        public string Id { get; }
        public Vector2 Position => new Vector2(x + 0.5f, y + 0.5f);
        public bool Available => true;
        public bool RequiresLineOfSight => false;
        public string LockedMessage { get; }

        public QuestDoorInteractable(string id, int x, int y, Func<int> stage, int requiredStage,
            string lockedMessage, Func<GameContext, bool> canOpen = null,
            Func<GameContext, string> lockedMessageProvider = null, Action onOpened = null)
        {
            Id = id;
            this.x = x;
            this.y = y;
            this.stage = stage;
            this.requiredStage = requiredStage;
            LockedMessage = lockedMessage;
            this.canOpen = canOpen;
            this.lockedMessageProvider = lockedMessageProvider;
            this.onOpened = onOpened;
        }

        private bool IsUnlocked(GameContext context)
        {
            return stage() >= requiredStage && (canOpen == null || canOpen(context));
        }

        public string GetPrompt(GameContext context)
        {
            if (!IsUnlocked(context))
                return "E PUERTA BLOQUEADA";
            return context.Map.Get(x, y).Open ? "E CERRAR PUERTA" : "E ABRIR PUERTA";
        }

        public void Interact(GameContext context)
        {
            if (!IsUnlocked(context))
            {
                string message = lockedMessageProvider != null
                    ? lockedMessageProvider(context)
                    : LockedMessage;
                context.Message(string.IsNullOrEmpty(message) ? LockedMessage : message, 3.2f);
                return;
            }

            MapTile tile = context.Map.Get(x, y);
            bool opening = !tile.Open;
            context.Map.SetDoorOpen(x, y, opening);
            context.Message(opening ? "PUERTA ABIERTA" : "PUERTA CERRADA", 2f);
            context.Sound("door");
            if (opening) onOpened?.Invoke();
        }
    }
}
