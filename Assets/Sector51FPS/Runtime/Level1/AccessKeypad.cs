namespace Sector51.FPS
{
    /// <summary>
    /// Small introductory access-code challenge used by Level 1. It is intentionally forgiving:
    /// a wrong code only clears the entry and shows a hint. It never damages Alex or closes a door
    /// that was already authorized.
    /// </summary>
    public sealed class AccessKeypad
    {
        public string Id { get; }
        public string Title { get; }
        public string Code { get; }
        public string Entered { get; private set; } = "";
        public string Status { get; private set; } = "INTRODUCE EL CODIGO";
        public bool Open { get; private set; }
        public bool Solved { get; private set; }
        public int Attempts { get; private set; }
        public int Length => Code.Length;

        public AccessKeypad(string id, string title, string code)
        {
            Id = id;
            Title = title;
            Code = code;
        }

        public void Begin()
        {
            if (Solved)
                return;
            Open = true;
            Entered = "";
            Status = "INTRODUCE EL CODIGO";
        }

        public void Close()
        {
            Open = false;
        }

        public void TypeDigit(char digit)
        {
            if (!Open || Solved || Entered.Length >= Code.Length)
                return;
            Entered += digit;
            Status = "INTRODUCE EL CODIGO";
        }

        public void Backspace()
        {
            if (!Open || Solved || Entered.Length == 0)
                return;
            Entered = Entered.Substring(0, Entered.Length - 1);
            Status = "INTRODUCE EL CODIGO";
        }

        /// <summary>Returns true only when the correct code was entered.</summary>
        public bool Confirm()
        {
            if (!Open || Solved)
                return false;

            if (Entered == Code)
            {
                Solved = true;
                Open = false;
                Status = "ACCESO AUTORIZADO";
                return true;
            }

            Attempts++;
            Entered = "";
            Status = "CODIGO INCORRECTO. REVISA EL REGISTRO";
            return false;
        }

        public void RestoreSolved()
        {
            Solved = true;
            Open = false;
            Entered = Code;
            Status = "ACCESO AUTORIZADO";
        }

        public char EntryAt(int index)
        {
            return index >= 0 && index < Entered.Length ? Entered[index] : ' ';
        }
    }
}
