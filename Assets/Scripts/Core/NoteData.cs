using System;
using UnityEngine;

namespace PilloRhythm.Core
{
    public enum PilloNoteType
    {
        AutoPlay,
        NormalTap,
        NormalHold,
        SoftTap,
        HardTap,
        SoftHold,
        HardHold,
        GradualPress,
        GradualRelease
    }

    [Serializable]
    public struct NoteEventData
    {
        [Tooltip("Hit time in seconds from the start of the song.")]
        public double hitTimeSeconds;

        [Tooltip("Real musical duration from MIDI in seconds.")]
        public double audioDurationSeconds;

        [Tooltip("Gameplay hold duration in seconds (0 for Taps and AutoPlay; full length for Holds and Graduals).")]
        public double playableDurationSeconds;

        [Tooltip("Pillo note type mapped from MIDI Channel (0-8).")]
        public PilloNoteType noteType;

        [Range(0, 100)]
        [Tooltip("Minimum accepted pressure (0-100).")]
        public int minPressure;

        [Range(0, 100)]
        [Tooltip("Maximum accepted pressure (0-100).")]
        public int maxPressure;

        public bool IsAutoPlay => noteType == PilloNoteType.AutoPlay;

        public bool IsTap => noteType == PilloNoteType.NormalTap
            || noteType == PilloNoteType.SoftTap
            || noteType == PilloNoteType.HardTap;
    }
}