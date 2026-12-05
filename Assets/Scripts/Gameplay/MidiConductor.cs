using System;
using System.Collections.Generic;
using UnityEngine;
using PilloRhythm.Core;

namespace PilloRhythm.Gameplay
{
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(PlayerAudioSlicer))]
    public class MidiConductor : MonoBehaviour
    {
        [Header("Level & Prefab")]
        public MidiLevelDataAsset levelData;
        public NoteVisual notePrefab;

        [Header("Track Positions")]
        public Transform spawnPoint;
        public Transform hitLinePoint;

        [Header("Seek & Playback")]
        [Tooltip("Start playing at this second.")]
        [Min(0f)]
        public double startAtSeconds = 0.0;

        [Tooltip("Small buffer before music starts so audio and visuals stay locked.")]
        public double scheduleDelay = 0.5;

        [Header("Hit Detection")]
        [Tooltip("Allowed timing window (+/- seconds) around the hit line.")]
        public double hitWindowSeconds = 0.20;

        [Tooltip("If enabled, Soft and Hard notes must match their min/max pressure range.")]
        public bool checkPressureRange = false;

        public bool logEvents = true;

        [Header("Live Readout (Read Only)")]
        public double currentSongTime;
        public int latestPilloPressure;

        // C# events for animations, UI, and input feedback
        public event Action<NoteEventData> OnNoteHit;
        public event Action<NoteEventData> OnHoldCompleted;
        public event Action<NoteEventData> OnHoldReleasedEarly;
        public event Action<NoteEventData> OnNoteMissed;
        public event Action<double> OnSongTimeUpdated;

        private AudioSource musicSource;
        private PlayerAudioSlicer audioSlicer;
        private double dspSongStartTime;
        private bool isPlaying;
        private int nextNoteIndex;
        private bool isInputHeld;

        private class ActiveNote
        {
            public NoteVisual visual;
            public NoteEventData data;
            public bool wasHit;
            public bool isHolding;
            public bool isResolved;
        }

        private readonly List<ActiveNote> activeNotes = new List<ActiveNote>();

        private void Start()
        {
            // Grab required components on this GameObject
            musicSource = GetComponent<AudioSource>();
            audioSlicer = GetComponent<PlayerAudioSlicer>();
            StartLevel();
        }

        public void StartLevel()
        {
            // Make sure the level asset and backing music exist
            if (levelData == null || levelData.musicClip == null)
            {
                Debug.LogError("[MidiConductor] Assign a MidiLevelDataAsset with a musicClip.");
                return;
            }

            // Clean up any leftover notes from a previous run
            ClearActiveNotes();
            audioSlicer.StopAll();
            audioSlicer.SetClips(levelData.playerClip, levelData.missSfxClip);

            // Clamp seek time so it never passes the end of the song
            double clampedStart = Math.Max(0.0, Math.Min(startAtSeconds, levelData.musicClip.length - 0.1));

            // Prepare the backing track at the chosen seek position
            musicSource.Stop();
            musicSource.clip = levelData.musicClip;
            musicSource.timeSamples = Mathf.Clamp(
                (int)(clampedStart * levelData.musicClip.frequency),
                0,
                levelData.musicClip.samples - 1
            );

            // Schedule backing music on the DSP clock
            double scheduledStartDsp = AudioSettings.dspTime + scheduleDelay;
            dspSongStartTime = scheduledStartDsp - clampedStart;
            musicSource.PlayScheduled(scheduledStartDsp);

            // Skip notes that already happened before startAtSeconds
            nextNoteIndex = 0;
            while (nextNoteIndex < levelData.notes.Count && levelData.notes[nextNoteIndex].hitTimeSeconds < clampedStart)
            {
                nextNoteIndex++;
            }

            isInputHeld = false;
            isPlaying = true;
        }

        // Called every frame by SimpleNoteInput to report hold state and pressure
        public void SetInputState(bool isPressed, int pressure)
        {
            isInputHeld = isPressed;
            latestPilloPressure = pressure;
        }

        // Called by SimpleNoteInput on the exact frame the player presses
        public void OnInputPressed(int pressure)
        {
            if (!isPlaying) return;
            TryHitClosestNote(pressure);
        }

        private void Update()
        {
            if (!isPlaying) return;

            // Compute exact song time from the audio hardware clock
            currentSongTime = (AudioSettings.dspTime - dspSongStartTime) - levelData.firstBeatOffset;
            OnSongTimeUpdated?.Invoke(currentSongTime);

            SpawnUpcomingNotes();
            EvaluateHoldsAndMisses();
            UpdateNotePositionsAndCleanup();
        }

        private void SpawnUpcomingNotes()
        {
            double approach = levelData.approachTimeSeconds;
            float trackDistance = Vector3.Distance(spawnPoint.position, hitLinePoint.position);

            // Spawn notes ahead of time with exact length based on track speed
            while (nextNoteIndex < levelData.notes.Count)
            {
                NoteEventData nextNote = levelData.notes[nextNoteIndex];
                if (currentSongTime >= nextNote.hitTimeSeconds - approach)
                {
                    NoteVisual visual = Instantiate(notePrefab, spawnPoint.position, Quaternion.identity);
                    visual.Initialize(nextNote, trackDistance, approach);
                    activeNotes.Add(new ActiveNote { visual = visual, data = nextNote });
                    nextNoteIndex++;
                }
                else break;
            }
        }

        private void EvaluateHoldsAndMisses()
        {
            for (int i = 0; i < activeNotes.Count; i++)
            {
                ActiveNote item = activeNotes[i];
                if (item.isResolved) continue;

                if (item.isHolding)
                {
                    double holdEndTime = item.data.hitTimeSeconds + item.data.playableDurationSeconds;

                    // Completed the hold successfully
                    if (currentSongTime >= holdEndTime - 0.05)
                    {
                        item.isHolding = false;
                        item.isResolved = true;
                        if (item.visual != null)
                            item.visual.gameObject.SetActive(false);

                        OnHoldCompleted?.Invoke(item.data);

                        if (logEvents)
                            Debug.Log($"[MidiConductor] HOLD COMPLETE: {item.data.noteType}");
                    }
                    // Released early -> cut player audio smoothly
                    else if (!isInputHeld)
                    {
                        item.isHolding = false;
                        item.isResolved = true;
                        audioSlicer.StopActiveSliceWithFade();
                        if (item.visual != null)
                            item.visual.SetDimmed();

                        OnHoldReleasedEarly?.Invoke(item.data);

                        if (logEvents)
                            Debug.Log($"[MidiConductor] EARLY RELEASE: {item.data.noteType}");
                    }
                }
                else if (!item.wasHit && currentSongTime > item.data.hitTimeSeconds + hitWindowSeconds)
                {
                    // Note passed the hit window without being pressed -> Miss
                    item.isResolved = true;
                    audioSlicer.PlayMissSfx();
                    if (item.visual != null)
                        item.visual.SetDimmed();

                    OnNoteMissed?.Invoke(item.data);

                    if (logEvents)
                        Debug.Log($"[MidiConductor] MISS: {item.data.noteType} at {item.data.hitTimeSeconds:F2}s");
                }
            }
        }

        private void TryHitClosestNote(int pressure)
        {
            ActiveNote bestMatch = null;
            double bestDistance = double.MaxValue;

            // Find the closest unhit note inside the timing window
            for (int i = 0; i < activeNotes.Count; i++)
            {
                ActiveNote item = activeNotes[i];
                if (item.wasHit || item.isResolved) continue;

                double distance = Math.Abs(currentSongTime - item.data.hitTimeSeconds);
                if (distance <= hitWindowSeconds && distance < bestDistance)
                {
                    bestDistance = distance;
                    bestMatch = item;
                }
            }

            if (bestMatch == null) return;

            // Optionally check if the press matches the note's Soft/Hard pressure range
            if (checkPressureRange && (pressure < bestMatch.data.minPressure || pressure > bestMatch.data.maxPressure))
            {
                if (logEvents)
                    Debug.Log($"[MidiConductor] WRONG PRESSURE ({pressure}) for {bestMatch.data.noteType} [{bestMatch.data.minPressure}-{bestMatch.data.maxPressure}]");
                return;
            }

            // Trigger the note's audio slice right now
            bestMatch.wasHit = true;
            audioSlicer.PlaySlice(bestMatch.data.hitTimeSeconds, bestMatch.data.audioDurationSeconds);
            OnNoteHit?.Invoke(bestMatch.data);

            if (logEvents)
                Debug.Log($"[MidiConductor] HIT: {bestMatch.data.noteType} (offset {(currentSongTime - bestMatch.data.hitTimeSeconds) * 1000.0:F0} ms)");

            if (bestMatch.data.IsTap)
            {
                // Taps finish right away and disappear
                bestMatch.isResolved = true;
                if (bestMatch.visual != null)
                    bestMatch.visual.gameObject.SetActive(false);
            }
            else
            {
                // Holds stay active and glow until released or completed
                bestMatch.isHolding = true;
                if (bestMatch.visual != null)
                    bestMatch.visual.SetHolding(true);
            }
        }

        private void UpdateNotePositionsAndCleanup()
        {
            double approach = levelData.approachTimeSeconds;

            for (int i = activeNotes.Count - 1; i >= 0; i--)
            {
                ActiveNote item = activeNotes[i];
                double spawnTime = item.data.hitTimeSeconds - approach;
                float progress = (float)((currentSongTime - spawnTime) / approach);

                if (item.visual != null)
                    item.visual.SetNormalizedPosition(spawnPoint.position, hitLinePoint.position, progress);

                // Remove old notes after their tail passes the hit line
                if (currentSongTime > item.data.hitTimeSeconds + item.data.playableDurationSeconds + 0.6)
                {
                    if (item.visual != null)
                        Destroy(item.visual.gameObject);
                    activeNotes.RemoveAt(i);
                }
            }
        }

        private void ClearActiveNotes()
        {
            for (int i = 0; i < activeNotes.Count; i++)
            {
                if (activeNotes[i].visual != null)
                    Destroy(activeNotes[i].visual.gameObject);
            }
            activeNotes.Clear();
        }
    }
}