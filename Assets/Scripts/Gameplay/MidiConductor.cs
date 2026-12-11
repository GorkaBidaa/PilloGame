using System;
using System.Collections.Generic;
using UnityEngine;
using PilloRhythm.Core;
using PilloRhythm.Input;

namespace PilloRhythm.Gameplay
{
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(PlayerAudioSlicer))]
    public class MidiConductor : MonoBehaviour
    {
        [Header("Level & Prefab")]
        public MidiLevelDataAsset levelData;
        public NoteVisualLibrary visualLibrary;
        [Tooltip("Fallback prefab if visualLibrary is not assigned.")]
        public NoteVisual notePrefab;

        [Header("Track Positions")]
        public Transform spawnPoint;
        public Transform hitLinePoint;

        [Header("Seek & Playback")]
        [Min(0f)]
        public double startAtSeconds = 0.0;
        public double scheduleDelay = 0.5;

        [Header("Hit Detection")]
        public double hitWindowSeconds = 0.20;
        public bool checkPressureRange = false;

        [Header("Audio Continuity")]
        [Range(0f, 3f)]
        public double maxTailSeconds = 1.5;

        public bool logEvents = true;

        [Header("Live Readout (Read Only)")]
        public double currentSongTime;
        public int latestPilloPressure;

        public event Action<NoteEventData> OnNoteHit;
        public event Action<NoteEventData> OnHoldCompleted;
        public event Action<NoteEventData> OnHoldReleasedEarly;
        public event Action<NoteEventData> OnNoteMissed;
        public event Action<double> OnSongTimeUpdated;

        private AudioSource musicSource;
        private PlayerAudioSlicer audioSlicer;
        private NoteEvaluator noteEvaluator;
        private double dspSongStartTime;
        private bool isPlaying;
        private int nextNoteIndex;
        private bool isInputHeld;
        private float holdOutOfBandTimer;

        private class ActiveNote
        {
            public NoteVisual visual;
            public NoteEventData data;
            public int noteIndex;
            public bool wasHit;
            public bool isHolding;
            public bool isResolved;
            public int startPressure;
        }

        private readonly List<ActiveNote> activeNotes = new List<ActiveNote>();

        private void Start()
        {
            musicSource = GetComponent<AudioSource>();
            audioSlicer = GetComponent<PlayerAudioSlicer>();
            noteEvaluator = GetComponent<NoteEvaluator>(); // Optional
            StartLevel();
        }

        public void StartLevel()
        {
            if (levelData == null || levelData.musicClip == null)
            {
                Debug.LogError("[MidiConductor] Assign a MidiLevelDataAsset with a musicClip.");
                return;
            }

            ClearActiveNotes();
            audioSlicer.StopAll();
            audioSlicer.SetClips(levelData.playerClip, levelData.missSfxClip);

            double clampedSongStart = Math.Max(0.0, startAtSeconds);
            double audioStartSeconds = clampedSongStart + levelData.firstBeatOffset;
            double maxAudioTime = Math.Max(0.0, levelData.musicClip.length - 0.1);
            audioStartSeconds = Math.Min(audioStartSeconds, maxAudioTime);

            musicSource.Stop();
            musicSource.clip = levelData.musicClip;
            long musicStartSample = (long)Math.Round(audioStartSeconds * levelData.musicClip.frequency);
            musicSource.timeSamples = (int)Math.Clamp(musicStartSample, 0, levelData.musicClip.samples - 1);

            double scheduledStartDsp = AudioSettings.dspTime + scheduleDelay;
            dspSongStartTime = scheduledStartDsp - audioStartSeconds;
            musicSource.PlayScheduled(scheduledStartDsp);
            audioSlicer.StartSyncedPlayback(audioStartSeconds, scheduledStartDsp);

            double startSongTime = clampedSongStart;
            nextNoteIndex = 0;
            while (nextNoteIndex < levelData.notes.Count && levelData.notes[nextNoteIndex].hitTimeSeconds < startSongTime)
            {
                NoteEventData skipped = levelData.notes[nextNoteIndex];
                if (skipped.IsAutoPlay && skipped.hitTimeSeconds + skipped.audioDurationSeconds > startSongTime)
                {
                    double endDsp = ComputeWindowEndDsp(nextNoteIndex);
                    audioSlicer.OpenGateWindow(scheduledStartDsp, endDsp, isPlayerHold: false);
                }
                nextNoteIndex++;
            }

            isInputHeld = false;
            holdOutOfBandTimer = 0f;
            isPlaying = true;
        }

        public void SetInputState(bool isPressed, int pressure)
        {
            isInputHeld = isPressed;
            latestPilloPressure = pressure;
        }

        public void OnInputPressed(int pressure, double pressSongTime)
        {
            if (!isPlaying)
            {
                if (logEvents) Debug.LogWarning("[MidiConductor] Input ignored: the level is not playing.");
                return;
            }
            TryHitClosestNote(pressure, pressSongTime);
        }

        private void Update()
        {
            if (!isPlaying) return;

            double dspTime = AudioSettings.dspTime - dspSongStartTime - levelData.firstBeatOffset;
            currentSongTime = dspTime;
            OnSongTimeUpdated?.Invoke(currentSongTime);

            SpawnUpcomingNotes();
            EvaluateHoldsAndMisses();
            UpdateNotePositionsAndCleanup();
        }

        private double SongTimeToDsp(double songTimeSeconds)
        {
            return dspSongStartTime + levelData.firstBeatOffset + songTimeSeconds;
        }

        private double ComputeWindowEndDsp(int index)
        {
            NoteEventData note = levelData.notes[index];
            double naturalEnd = note.hitTimeSeconds + note.audioDurationSeconds + maxTailSeconds;
            double endSongTime = naturalEnd;

            for (int j = index + 1; j < levelData.notes.Count; j++)
            {
                NoteEventData candidate = levelData.notes[j];
                if (candidate.IsAutoPlay) continue;

                double nextStart = candidate.hitTimeSeconds;
                if (nextStart < naturalEnd)
                {
                    double cutoff = nextStart - (audioSlicer.fadeOutSeconds * 2.0);
                    endSongTime = Math.Max(endSongTime, note.hitTimeSeconds + 0.05);
                    endSongTime = Math.Min(endSongTime, cutoff);
                }
                break;
            }
            return SongTimeToDsp(endSongTime);
        }

        private void SpawnUpcomingNotes()
        {
            double approach = levelData.approachTimeSeconds;
            float trackDistance = Vector3.Distance(spawnPoint.position, hitLinePoint.position);

            while (nextNoteIndex < levelData.notes.Count)
            {
                NoteEventData nextNote = levelData.notes[nextNoteIndex];
                if (currentSongTime >= nextNote.hitTimeSeconds - approach)
                {
                    if (nextNote.IsAutoPlay)
                    {
                        activeNotes.Add(new ActiveNote { visual = null, data = nextNote, noteIndex = nextNoteIndex });
                    }
                    else
                    {
                        // Robust fallback: VisualLibrary -> NotePrefab -> Error
                        NoteVisual prefab = null;
                        if (visualLibrary != null) prefab = visualLibrary.GetPrefab(nextNote.noteType);
                        if (prefab == null) prefab = notePrefab;

                        if (prefab == null)
                        {
                            Debug.LogError($"[MidiConductor] NO PREFAB for {nextNote.noteType}. Assign 'Note Prefab' in Inspector!");
                            nextNoteIndex++;
                            continue;
                        }

                        NoteVisual visual = Instantiate(prefab, spawnPoint.position, Quaternion.identity);
                        visual.Initialize(nextNote, trackDistance, approach);
                        activeNotes.Add(new ActiveNote
                        {
                            visual = visual,
                            data = nextNote,
                            noteIndex = nextNoteIndex,
                            startPressure = latestPilloPressure
                        });
                    }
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

                if (item.data.IsAutoPlay)
                {
                    if (currentSongTime >= item.data.hitTimeSeconds - 0.10)
                    {
                        item.wasHit = true;
                        item.isResolved = true;
                        double startDsp = SongTimeToDsp(item.data.hitTimeSeconds) - audioSlicer.fadeInSeconds;
                        double endDsp = ComputeWindowEndDsp(item.noteIndex);
                        audioSlicer.OpenGateWindow(startDsp, endDsp, isPlayerHold: false);
                        if (logEvents) Debug.Log($"[MidiConductor] AUTO-PLAY at {item.data.hitTimeSeconds:F2}s");
                    }
                    continue;
                }

                if (item.isHolding)
                {
                    double holdEndTime = item.data.hitTimeSeconds + item.data.playableDurationSeconds;

                    // Null-safe evaluator
                    bool inCorrectZone = true;
                    if (noteEvaluator != null) inCorrectZone = noteEvaluator.IsInCorrectZone(item.data, latestPilloPressure);

                    if (!inCorrectZone) holdOutOfBandTimer += Time.deltaTime;
                    else holdOutOfBandTimer = 0f;

                    if (currentSongTime >= holdEndTime - 0.05)
                    {
                        bool success = true;
                        if (noteEvaluator != null && (item.data.noteType == PilloNoteType.GradualPress || item.data.noteType == PilloNoteType.GradualRelease))
                        {
                            success = noteEvaluator.EvaluateGradualComplete(item.data, item.startPressure, latestPilloPressure);
                        }

                        item.isHolding = false;
                        item.isResolved = true;
                        audioSlicer.CompleteActiveHold();
                        if (item.visual != null) item.visual.gameObject.SetActive(false);

                        if (success)
                        {
                            OnHoldCompleted?.Invoke(item.data);
                            if (logEvents) Debug.Log($"[MidiConductor] HOLD COMPLETE: {item.data.noteType}");
                        }
                        else
                        {
                            if (item.visual != null) item.visual.SetDimmed();
                            OnNoteMissed?.Invoke(item.data);
                        }
                    }
                    else if (!isInputHeld || holdOutOfBandTimer > 0.5f)
                    {
                        item.isHolding = false;
                        item.isResolved = true;
                        audioSlicer.StopActiveSliceWithFade();
                        if (item.visual != null) item.visual.SetDimmed();
                        OnHoldReleasedEarly?.Invoke(item.data);
                    }
                }
                else if (!item.wasHit && currentSongTime > item.data.hitTimeSeconds + hitWindowSeconds)
                {
                    item.isResolved = true;
                    audioSlicer.PlayMissSfx();
                    if (item.visual != null) item.visual.SetDimmed();
                    OnNoteMissed?.Invoke(item.data);
                }
            }
        }

        private void TryHitClosestNote(int pressure, double pressSongTime)
        {
            ActiveNote bestMatch = null;
            double bestDistance = double.MaxValue;

            for (int i = 0; i < activeNotes.Count; i++)
            {
                ActiveNote item = activeNotes[i];
                if (item.wasHit || item.isResolved || item.data.IsAutoPlay) continue;

                double distance = Math.Abs(pressSongTime - item.data.hitTimeSeconds);   // Use the input time.
                if (distance <= hitWindowSeconds && distance < bestDistance)
                {
                    bestDistance = distance;
                    bestMatch = item;
                }
            }

            if (bestMatch == null)
            {
                if (logEvents) Debug.Log($"[MidiConductor] Press with no note in window (t={pressSongTime:F3}, active={activeNotes.Count})");
                return;
            }

            // Null-safe pressure check
            bool pressureOk = true;
            if (checkPressureRange)
            {
                if (noteEvaluator != null)
                {
                    if (bestMatch.data.IsTap) pressureOk = noteEvaluator.EvaluateTap(bestMatch.data, pressure);
                    else pressureOk = noteEvaluator.IsInCorrectZone(bestMatch.data, pressure);
                }
                else
                {
                    // Fallback to original hardcoded check if no evaluator
                    pressureOk = (pressure >= bestMatch.data.minPressure && pressure <= bestMatch.data.maxPressure);
                }
            }

            if (!pressureOk)
            {
                if (logEvents) Debug.Log($"[MidiConductor] WRONG PRESSURE ({pressure}) for {bestMatch.data.noteType}");
                return;
            }

            bestMatch.wasHit = true;
            bestMatch.startPressure = pressure;

            double nowDsp = AudioSettings.dspTime;
            double noteHitDsp = SongTimeToDsp(bestMatch.data.hitTimeSeconds);
            double endDsp = ComputeWindowEndDsp(bestMatch.noteIndex);
            double startDsp;

            if (nowDsp < noteHitDsp)
            {
                double guardPointDsp = noteHitDsp - audioSlicer.fadeOutSeconds - 0.005;
                if (audioSlicer.IsGateScheduledOpenAt(guardPointDsp))
                    startDsp = Math.Max(nowDsp, Math.Min(guardPointDsp, noteHitDsp));
                else
                    startDsp = Math.Max(nowDsp, noteHitDsp - audioSlicer.fadeInSeconds);
            }
            else
            {
                startDsp = nowDsp;
            }

            bool isHold = !bestMatch.data.IsTap;
            audioSlicer.OpenGateWindow(startDsp, endDsp, isPlayerHold: isHold);
            OnNoteHit?.Invoke(bestMatch.data);

            if (logEvents) Debug.Log($"[MidiConductor] HIT: {bestMatch.data.noteType} (offset {(currentSongTime - bestMatch.data.hitTimeSeconds) * 1000.0:F0} ms)");

            if (bestMatch.data.IsTap)
            {
                bestMatch.isResolved = true;
                if (bestMatch.visual != null) bestMatch.visual.gameObject.SetActive(false);
            }
            else
            {
                bestMatch.isHolding = true;
                holdOutOfBandTimer = 0f;
                if (bestMatch.visual != null) bestMatch.visual.SetHolding(true);
            }
        }

        private void UpdateNotePositionsAndCleanup()
        {
            double approach = levelData.approachTimeSeconds;
            for (int i = activeNotes.Count - 1; i >= 0; i--)
            {
                ActiveNote item = activeNotes[i];
                if (item.data.IsAutoPlay)
                {
                    if (item.isResolved) activeNotes.RemoveAt(i);
                    continue;
                }

                double spawnTime = item.data.hitTimeSeconds - approach;
                float progress = (float)((currentSongTime - spawnTime) / approach);

                if (item.visual != null) item.visual.SetNormalizedPosition(spawnPoint.position, hitLinePoint.position, progress);

                if (currentSongTime > item.data.hitTimeSeconds + item.data.playableDurationSeconds + 0.6)
                {
                    if (item.visual != null) Destroy(item.visual.gameObject);
                    activeNotes.RemoveAt(i);
                }
            }
        }

        private void ClearActiveNotes()
        {
            for (int i = activeNotes.Count - 1; i >= 0; i--)
            {
                if (activeNotes[i].visual != null) Destroy(activeNotes[i].visual.gameObject);
            }
            activeNotes.Clear();
        }
    }
}