using UnityEngine;

namespace PilloRhythm.Core
{
    public class NoteVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Visual Size")]
        public float tapWidth = 0.7f;
        public float noteHeight = 0.7f;

        public NoteEventData Data { get; private set; }

        private float worldLength;
        private bool isLongNote;
        private Color baseColor;

        public void Initialize(NoteEventData data, float trackDistance, double approachTimeSeconds)
        {
            Data = data;

            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            // Set the base color for the note type
            baseColor = GetColorForNoteType(data.noteType);
            if (spriteRenderer != null)
                spriteRenderer.color = baseColor;

            // Calculate exact length in world units from track speed and hold duration
            isLongNote = !data.IsTap && data.playableDurationSeconds > 0.05;
            if (isLongNote && approachTimeSeconds > 0.001)
            {
                float unitsPerSecond = trackDistance / (float)approachTimeSeconds;
                worldLength = unitsPerSecond * (float)data.playableDurationSeconds;
            }
            else
            {
                worldLength = tapWidth;
            }

            // Divide by the sprite's native width so the final world length is exact
            float spriteWidth = (spriteRenderer != null && spriteRenderer.sprite != null)
                ? spriteRenderer.sprite.bounds.size.x
                : 1f;

            float scaleX = worldLength / Mathf.Max(0.001f, spriteWidth);
            transform.localScale = new Vector3(scaleX, noteHeight, 1f);
        }

        // path = 0 -> spawn point, path = 1 -> hit line
        public void SetNormalizedPosition(Vector3 spawnPos, Vector3 hitLinePos, float path)
        {
            Vector3 headPos = Vector3.LerpUnclamped(spawnPos, hitLinePos, path);

            if (isLongNote)
            {
                // Shift center backward so the front edge reaches the hit line at hitTimeSeconds
                Vector3 tailDirection = (spawnPos - hitLinePos).normalized;
                transform.position = headPos + tailDirection * (worldLength * 0.5f);
            }
            else
            {
                // Keep tap notes centered on the hit line
                transform.position = headPos;
            }
        }

        public void SetHolding(bool holding)
        {
            // Brighten the note slightly while the player is holding it
            if (spriteRenderer == null) return;
            spriteRenderer.color = holding ? Color.Lerp(baseColor, Color.white, 0.45f) : baseColor;
        }

        public void SetDimmed()
        {
            // Fade the note when missed or released early
            if (spriteRenderer == null) return;
            Color faded = baseColor;
            faded.a = 0.25f;
            spriteRenderer.color = faded;
        }

        private static Color GetColorForNoteType(PilloNoteType type)
        {
            return type switch
            {
                PilloNoteType.NormalTap => new Color(0.20f, 0.50f, 0.95f),      // blue
                PilloNoteType.NormalHold => new Color(0.20f, 0.50f, 0.95f),
                PilloNoteType.SoftTap => new Color(0.45f, 0.80f, 1.00f),        // light blue
                PilloNoteType.SoftHold => new Color(0.45f, 0.80f, 1.00f),
                PilloNoteType.HardTap => new Color(0.08f, 0.22f, 0.65f),        // dark blue
                PilloNoteType.HardHold => new Color(0.08f, 0.22f, 0.65f),
                PilloNoteType.GradualPress => new Color(1.00f, 0.72f, 0.30f),   // light orange
                PilloNoteType.GradualRelease => new Color(0.85f, 0.40f, 0.08f), // darker orange
                _ => new Color(0.20f, 0.50f, 0.95f)
            };
        }
    }
}