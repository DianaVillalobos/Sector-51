using System;
using System.Collections.Generic;

namespace Sector51.FPS
{
    /// <summary>
    /// Shared state between gameplay systems. Presentation is not executed from here.
    /// </summary>
    public sealed class GameContext
    {
        public GridMap Map;
        public Flashlight Flashlight;
        public PlayerVitals Vitals;
        public readonly List<Billboard> Billboards = new List<Billboard>();
        public bool HasKeycard;
        public bool HasAuxKeycard;
        public bool HasPerimeterKeycard;
        public bool HasLabKeycard;
        public bool HasResonanceCore;
        public bool PowerOn;
        public bool PuzzleA;
        public bool PuzzleB;
        public Action<string, float> SetMessage;
        public Action<string> PlayCue;

        public void Message(string text, float duration = 3f)
        {
            SetMessage?.Invoke(text, duration);
        }

        public void Sound(string cue)
        {
            PlayCue?.Invoke(cue);
        }
    }
}
