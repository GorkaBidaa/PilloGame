using UnityEngine;
using Hulan.PilloSDK.DeviceManager;
using PilloRhythm.Core;
using PilloRhythm.Gameplay;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PilloRhythm.Input
{
    public class SimpleNoteInput : MonoBehaviour
    {
        [Header("References")]
        public MidiConductor conductor;
        public SpriteRenderer hitLineRenderer;

        [Header("Input Settings")]
        [Tooltip("Minimum Pillo pressure (0-100) to count as pressed.")]
        [Range(1, 100)]
        public int pressThreshold = 15;

        [Tooltip("Allow pressing Space (hard/normal) and S (soft) to test on keyboard.")]
        public bool useKeyboardTest = true;
        public int softKeyPressure = 35;
        public int hardKeyPressure = 80;

        [Header("HitLine Feedback Colors")]
        public Color idleColor = Color.white;
        public Color pressedColor = new Color(0.75f, 0.90f, 1f);
        public Color hitColor = new Color(0.30f, 0.85f, 0.45f);
        public Color missColor = new Color(0.90f, 0.30f, 0.30f);

        private int latestPilloPressure;
        private bool wasPressedLastFrame;
        private float flashTimer;
        private Color flashColor;

        private void Awake()
        {
            // Find the conductor automatically if not assigned in the Inspector
            if (conductor == null)
                conductor = GetComponent<MidiConductor>();
        }

        private void OnEnable()
        {
            // Listen to Pillo pressure and conductor events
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

            // Read current pressure from keyboard test keys or real Pillo
            int currentPressure = ReadCurrentPressure();
            bool isPressedNow = currentPressure >= pressThreshold;
            bool justPressed = isPressedNow && !wasPressedLastFrame;

            // Send state and press trigger to MidiConductor
            conductor.SetInputState(isPressedNow, currentPressure);
            if (justPressed)
            {
                conductor.OnInputPressed(currentPressure);
            }

            wasPressedLastFrame = isPressedNow;
            UpdateHitLineColor(isPressedNow);
        }

        private int ReadCurrentPressure()
        {
            // Check keyboard shortcuts first when testing on PC
            if (useKeyboardTest)
            {
                if (IsHardKeyHeld()) return hardKeyPressure;
                if (IsSoftKeyHeld()) return softKeyPressure;
            }

            // Otherwise use the real Pillo pressure value
            return latestPilloPressure;
        }

        private bool IsHardKeyHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
#else
            return UnityEngine.Input.GetKey(KeyCode.Space);
#endif
        }

        private bool IsSoftKeyHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.sKey.isPressed;
#else
            return UnityEngine.Input.GetKey(KeyCode.S);
#endif
        }

        private void HandlePilloPressure(string identifier, int pressure)
        {
            latestPilloPressure = pressure;
        }

        private void HandleHitVisual(NoteEventData note)
        {
            // Flash HitLine green on hit
            flashColor = hitColor;
            flashTimer = 0.15f;
        }

        private void HandleMissVisual(NoteEventData note)
        {
            // Flash HitLine red on miss or early release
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