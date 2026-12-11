using UnityEngine;
using PilloRhythm.Core;

namespace PilloRhythm.Input
{
    public class NoteEvaluator : MonoBehaviour
    {
        [Header("Settings")]
        public PilloInputSettings settings;

        // Evaluate if a tap note was hit correctly
        public bool EvaluateTap(NoteEventData note, int peakPressure)
        {
            switch (note.noteType)
            {
                case PilloNoteType.NormalTap:
                    // Any comfortable press is accepted
                    return peakPressure >= settings.pressThreshold;

                case PilloNoteType.SoftTap:
                    // Peak must be within soft band (very forgiving)
                    return peakPressure <= settings.softBandMax + settings.gradualZoneProgressionTolerance;

                case PilloNoteType.HardTap:
                    // Peak must be within hard band (very forgiving)
                    return peakPressure >= settings.hardBandMin - settings.gradualZoneProgressionTolerance;

                default:
                    return false;
            }
        }

        // Evaluate if a hold note is being held correctly
        public bool EvaluateHoldActive(NoteEventData note, int currentPressure, float timeOutOfBand)
        {
            // Grace period: allow brief pressure drops
            if (timeOutOfBand > settings.holdGracePeriodSeconds)
                return false;

            switch (note.noteType)
            {
                case PilloNoteType.NormalHold:
                    return currentPressure >= settings.pressThreshold;

                case PilloNoteType.SoftHold:
                    // Must stay in soft zone (with tolerance)
                    return currentPressure <= settings.softBandMax + settings.gradualZoneProgressionTolerance;

                case PilloNoteType.HardHold:
                    // Must stay in hard zone (with tolerance)
                    return currentPressure >= settings.hardBandMin - settings.gradualZoneProgressionTolerance;

                default:
                    return false;
            }
        }

        // Evaluate if a gradual note completed successfully
        public bool EvaluateGradualComplete(NoteEventData note, int startPressure, int endPressure)
        {
            int tolerance = settings.gradualZoneProgressionTolerance;

            switch (note.noteType)
            {
                case PilloNoteType.GradualPress:
                    // Must go from low to high (direction matters, not exact curve)
                    return endPressure > startPressure + tolerance;

                case PilloNoteType.GradualRelease:
                    // Must go from high to low (direction matters, not exact curve)
                    return startPressure > endPressure + tolerance;

                default:
                    return false;
            }
        }

        // Check if pressure is in the correct zone for a note type
        public bool IsInCorrectZone(NoteEventData note, int pressure)
        {
            int tolerance = settings.gradualZoneProgressionTolerance;

            switch (note.noteType)
            {
                case PilloNoteType.SoftTap:
                case PilloNoteType.SoftHold:
                    return pressure <= settings.softBandMax + tolerance;

                case PilloNoteType.HardTap:
                case PilloNoteType.HardHold:
                    return pressure >= settings.hardBandMin - tolerance;

                case PilloNoteType.NormalTap:
                case PilloNoteType.NormalHold:
                    return pressure >= settings.pressThreshold;

                default:
                    return true;
            }
        }
    }
}