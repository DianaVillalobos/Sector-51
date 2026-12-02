using UnityEngine;

namespace Sector51.FPS
{
    /// <summary>
    /// Centralised, inspector-editable tuning for mouse look. Both scenes read
    /// Resources/FPS_Tuning.asset when present, so sensitivity is configured in one place.
    /// Defaults are 0.03 rad/px horizontal and 0.014 rad/px vertical: 40% of the previous
    /// 0.075 / 0.035 values, and 27% of the original 0.11 horizontal gain.
    /// Smoothing eases the delta over several frames (rescaled by delta time), and the
    /// per-frame yaw/pitch clamps prevent abrupt turns even on a large mouse spike.
    /// </summary>
    [CreateAssetMenu(menuName = "Sector 51/FPS Tuning", fileName = "FPS_Tuning")]
    public sealed class FpsTuningSettings : ScriptableObject
    {
        [Header("Mouse look")]
        [Range(0.005f, 0.2f)] public float horizontalSensitivity = 0.03f;
        [Range(0f, 0.1f)] public float verticalSensitivity = 0.014f;
        [Range(1f, 200f)] public float maxMouseDeltaPixels = 32f;
        [Range(0f, 0.9f)] public float mouseSmoothing = 0.72f;
        [Range(0.5f, 20f)] public float maxYawStepDegrees = 4f;
        [Range(0.25f, 10f)] public float maxPitchStepDegrees = 1.5f;
        [Range(0.02f, 0.25f)] public float maxVerticalLook = 0.1f;

        [Header("Ambience")]
        public bool enableProceduralAudio = true;

        /// <summary>Loaded from Assets/Sector51FPS/Resources/FPS_Tuning.asset when available.</summary>
        public static FpsTuningSettings Load()
        {
            FpsTuningSettings settings = Resources.Load<FpsTuningSettings>("FPS_Tuning");
            return settings != null ? settings : CreateInstance<FpsTuningSettings>();
        }
    }
}
