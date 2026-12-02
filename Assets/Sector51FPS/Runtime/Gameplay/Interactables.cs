using UnityEngine;

namespace Sector51.FPS
{
    public interface IInteractable
    {
        string Id { get; }
        Vector2 Position { get; }
        bool Available { get; }
        bool RequiresLineOfSight { get; }
        string GetPrompt(GameContext context);
        void Interact(GameContext context);
    }

    public sealed class DoorInteractable : IInteractable
    {
        private readonly int x;
        private readonly int y;

        public string Id { get; }
        public Vector2 Position => new Vector2(x + 0.5f, y + 0.5f);
        public bool Available => true;
        public bool RequiresLineOfSight => false;

        public DoorInteractable(string id, int x, int y)
        {
            Id = id;
            this.x = x;
            this.y = y;
        }

        public string GetPrompt(GameContext context)
        {
            MapTile tile = context.Map.Get(x, y);
            return tile.Open ? "E CERRAR PUERTA" : "E ABRIR PUERTA";
        }

        public void Interact(GameContext context)
        {
            MapTile tile = context.Map.Get(x, y);
            context.Map.SetDoorOpen(x, y, !tile.Open);
            context.Message(tile.Open ? "PUERTA CERRADA" : "PUERTA DESBLOQUEADA", 2f);
        }
    }

    public sealed class PropInteractable : IInteractable
    {
        private readonly PropKind kind;
        private bool consumed;

        public string Id { get; }
        public Billboard Visual { get; }
        public Vector2 Position => Visual.Position;
        public bool Available => !consumed;
        public bool RequiresLineOfSight => true;

        public PropInteractable(string id, PropKind kind, Billboard visual)
        {
            Id = id;
            this.kind = kind;
            Visual = visual;
        }

        public string GetPrompt(GameContext context)
        {
            switch (kind)
            {
                case PropKind.Battery: return "E RECOGER BATERIA";
                case PropKind.Keycard: return "E RECOGER TARJETA";
                case PropKind.Terminal: return "E LEER TERMINAL";
                case PropKind.Screen: return "E LEER PANTALLA";
                case PropKind.AlienMonolith: return "E EXAMINAR ESTRUCTURA";
                default: return "E REVISAR CAJA";
            }
        }

        public void Interact(GameContext context)
        {
            switch (kind)
            {
                case PropKind.Battery:
                    consumed = true;
                    Visual.Visible = false;
                    context.Flashlight.AddBattery(45f);
                    context.Message("BATERIA RECUPERADA +45", 2.5f);
                    break;
                case PropKind.Keycard:
                    consumed = true;
                    Visual.Visible = false;
                    context.HasKeycard = true;
                    context.Message("TARJETA NIVEL 2 ADQUIRIDA", 2.5f);
                    break;
                case PropKind.Terminal:
                    context.Message("REGISTRO 01: CANAL 51 EN SILENCIO", 3.5f);
                    break;
                case PropKind.Screen:
                    context.Message("CRT: NO SE DEBE ABRIR EL PASO", 3.5f);
                    break;
                case PropKind.AlienMonolith:
                    context.Message("LA SUPERFICIE RESPONDE AL TACTO", 3.5f);
                    break;
                default:
                    context.Message("CAJA SELLADA / SIN CONTENIDO", 2.5f);
                    break;
            }
        }
    }
}
