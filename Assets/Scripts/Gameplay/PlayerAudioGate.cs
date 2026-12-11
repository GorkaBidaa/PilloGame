using System;
using UnityEngine;

namespace PilloRhythm.Gameplay
{
    public class PlayerAudioGate : MonoBehaviour
    {
        [Tooltip("Sample-accurate fade-in duration (seconds) to remove start clicks.")]
        public float fadeInSeconds = 0.004f;

        [Tooltip("Sample-accurate fade-out duration (seconds) to remove end cuts and pops.")]
        public float fadeOutSeconds = 0.015f;

        private struct GateWindow
        {
            public bool active;
            public double startDsp;
            public double endDsp;
            public bool isPlayerHold;
        }

        private const int MaxWindows = 32;
        private readonly object gateLock = new object();
        private readonly GateWindow[] windows = new GateWindow[MaxWindows];
        private readonly GateWindow[] snapshot = new GateWindow[MaxWindows];

        private double sampleRate = 48000.0;
        private float currentGain = 0f;

        private void Awake()
        {
            sampleRate = AudioSettings.outputSampleRate;
        }

        private void OnEnable()
        {
            sampleRate = AudioSettings.outputSampleRate;
            AudioSettings.OnAudioConfigurationChanged += HandleAudioConfigChanged;
        }

        private void OnDisable()
        {
            AudioSettings.OnAudioConfigurationChanged -= HandleAudioConfigChanged;
        }

        private void HandleAudioConfigChanged(bool deviceWasChanged)
        {
            sampleRate = AudioSettings.outputSampleRate;
        }

        public void OpenWindow(double startDsp, double endDsp, bool isPlayerHold)
        {
            if (endDsp <= startDsp) return;

            double nowDsp = AudioSettings.dspTime;

            lock (gateLock)
            {
                int slot = -1;
                int earliestSlot = 0;
                double earliestEnd = double.MaxValue;

                for (int i = 0; i < MaxWindows; i++)
                {
                    if (windows[i].active && windows[i].endDsp < nowDsp - 0.1)
                        windows[i].active = false;

                    if (!windows[i].active)
                    {
                        if (slot == -1) slot = i;
                    }
                    else if (windows[i].endDsp < earliestEnd)
                    {
                        earliestEnd = windows[i].endDsp;
                        earliestSlot = i;
                    }
                }

                if (slot == -1) slot = earliestSlot;

                windows[slot] = new GateWindow
                {
                    active = true,
                    startDsp = startDsp,
                    endDsp = endDsp,
                    isPlayerHold = isPlayerHold
                };
            }
        }

        public bool IsScheduledOpenAt(double queryDsp)
        {
            lock (gateLock)
            {
                for (int i = 0; i < MaxWindows; i++)
                {
                    if (windows[i].active && queryDsp >= windows[i].startDsp && queryDsp < windows[i].endDsp)
                        return true;
                }
            }
            return false;
        }

        public void ClearActiveHoldFlag()
        {
            // Called when a Hold completes normally so its natural tail is no longer treated as interruptible
            lock (gateLock)
            {
                for (int i = 0; i < MaxWindows; i++)
                {
                    if (windows[i].active && windows[i].isPlayerHold)
                        windows[i].isPlayerHold = false;
                }
            }
        }

        public void CloseActivePlayerHolds(double closeDsp)
        {
            // Smoothly closes only the interrupted player hold (never affects AutoPlay windows)
            lock (gateLock)
            {
                for (int i = 0; i < MaxWindows; i++)
                {
                    if (!windows[i].active || !windows[i].isPlayerHold) continue;

                    if (windows[i].startDsp >= closeDsp)
                    {
                        windows[i].active = false;
                    }
                    else if (windows[i].endDsp > closeDsp)
                    {
                        windows[i].endDsp = closeDsp;
                    }
                    windows[i].isPlayerHold = false;
                }
            }
        }

        public void ResetAll()
        {
            lock (gateLock)
            {
                for (int i = 0; i < MaxWindows; i++)
                {
                    windows[i].active = false;
                }
                currentGain = 0f;
            }
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (channels <= 0 || sampleRate <= 0.0) return;

            int frameCount = data.Length / channels;
            double bufferStartDsp = AudioSettings.dspTime;
            double invSampleRate = 1.0 / sampleRate;

            float fadeInStep = fadeInSeconds > 0.0005f ? (float)(invSampleRate / fadeInSeconds) : 1f;
            float fadeOutStep = fadeOutSeconds > 0.0005f ? (float)(invSampleRate / fadeOutSeconds) : 1f;

            int count = 0;
            lock (gateLock)
            {
                for (int i = 0; i < MaxWindows; i++)
                {
                    if (!windows[i].active) continue;

                    if (windows[i].endDsp < bufferStartDsp - 0.1)
                    {
                        windows[i].active = false;
                        continue;
                    }

                    snapshot[count++] = windows[i];
                }
            }

            float gain = currentGain;

            for (int frame = 0; frame < frameCount; frame++)
            {
                double sampleDsp = bufferStartDsp + frame * invSampleRate;
                bool isOpen = false;

                for (int w = 0; w < count; w++)
                {
                    if (sampleDsp >= snapshot[w].startDsp && sampleDsp < snapshot[w].endDsp)
                    {
                        isOpen = true;
                        break;
                    }
                }

                if (isOpen)
                {
                    if (gain < 1f)
                    {
                        // curved fade-in to avoid clicks
                        float target = Mathf.Min(1f, gain + fadeInStep);
                        gain = gain + (target - gain) * 0.15f; 
                        if (gain > 0.999f) gain = 1f;
                    }
                }
                else
                {
                    if (gain > 0f)
                    {
                        float target = Mathf.Max(0f, gain - fadeOutStep);
                        gain = gain - (gain - target) * 0.15f;
                        if (gain < 0.001f) gain = 0f;
                    }
                }

                int baseIdx = frame * channels;
                for (int c = 0; c < channels; c++)
                {
                    data[baseIdx + c] *= gain;
                }
            }

            currentGain = gain;
        }
    }
}