using System;
using UnityEngine;

namespace PilloRhythm.Gameplay
{
    public class PlayerAudioSlicer : MonoBehaviour
    {
        [Header("DSP Envelope Settings")]
        [Tooltip("Sample-accurate fade-in (seconds) when resuming from silence. Prevents start clicks.")]
        [Range(0.001f, 0.05f)]
        public float fadeInSeconds = 0.004f;

        [Tooltip("Sample-accurate fade-out (seconds) when closing a note or releasing a hold early.")]
        [Range(0.004f, 0.1f)]
        public float fadeOutSeconds = 0.015f;

        [Header("Volume")]
        [Range(0f, 1f)]
        public float playerSliceVolume = 1f;

        [Range(0f, 1f)]
        public float missSfxVolume = 0.45f;

        private AudioClip playerClip;
        private AudioClip missSfxClip;

        private AudioSource playerSource;
        private PlayerAudioGate playerGate;
        private AudioSource missSource;

        private void Awake()
        {
            // Dedicated child GameObject so OnAudioFilterRead only filters player.wav, never music.wav
            GameObject stemChild = new GameObject("PlayerStemSource");
            stemChild.transform.SetParent(transform);

            playerSource = stemChild.AddComponent<AudioSource>();
            playerSource.playOnAwake = false;
            playerSource.loop = false;
            playerSource.spatialBlend = 0f;

            playerGate = stemChild.AddComponent<PlayerAudioGate>();
            SyncGateSettings();

            GameObject missChild = new GameObject("MissSfxSource");
            missChild.transform.SetParent(transform);

            missSource = missChild.AddComponent<AudioSource>();
            missSource.playOnAwake = false;
            missSource.loop = false;
            missSource.spatialBlend = 0f;
        }

        private void OnValidate()
        {
            SyncGateSettings();
        }

        private void SyncGateSettings()
        {
            if (playerGate == null) return;
            playerGate.fadeInSeconds = fadeInSeconds;
            playerGate.fadeOutSeconds = fadeOutSeconds;
        }

        public void SetClips(AudioClip playerStem, AudioClip missSfx)
        {
            playerClip = playerStem;
            missSfxClip = missSfx;
        }

        public void StartSyncedPlayback(double startAtSeconds, double scheduledStartDsp)
        {
            SyncGateSettings();
            playerGate.ResetAll();
            if (playerClip == null || playerSource == null) return;

            playerSource.Stop();
            playerSource.clip = playerClip;
            playerSource.volume = playerSliceVolume;

            if (startAtSeconds >= playerClip.length) return;

            long playerStartSample = (long)Math.Round(startAtSeconds * playerClip.frequency);
            playerSource.timeSamples = (int)Math.Clamp(playerStartSample, 0, playerClip.samples - 1);

            playerSource.PlayScheduled(scheduledStartDsp);
        }

        public void OpenGateWindow(double startDsp, double endDsp, bool isPlayerHold = false)
        {
            if (playerClip == null || playerGate == null) return;

            SyncGateSettings();
            playerSource.volume = playerSliceVolume;
            playerGate.OpenWindow(startDsp, endDsp, isPlayerHold);
        }

        public bool IsGateScheduledOpenAt(double queryDsp)
        {
            return playerGate != null && playerGate.IsScheduledOpenAt(queryDsp);
        }

        public void CompleteActiveHold()
        {
            if (playerGate != null)
                playerGate.ClearActiveHoldFlag();
        }

        public void StopActiveSliceWithFade()
        {
            if (playerGate != null)
                playerGate.CloseActivePlayerHolds(AudioSettings.dspTime);
        }

        public void PlayMissSfx()
        {
            if (missSfxClip == null || missSource == null) return;
            missSource.PlayOneShot(missSfxClip, missSfxVolume);
        }

        public void StopAll()
        {
            if (playerGate != null)
                playerGate.ResetAll();

            if (playerSource != null)
                playerSource.Stop();
        }
    }
}