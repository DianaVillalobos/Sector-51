using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sector51.FPS
{
    /// <summary>Build-time scene order helper; runtime boot is controlled by build settings.</summary>
    public static class Sector51GameBoot
    {
        public const string MainMenuScene = "MainMenu";
        public const string Level1Scene = "Level1_Desert";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureMainMenu()
        {
            // Intentionally no-op: first build scene is MainMenu. Direct scene play in editor
            // should keep working for Level1/TestChamber validation.
        }
    }
}
