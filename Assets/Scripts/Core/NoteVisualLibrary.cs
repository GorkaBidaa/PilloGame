using UnityEngine;

namespace PilloRhythm.Core
{
    [CreateAssetMenu(fileName = "NoteVisualLibrary", menuName = "Pillo Rhythm/Note Visual Library")]
    public class NoteVisualLibrary : ScriptableObject
    {
        [Header("Prefab References (Drag & Drop)")]
        public NoteVisual normalTapPrefab;
        public NoteVisual normalHoldPrefab;
        public NoteVisual softTapPrefab;
        public NoteVisual softHoldPrefab;
        public NoteVisual hardTapPrefab;
        public NoteVisual hardHoldPrefab;
        public NoteVisual gradualPressPrefab;
        public NoteVisual gradualReleasePrefab;

        public NoteVisual GetPrefab(PilloNoteType noteType)
        {
            return noteType switch
            {
                PilloNoteType.NormalTap => normalTapPrefab,
                PilloNoteType.NormalHold => normalHoldPrefab,
                PilloNoteType.SoftTap => softTapPrefab,
                PilloNoteType.SoftHold => softHoldPrefab,
                PilloNoteType.HardTap => hardTapPrefab,
                PilloNoteType.HardHold => hardHoldPrefab,
                PilloNoteType.GradualPress => gradualPressPrefab,
                PilloNoteType.GradualRelease => gradualReleasePrefab,
                _ => null
            };
        }
    }
}