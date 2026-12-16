using UnityEngine;

namespace PilloRhythm.Core
{
    public class NoteVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Visual Size")]
        public float tapWidth = 0.7f;
        public float noteHeight = 0.7f;

        [Header("Vertical Offset by Note Type")]
        [Tooltip("Y offset for Soft notes. Negative = below hitline.")]
        public float softYOffset = -0.5f;
        [Tooltip("Y offset for Hard notes. Positive = above hitline.")]
        public float hardYOffset = 0.5f;

        [Header("State Feedback")]
        [Range(0f, 1f)]
        public float holdBrightenAmount = 0.45f;

        [Tooltip("Color applied on Miss or Early Release.")]
        public Color missedColor = new Color(0.35f, 0.35f, 0.35f, 0.45f);

        public NoteEventData Data { get; private set; }
        private float worldLength;
        private bool isLongNote;
        private Color baseColor;
        private float verticalOffset;

        public void Initialize(NoteEventData data, float trackDistance, double approachTimeSeconds)
        {
            Data = data;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

            baseColor = GetColorForNoteType(data.noteType);
            if (spriteRenderer != null) spriteRenderer.color = baseColor;

            verticalOffset = GetVerticalOffset(data.noteType);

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

            float spriteWidth = (spriteRenderer != null && spriteRenderer.sprite != null)
                ? spriteRenderer.sprite.bounds.size.x : 1f;
            float scaleX = worldLength / Mathf.Max(0.001f, spriteWidth);
            transform.localScale = new Vector3(scaleX, noteHeight, 1f);
        }

        public void SetNormalizedPosition(Vector3 spawnPos, Vector3 hitLinePos, float path)
        {
            Vector3 headPos = Vector3.LerpUnclamped(spawnPos, hitLinePos, path);
            headPos.y += verticalOffset;

            if (isLongNote)
            {
                Vector3 tailDirection = (spawnPos - hitLinePos).normalized;
                transform.position = headPos + tailDirection * (worldLength * 0.5f);
            }
            else
            {
                transform.position = headPos;
            }
        }

        public void SetHolding(bool holding)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = holding ? Color.Lerp(baseColor, Color.white, holdBrightenAmount) : baseColor;
        }

        public void SetDimmed()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.color = missedColor;
        }

        private float GetVerticalOffset(PilloNoteType type)
        {
            return type switch
            {
                PilloNoteType.SoftTap => hardYOffset,  
                PilloNoteType.SoftHold => hardYOffset, 
                PilloNoteType.HardTap => softYOffset,  
                PilloNoteType.HardHold => softYOffset, 
                _ => 0f
            };
        }

        private static Color GetColorForNoteType(PilloNoteType type)
        {
            return type switch
            {
                PilloNoteType.NormalTap => new Color(0.20f, 0.50f, 0.95f),
                PilloNoteType.NormalHold => new Color(0.20f, 0.50f, 0.95f),
                PilloNoteType.SoftTap => new Color(0.45f, 0.80f, 1.00f),
                PilloNoteType.SoftHold => new Color(0.45f, 0.80f, 1.00f),
                PilloNoteType.HardTap => new Color(0.08f, 0.22f, 0.65f),
                PilloNoteType.HardHold => new Color(0.08f, 0.22f, 0.65f),
                PilloNoteType.GradualPress => new Color(1.00f, 0.72f, 0.30f),
                PilloNoteType.GradualRelease => new Color(0.85f, 0.40f, 0.08f),
                _ => new Color(0.20f, 0.50f, 0.95f)
            };
        }
    }
}