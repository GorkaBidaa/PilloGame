using UnityEngine;
using Hulan.PilloSDK.DeviceManager;
using PilloRhythm.Core;
using PilloRhythm.Gameplay;

namespace PilloRhythm.Input
{
    public class PilloInputManager : MonoBehaviour
    {
        [Header("References")]
        public MidiConductor conductor;
        public PilloInputSettings settings;
        public SpriteRenderer hitLineRenderer;

        [Header("HitLine Feedback Colors")]
        public Color idleColor = Color.white;
        public Color pressedColor = new Color(0.75f, 0.90f, 1f);
        public Color hitColor = new Color(0.30f, 0.85f, 0.45f);
        public Color missColor = new Color(0.90f, 0.30f, 0.30f);

        private volatile int rawPressure;
        private int smoothedPressure;
        private int normalizedPressure;
        private int peakPressure;
        private float peakTimer;
        private bool isCapturingPeak;
        private bool wasPressedLastFrame;
        private float flashTimer;
        private Color flashColor;

        // Public readouts for telemetry UI
        public int RawPressure => rawPressure;
        public int SmoothedPressure => smoothedPressure;
        public int NormalizedPressure => normalizedPressure;
        public int PeakPressure => peakPressure;
        public bool IsPressed => wasPressedLastFrame;
        private float smoothedFloat;     
        private double pressSongTime;    

        private void Awake()
        {
            if (conductor == null)
                conductor = GetComponent<MidiConductor>();
        }

        private void OnEnable()
        {
            PilloDeviceManager.onPeripheralPressureDidChange += HandlePilloPressure;
            if (conductor != null)
            {
                conductor.OnNoteHit += HandleHitVisual;
                conductor.OnNoteMissed += HandleMissVisual;
                conductor.OnHoldReleasedEarly += HandleMissVisual;
            }
        }

        private void OnDisable()
        {
            PilloDeviceManager.onPeripheralPressureDidChange -= HandlePilloPressure;
            if (conductor != null)
            {
                conductor.OnNoteHit -= HandleHitVisual;
                conductor.OnNoteMissed -= HandleMissVisual;
                conductor.OnHoldReleasedEarly -= HandleMissVisual;
            }
        }

        private void Update()
        {
            if (conductor == null) return;

            float smoothing = settings != null ? Mathf.Clamp(settings.smoothingFactor, 0f, 0.8f) : 0.3f;
            int pressThresh = settings != null ? settings.pressThreshold : 15;
            int releaseThresh = settings != null ? settings.releaseThreshold : 10;
            float peakWindow = settings != null ? settings.peakCaptureWindowSeconds : 0.03f;

            // 
            smoothedFloat = Mathf.Lerp(smoothedFloat, rawPressure, 1f - smoothing);
            smoothedPressure = Mathf.RoundToInt(smoothedFloat);
            normalizedPressure = settings != null ? settings.NormalizePressure(smoothedPressure) : smoothedPressure;

            // Histéresis
            int effectiveRelease = Mathf.Min(releaseThresh, pressThresh);
            bool isPressedNow = wasPressedLastFrame
                ? normalizedPressure >= effectiveRelease
                : normalizedPressure >= pressThresh;

            bool justPressed = isPressedNow && !wasPressedLastFrame;
            bool justReleased = !isPressedNow && wasPressedLastFrame;

            conductor.SetInputState(isPressedNow, normalizedPressure);

            // Captura de pico en curso
            if (isCapturingPeak)
            {
                peakTimer -= Time.deltaTime;
                if (normalizedPressure > peakPressure) peakPressure = normalizedPressure;

                if (peakTimer <= 0f || justReleased)
                {
                    isCapturingPeak = false;
                    conductor.OnInputPressed(peakPressure, pressSongTime);
                }
            }

            if (justPressed)
            {
                pressSongTime = conductor.currentSongTime; // instante REAL de la pulsación
                peakPressure = normalizedPressure;

                if (conductor.checkPressureRange)
                {
                    peakTimer = peakWindow;
                    isCapturingPeak = true;
                }
                else
                {
                    // Sin comprobar rango de presión no hace falta esperar: golpe inmediato
                    conductor.OnInputPressed(normalizedPressure, pressSongTime);
                }
            }

            if (justReleased) peakPressure = 0;

            wasPressedLastFrame = isPressedNow;
            UpdateHitLineColor(isPressedNow);
        }

        private void HandlePilloPressure(string identifier, int pressure)
        {
            rawPressure = pressure;
        }

        private void HandleHitVisual(NoteEventData note)
        {
            flashColor = hitColor;
            flashTimer = 0.15f;
        }

        private void HandleMissVisual(NoteEventData note)
        {
            flashColor = missColor;
            flashTimer = 0.20f;
        }

        private void UpdateHitLineColor(bool isPressedNow)
        {
            if (hitLineRenderer == null) return;
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                hitLineRenderer.color = flashColor;
            }
            else
            {
                hitLineRenderer.color = isPressedNow ? pressedColor : idleColor;
            }
        }
    }
}