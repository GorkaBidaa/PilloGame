using System;
using System.Collections;
using UnityEngine;

namespace PilloRhythm.Gameplay
{
    public class PlayerAudioSlicer : MonoBehaviour
    {
        [Header("Audio Settings")]
        [Tooltip("Fade time in seconds to prevent audio clicks when stopping a note.")]
        public float microFadeSeconds = 0.015f;

        [Range(0f, 1f)]
        public float playerSliceVolume = 1f;

        [Range(0f, 1f)]
        public float missSfxVolume = 0.45f;

        private AudioClip playerClip;
        private AudioClip missSfxClip;

        // Two voices let one note fade out cleanly while the next note starts
        private AudioSource[] sliceVoices;
        private Coroutine[] voiceCoroutines;
        private int activeVoiceIndex = -1;

        // Separate audio source for miss feedback
        private AudioSource missSource;

        private void Awake()
        {
            // Create the two slice voices automatically
            sliceVoices = new AudioSource[2];
            voiceCoroutines = new Coroutine[2];

            for (int i = 0; i < 2; i++)
            {
                sliceVoices[i] = CreateVoiceSource($"SliceVoice_{i}");
            }

            // Create the miss sound source
            missSource = CreateVoiceSource("MissSfxSource");
        }

        private AudioSource CreateVoiceSource(string childName)
        {
            // Add a clean child GameObject with an AudioSource
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform);

            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f; // Pure 2D audio
            return source;
        }

        public void SetClips(AudioClip playerStem, AudioClip missSfx)
        {
            // Store the level's audio clips
            playerClip = playerStem;
            missSfxClip = missSfx;
        }

        public void PlaySlice(double sliceStartSeconds, double sliceDurationSeconds)
        {
            // Do nothing if no player audio is assigned
            if (playerClip == null) return;

            // Fade out the previous voice if it is still playing
            if (activeVoiceIndex >= 0 && sliceVoices[activeVoiceIndex].isPlaying)
            {
                StartVoiceFadeOut(activeVoiceIndex);
            }

            // Switch to the other voice in the 2-voice pool
            activeVoiceIndex = (activeVoiceIndex + 1) % 2;
            AudioSource voice = sliceVoices[activeVoiceIndex];

            // Stop any old coroutine on this voice and reset volume
            StopVoiceCoroutine(activeVoiceIndex);
            voice.Stop();
            voice.clip = playerClip;
            voice.volume = playerSliceVolume;

            // Jump to the exact sample position in player.wav
            int startSample = Mathf.Clamp(
                (int)(sliceStartSeconds * playerClip.frequency),
                0,
                playerClip.samples - 1
            );
            voice.timeSamples = startSample;

            // Schedule a clean start and exact end on the DSP audio thread
            double safeDuration = Math.Max(0.03, sliceDurationSeconds);
            double startDsp = AudioSettings.dspTime + 0.005;
            double endDsp = startDsp + safeDuration;

            voice.PlayScheduled(startDsp);
            voice.SetScheduledEndTime(endDsp);

            // Fade out smoothly right before the slice ends to prevent clicks
            voiceCoroutines[activeVoiceIndex] = StartCoroutine(
                FadeOutBeforeScheduledEnd(activeVoiceIndex, endDsp)
            );
        }

        public void StopActiveSliceWithFade()
        {
            // Smoothly stop the current hold note when the player releases early
            if (activeVoiceIndex < 0) return;
            if (!sliceVoices[activeVoiceIndex].isPlaying) return;

            StartVoiceFadeOut(activeVoiceIndex);
        }

        public void PlayMissSfx()
        {
            // Play a soft miss sound without touching the music track
            if (missSfxClip == null || missSource == null) return;
            missSource.PlayOneShot(missSfxClip, missSfxVolume);
        }

        public void StopAll()
        {
            // Stop every voice immediately (used when restarting or seeking)
            if (sliceVoices == null) return;

            for (int i = 0; i < sliceVoices.Length; i++)
            {
                StopVoiceCoroutine(i);
                sliceVoices[i].Stop();
                sliceVoices[i].volume = playerSliceVolume;
            }
            activeVoiceIndex = -1;
        }

        private void StartVoiceFadeOut(int index)
        {
            // Cancel any pending end-fade and fade out right now
            StopVoiceCoroutine(index);
            voiceCoroutines[index] = StartCoroutine(FadeOutNow(index));
        }

        private void StopVoiceCoroutine(int index)
        {
            if (voiceCoroutines[index] != null)
            {
                StopCoroutine(voiceCoroutines[index]);
                voiceCoroutines[index] = null;
            }
        }

        private IEnumerator FadeOutBeforeScheduledEnd(int index, double endDsp)
        {
            // Wait until just before the slice ends
            double fadeStartDsp = endDsp - microFadeSeconds;
            while (AudioSettings.dspTime < fadeStartDsp)
            {
                yield return null;
            }

            // Ramp volume down to zero
            yield return FadeOutNow(index);
        }

        private IEnumerator FadeOutNow(int index)
        {
            AudioSource voice = sliceVoices[index];
            float startVol = voice.volume;
            float elapsed = 0f;

            // Lower volume over a few milliseconds so there is no pop
            while (elapsed < microFadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / microFadeSeconds);
                voice.volume = Mathf.Lerp(startVol, 0f, t);
                yield return null;
            }

            voice.volume = 0f;
            voice.Stop();
            voiceCoroutines[index] = null;
        }
    }
}