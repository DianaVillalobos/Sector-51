using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Small retro terminal puzzle: route each coloured cable to the correct connector.
    /// Two progressive variants share the same state machine so the HUD and input code stay simple.
    /// </summary>
    public sealed class CablePuzzle
    {
        public static readonly Color32 Red = PixelColor.C(214, 66, 56);
        public static readonly Color32 Blue = PixelColor.C(74, 132, 206);
        public static readonly Color32 Yellow = PixelColor.C(226, 190, 70);
        public static readonly Color32 Green = PixelColor.C(92, 204, 126);

        private static readonly string[] ColorNames = { "ROJO", "AZUL", "AMARILLO", "VERDE" };

        public int Variant { get; private set; }
        public int SocketCount { get; private set; }
        public int Cursor { get; private set; }
        public bool Open { get; private set; }
        public bool Solved { get; private set; }
        public string Status { get; private set; }
        public int Attempts { get; private set; }

        public int[] Assignment { get; private set; }
        public int[] Correct { get; private set; }

        private float solvedTimer;
        private bool justSolved;
        private readonly string customClueHint;
        private readonly string customClueFallback;
        private readonly int[] customCorrect;

        public CablePuzzle(int variant)
        {
            Variant = variant;
            Prepare();
        }

        public CablePuzzle(int[] correctSockets, string clueHint, string clueFallback)
        {
            Variant = 3;
            customCorrect = correctSockets;
            customClueHint = clueHint;
            customClueFallback = clueFallback;
            Prepare();
        }

        public int CableCount
        {
            get { return 4; }
        }

        public void Begin()
        {
            if (Solved)
            {
                Open = true;
                Status = "SISTEMA ACTIVADO";
                solvedTimer = 2.2f;
                return;
            }

            Open = true;
            Cursor = 0;
            Status = "CIRCUITO DESCONECTADO";
            solvedTimer = 0f;
            justSolved = false;
        }

        public void Close()
        {
            Open = false;
        }

        public void MoveCursor(int delta)
        {
            if (!Open || Solved)
                return;
            Cursor = (Cursor + delta + CableCount) % CableCount;
            if (Status == "CIRCUITO DESCONECTADO")
                Status = "RESTAURANDO CONEXIÓN";
        }

        public void ShiftSocket(int delta)
        {
            if (!Open || Solved)
                return;
            int value = Assignment[Cursor] + delta;
            if (value < 0) value = SocketCount - 1;
            else if (value >= SocketCount) value = 0;
            Assignment[Cursor] = value;
            if (Status == "CIRCUITO DESCONECTADO")
                Status = "RESTAURANDO CONEXIÓN";
        }

        public bool Confirm()
        {
            if (!Open || Solved)
                return Solved;

            for (int i = 0; i < CableCount; i++)
            {
                if (Assignment[i] != Correct[i])
                {
                    Attempts++;
                    Status = Attempts >= 2 && Variant >= 2
                        ? "CIRCUITO INCOMPLETO: CONSULTA EL REGISTRO C-4"
                        : "CIRCUITO INCOMPLETO";
                    return false;
                }
            }

            Solved = true;
            JustSolved = true;
            Status = "SISTEMA ACTIVADO";
            solvedTimer = 3f;
            return true;
        }

        public void Tick(float dt)
        {
            if (solvedTimer <= 0f)
                return;

            solvedTimer -= dt;
            if (solvedTimer <= 0f)
                Open = false;
        }

        public bool JustSolved
        {
            get { return justSolved; }
            set { justSolved = value; }
        }

        public bool ConsumeJustSolved()
        {
            bool value = justSolved;
            justSolved = false;
            return value;
        }

        public string CableName(int cable)
        {
            return ColorNames[cable % ColorNames.Length];
        }

        public Color32 CableColor(int cable)
        {
            switch (cable % 4)
            {
                case 0: return Red;
                case 1: return Blue;
                case 2: return Yellow;
                default: return Green;
            }
        }

        public string Clue()
        {
            if (Variant < 2)
                return "CADA CABLE VA A SU CONECTOR DEL MISMO COLOR";
            if (!string.IsNullOrEmpty(customClueHint))
                return Attempts < 2 ? customClueHint : customClueFallback;
            if (Attempts < 2)
                return "EL REGISTRO C-4 CONTIENE EL ORDEN DE CONEXION";
            return "R-3  A-4  V-2  Z-1";
        }

        public void RestoreSolved()
        {
            for (int i = 0; i < CableCount; i++)
                Assignment[i] = Correct[i];
            Solved = true;
            Open = false;
            justSolved = false;
            solvedTimer = 0f;
            Status = "SISTEMA ACTIVADO";
        }

        public void ResetForDebug()
        {
            Solved = false;
            Open = false;
            justSolved = false;
            solvedTimer = 0f;
            Attempts = 0;
            Prepare();
        }

        public void DebugAssign(int cable, int socket)
        {
            if (cable < 0 || cable >= CableCount)
                return;
            Assignment[cable] = Mathf.Clamp(socket, 0, SocketCount - 1);
        }

        private void Prepare()
        {
            SocketCount = Variant >= 2 ? 5 : 4;
            Cursor = 0;
            Solved = false;
            Open = false;
            Attempts = 0;
            Status = "CIRCUITO DESCONECTADO";
            Assignment = new int[4];
            Correct = new int[4];

            if (customCorrect != null && customCorrect.Length == 4)
            {
                for (int i = 0; i < 4; i++)
                {
                    Correct[i] = Mathf.Clamp(customCorrect[i], 0, SocketCount - 1);
                    Assignment[i] = i;
                }
            }
            else if (Variant >= 2)
            {
                // Progressive variant: the socket order is not the cable order.
                // Clue: ROJO=3, AZUL=4, AMARILLO=2, VERDE=1 (displayed 1-based in the HUD).
                Correct[0] = 2;
                Correct[1] = 3;
                Correct[2] = 1;
                Correct[3] = 0;
                Assignment[0] = 0;
                Assignment[1] = 1;
                Assignment[2] = 2;
                Assignment[3] = 3;
            }
            else
            {
                Correct[0] = 0;
                Correct[1] = 1;
                Correct[2] = 2;
                Correct[3] = 3;
                Assignment[0] = 2;
                Assignment[1] = 3;
                Assignment[2] = 0;
                Assignment[3] = 1;
            }
        }
    }
}
