using System.Collections.Generic;

namespace Sector51.FPS
{
    /// <summary>
    /// Intro-level button sequence challenge used by the final access panel.
    /// Wrong input only resets the sequence and shows a message; it never harms Alex.
    /// </summary>
    public sealed class ButtonSequencePuzzle
    {
        public const int ButtonCount = 3;

        private readonly List<char> entered = new List<char>();

        public string Id { get; }
        public string Title { get; }
        public string Target { get; }
        public int Cursor { get; private set; }
        public bool Open { get; private set; }
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }
        public string Status { get; private set; } = "PULSA LA SECUENCIA";
        public int Length => Target.Length;
        public int EnteredCount => entered.Count;

        public ButtonSequencePuzzle(string id, string title, string target)
        {
            Id = id;
            Title = title;
            Target = target;
        }

        public void Begin()
        {
            if (Solved)
                return;
            Open = true;
            Cursor = 0;
            entered.Clear();
            Status = "PULSA LA SECUENCIA";
        }

        public void Close()
        {
            Open = false;
        }

        public void MoveCursor(int delta)
        {
            if (!Open || Solved)
                return;
            Cursor = (Cursor + delta + ButtonCount) % ButtonCount;
        }

        public void Press()
        {
            if (!Open || Solved)
                return;

            char button = ButtonAt(Cursor);
            int index = entered.Count;
            if (index < Target.Length && Target[index] == button)
            {
                entered.Add(button);
                if (entered.Count == Target.Length)
                {
                    Solved = true;
                    Open = false;
                    Status = "ACCESO AUTORIZADO";
                }
                else
                {
                    Status = "SECUENCIA PARCIAL: " + Progress;
                }
            }
            else
            {
                Attempts++;
                entered.Clear();
                Status = "SECUENCIA INCORRECTA. REINICIO";
            }
        }

        public void RestoreSolved()
        {
            Solved = true;
            Open = false;
            Cursor = 0;
            entered.Clear();
            for (int i = 0; i < Target.Length; i++) entered.Add(Target[i]);
            Status = "ACCESO AUTORIZADO";
        }

        public char ButtonAt(int index)
        {
            return (char)('A' + (index % ButtonCount));
        }

        public char EnteredAt(int index)
        {
            return index >= 0 && index < entered.Count ? entered[index] : '_';
        }

        public string Progress => new string(entered.ToArray());
    }
}
