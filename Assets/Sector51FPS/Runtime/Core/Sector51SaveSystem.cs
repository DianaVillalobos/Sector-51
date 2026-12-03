using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Minimal save data for Sector 51. Stores only the last Level 1 checkpoint so the
    /// main menu can offer Continue without duplicating gameplay systems.
    /// </summary>
    [System.Serializable]
    public sealed class Sector51SaveData
    {
        public int version = 1;
        public string sceneName = "Level1_Desert";
        public int stage;
        public float playerX;
        public float playerY;
        public float playerAngle;
        public bool hasPerimeterKeycard;
        public bool hasMainKeycard;
        public bool gateCodeKnown;
        public bool securityCodeKnown;
        public bool protocolKnown;
        public bool gateOpen;
        public bool boothOpen;
        public bool securityOpen;
        public bool bunkerOpen;
        public float battery = Flashlight.MaxBattery;
        public float health = PlayerVitals.MaxHealth;
        public bool flashlightEnabled = true;

        // Level 2: El Laboratorio. The same save slot is reused; sceneName identifies
        // which scene the checkpoint belongs to and all Level 1 fields stay intact.
        public bool hasLabKeycard;
        public bool labOfficeCodeKnown;
        public bool labResearchKnown;
        public bool labAuxPower;
        public bool labGeneratorOn;
        public bool labRegistryKnown;
        public bool labMainPower;
        public bool labExtractionOpen;

        // Level 3: Zona de Contacto.
        public bool hasResonanceCore;
        public bool contactTelemetryPower;
        public bool contactVaultOpen;
        public bool contactGlyphsSolved;
        public bool contactPylonAlpha;
        public bool contactPylonBeta;
        public bool contactPylonGamma;
        public bool contactCoreSolved;
        public bool contactHiddenTrans1;
        public bool contactHiddenTrans2;
        public bool contactHiddenTrans3;
        public int contactStelaeFoundMask;
        public bool contactBioHiddenOpen;
        public bool contactShortcutNorthOpen;
        public bool contactVaultShortcutOpen;
    }

    public static class Sector51SaveSystem
    {
        private const string Key = "sector51.save.v1";
        public static Sector51SaveData PendingLoad { get; private set; }

        public static bool HasSave()
        {
            return PlayerPrefs.HasKey(Key);
        }

        public static void Save(Sector51SaveData data)
        {
            if (data == null) return;
            data.version = 2;
            if (string.IsNullOrEmpty(data.sceneName)) data.sceneName = "Level1_Desert";
            // Never let a later save in the same level regress a more advanced checkpoint.
            if (TryLoad(out Sector51SaveData existing) &&
                string.Equals(existing.sceneName, data.sceneName, System.StringComparison.OrdinalIgnoreCase) &&
                existing.stage > data.stage)
                return;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Makes a fully prepared save data object available to the next scene load.
        /// Used by the Level 1 -> Level 2 transition so health, battery and inventory
        /// carry over without duplicating gameplay systems.
        /// </summary>
        public static void QueueLoad(Sector51SaveData data)
        {
            PendingLoad = data;
        }

        public static bool TryLoad(out Sector51SaveData data)
        {
            data = null;
            if (!PlayerPrefs.HasKey(Key)) return false;
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                data = JsonUtility.FromJson<Sector51SaveData>(json);
                return data != null && data.version > 0 && !string.IsNullOrEmpty(data.sceneName);
            }
            catch
            {
                return false;
            }
        }

        public static bool QueueContinue()
        {
            if (!TryLoad(out Sector51SaveData data))
                return false;
            PendingLoad = data;
            return true;
        }

        /// <summary>
        /// Queues the stored checkpoint only if it belongs to the given scene. Used by the
        /// death screen so R resumes from the last checkpoint of the current level.
        /// </summary>
        public static bool QueueContinueForScene(string sceneName)
        {
            PendingLoad = null;
            if (!TryLoad(out Sector51SaveData data)) return false;
            if (!string.Equals(data.sceneName, sceneName, System.StringComparison.OrdinalIgnoreCase)) return false;
            PendingLoad = data;
            return true;
        }

        public static Sector51SaveData ConsumePendingLoad(string sceneName)
        {
            if (PendingLoad == null) return null;
            if (!string.IsNullOrEmpty(sceneName) &&
                !string.Equals(PendingLoad.sceneName, sceneName, System.StringComparison.OrdinalIgnoreCase))
                return null;
            Sector51SaveData data = PendingLoad;
            PendingLoad = null;
            return data;
        }

        public static void ClearPendingLoad()
        {
            PendingLoad = null;
        }

        public static void Clear()
        {
            PendingLoad = null;
            if (PlayerPrefs.HasKey(Key))
            {
                PlayerPrefs.DeleteKey(Key);
                PlayerPrefs.Save();
            }
        }
    }
}
