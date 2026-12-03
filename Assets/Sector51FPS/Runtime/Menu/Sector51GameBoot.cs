using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sector51.FPS
{
    /// <summary>Build-time scene order helper; runtime boot is controlled by build settings.</summary>
    public static class Sector51GameBoot
    {
        public const string MainMenuScene = "MainMenu";
        public const string Level1Scene = "Level1_Desert";
        public const string Level3Scene = "Level3_ContactZone";

#if UNITY_EDITOR
        public static bool PreviewFinalCinematicRequested { get; private set; }

        public static void RequestFinalCinematicPreview()
        {
            PreviewFinalCinematicRequested = true;
        }

        public static bool ConsumeFinalCinematicPreviewRequest()
        {
            if (!PreviewFinalCinematicRequested) return false;
            PreviewFinalCinematicRequested = false;
            return true;
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureMainMenu()
        {
            // Intentionally no-op: first build scene is MainMenu. Direct scene play in editor
            // should keep working for Level1/TestChamber validation.
        }

        /// <summary>Reloads the active level from its last saved checkpoint (or from the start if none).</summary>
        public static void RestartFromLastCheckpoint()
        {
            string scene = SceneManager.GetActiveScene().name;
            Sector51SaveSystem.QueueContinueForScene(scene);
            Cursor.lockState = CursorLockMode.None;
            SceneManager.LoadScene(scene);
        }

        /// <summary>Returns to the main menu without carrying any queued level handoff.</summary>
        public static void ReturnToMainMenu()
        {
            Sector51SaveSystem.ClearPendingLoad();
            Cursor.lockState = CursorLockMode.None;
            SceneManager.LoadScene(MainMenuScene);
        }
    }
}
