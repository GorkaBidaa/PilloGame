using UnityEngine;

namespace PilloRhythm.Input
{
    [CreateAssetMenu(fileName = "PilloInputSettings", menuName = "Pillo Rhythm/Input Settings")]
    public class PilloInputSettings : ScriptableObject
    {
        [Header("User Calibration")]
        [Tooltip("Raw pressure value when hand is resting on cushion (ignored as noise).")]
        [Range(0, 30)]
        public int restingBaseline = 5;

        [Tooltip("Comfortable maximum pressure for normalization (players with less strength reach 100%).")]
        [Range(50, 100)]
        public int comfortableMaxPressure = 85;

        [Header("Press & Release Thresholds (Hysteresis)")]
        [Tooltip("Calibrated pressure to register a new press (after baseline subtraction).")]
        [Range(5, 50)]
        public int pressThreshold = 15;

        [Tooltip("Calibrated pressure must drop below this to register release (prevents jitter).")]
        [Range(0, 40)]
        public int releaseThreshold = 10;

        [Header("Signal Smoothing")]
        [Tooltip("EMA smoothing factor (0 = no smoothing, 1 = maximum smoothing). Lower = snappier taps.")]
        [Range(0f, 0.9f)]
        public float smoothingFactor = 0.3f;

        [Header("Tap Peak Capture")]
        [Tooltip("Time window (seconds) to capture peak pressure for Soft/Hard Tap distinction.")]
        [Range(0.05f, 0.2f)]
        public float peakCaptureWindowSeconds = 0.08f;

        [Header("Pressure Bands (Very Forgiving)")]
        [Tooltip("Maximum calibrated pressure for Soft notes (wide band for flexibility).")]
        [Range(30, 70)]
        public int softBandMax = 60;

        [Tooltip("Minimum calibrated pressure for Hard notes (wide band for flexibility).")]
        [Range(30, 70)]
        public int hardBandMin = 40;

        [Header("Hold Forgiveness")]
        [Tooltip("Grace period (seconds) for micro-pressure drops during holds (prevents accidental release).")]
        [Range(0.05f, 0.5f)]
        public float holdGracePeriodSeconds = 0.15f;

        [Header("Gradual Gesture Tolerance")]
        [Tooltip("Tolerance for zone progression in GradualPress/Release (checks direction, not exact curve).")]
        [Range(5, 30)]
        public int gradualZoneProgressionTolerance = 10;

        // Normalize raw 0-100 pressure to calibrated 0-100 range
        public int NormalizePressure(int rawPressure)
        {
            int calibrated = Mathf.Max(0, rawPressure - restingBaseline);
            int range = Mathf.Max(1, comfortableMaxPressure - restingBaseline);
            return Mathf.Clamp(Mathf.RoundToInt((calibrated * 100f) / range), 0, 100);
        }
    }
}