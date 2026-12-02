using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace PilloRhythm.Core
{
    [CreateAssetMenu(fileName = "NewMidiLevel", menuName = "Pillo Rhythm/MIDI Level Data")]
    public class MidiLevelDataAsset : ScriptableObject
    {
        [Header("Audio Tracks")]
        [FormerlySerializedAs("songClip")]
        [Tooltip("background track (music.wav).")]
        public AudioClip musicClip;

        [Tooltip("Player melody track (player.wav).")]
        public AudioClip playerClip;

        [Tooltip("Sound played when a note is missed.")]
        public AudioClip missSfxClip;

        [Header("Timing Settings")]
        [Tooltip("Manual offset in seconds if the audio has silence at the start.")]
        public double firstBeatOffset = 0.0;

        [Tooltip("How many seconds before the hit time a note spawns.")]
        public double approachTimeSeconds = 2.0;

#if UNITY_EDITOR
        [Header("MIDI Source")]
        [Tooltip("Drag player.mid exported, then click 'Import Notes from MIDI'.")]
        public Object midiFileAsset;
#endif

        [Header("Imported Notes")]
        public List<NoteEventData> notes = new List<NoteEventData>();
    }
}