using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Alien symbol alignment puzzle used in Level 3 (Zona de Contacto).
    /// Four harmonic slots must be tuned to the four glyphs discovered across the stelae.
    /// </summary>
    public sealed class AlienGlyphPuzzle
    {
        public const int SlotCount = 4;
        public const int SymbolCount = 4;

        private static readonly string[] SymbolNames = { "PULSO", "ORBITA", "ONDA", "NUCLEO" };

        public string Id { get; }
        public string Title { get; }
        public int[] Assignment { get; } = new int[SlotCount];
        public int[] Correct { get; } = new int[SlotCount];
        public int Cursor { get; private set; }
        public bool Open { get; private set; }
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }
        public string Status { get; private set; } = "ALINEA LOS CUATRO GLIFOS";

        private float solvedTimer;
        private bool justSolved;

        public AlienGlyphPuzzle(string id, string title, int s0, int s1, int s2, int s3)
        {
            Id = id;
            Title = title;
            Correct[0] = ((s0 % SymbolCount) + SymbolCount) % SymbolCount;
            Correct[1] = ((s1 % SymbolCount) + SymbolCount) % SymbolCount;
            Correct[2] = ((s2 % SymbolCount) + SymbolCount) % SymbolCount;
            Correct[3] = ((s3 % SymbolCount) + SymbolCount) % SymbolCount;
            Assignment[0] = 0;
            Assignment[1] = 0;
            Assignment[2] = 0;
            Assignment[3] = 0;
        }

        public void Begin()
        {
            if (Solved)
            {
                Open = true;
                Status = "RESONANCIA SINCRONIZADA";
                solvedTimer = 2.0f;
                return;
            }
            Open = true;
            Cursor = 0;
            Status = "ALINEA LOS CUATRO GLIFOS";
            solvedTimer = 0f;
            justSolved = false;
        }

        public void Close()
        {
            Open = false;
        }

        public void MoveCursor(int delta)
        {
            if (!Open || Solved) return;
            Cursor = (Cursor + delta + SlotCount) % SlotCount;
            if (Status != "ALINEA LOS CUATRO GLIFOS")
                Status = "SINTONIZANDO ARMONICO";
        }

        public void CycleSymbol(int delta)
        {
            if (!Open || Solved) return;
            Assignment[Cursor] = (Assignment[Cursor] + delta + SymbolCount) % SymbolCount;
            Status = "SINTONIZANDO ARMONICO";
        }

        public bool Confirm()
        {
            if (!Open || Solved) return Solved;

            for (int i = 0; i < SlotCount; i++)
            {
                if (Assignment[i] != Correct[i])
                {
                    Attempts++;
                    Status = Attempts >= 2
                        ? "DISONANCIA: REVISA LAS CUATRO ESTELAS"
                        : "SECUENCIA ALIENIGENA INCORRECTA";
                    return false;
                }
            }

            Solved = true;
            justSolved = true;
            Status = "RESONANCIA SINCRONIZADA";
            solvedTimer = 2.6f;
            return true;
        }

        public void Tick(float dt)
        {
            if (solvedTimer <= 0f) return;
            solvedTimer -= dt;
            if (solvedTimer <= 0f)
                Open = false;
        }

        public bool ConsumeJustSolved()
        {
            bool value = justSolved;
            justSolved = false;
            return value;
        }

        public void RestoreSolved()
        {
            for (int i = 0; i < SlotCount; i++)
                Assignment[i] = Correct[i];
            Solved = true;
            Open = false;
            justSolved = false;
            solvedTimer = 0f;
            Status = "RESONANCIA SINCRONIZADA";
        }

        public void DebugAssign(int slot, int symbol)
        {
            if (slot < 0 || slot >= SlotCount) return;
            Assignment[slot] = ((symbol % SymbolCount) + SymbolCount) % SymbolCount;
        }

        public string SymbolName(int index)
        {
            return SymbolNames[((index % SymbolCount) + SymbolCount) % SymbolCount];
        }

        public string Clue()
        {
            if (Attempts < 2)
                return "I-IV SEGUN LAS ESTELAS DE TRADUCCION";
            return "I:ONDA  II:PULSO  III:NUCLEO  IV:ORBITA";
        }
    }
}
