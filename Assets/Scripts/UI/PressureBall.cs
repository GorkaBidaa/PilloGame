using UnityEngine;
using PilloRhythm.Input;

namespace PilloRhythm.UI
{
    public class PressureBall : MonoBehaviour
    {
        [Header("References")]
        public PilloInputManager inputManager;
        public Transform hitLinePoint;

        [Header("Ball Settings")]
        public float ballRadius = 0.15f;
        [Tooltip("Y offset from the hitline where the ball rests at zero pressure. Negative = below hitline (soft zone).")]
        public float baseYOffset = -0.9f;
        [Tooltip("Maximum upward travel from the base position when pressure is 100.")]
        public float maxUpwardDistance = 1.8f;
        public float smoothingSpeed = 15f;

        [Header("Visual")]
        public Color lowPressureColor = new Color(0.45f, 0.80f, 1.00f);
        public Color mediumPressureColor = new Color(0.20f, 0.50f, 0.95f);
        public Color highPressureColor = new Color(0.08f, 0.22f, 0.65f);

        private SpriteRenderer spriteRenderer;
        private Vector3 targetPosition;
        private Vector3 basePosition;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (hitLinePoint != null)
            {
                basePosition = hitLinePoint.position + Vector3.up * baseYOffset;
                transform.position = basePosition;
            }
        }

        private void Update()
        {
            if (inputManager == null || hitLinePoint == null) return;

            int normalizedPressure = inputManager.NormalizedPressure;

            basePosition = hitLinePoint.position + Vector3.up * baseYOffset;

            float normalizedHeight = normalizedPressure / 100f;
            float yOffset = normalizedHeight * maxUpwardDistance;

            targetPosition = basePosition + Vector3.up * yOffset;

            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * smoothingSpeed);

            UpdateColor(normalizedPressure);
        }

        private void UpdateColor(int pressure)
        {
            if (spriteRenderer == null) return;

            Color targetColor;

            if (pressure <= 30)
            {
                targetColor = lowPressureColor;
            }
            else if (pressure <= 60)
            {
                float t = (pressure - 30) / 30f;
                targetColor = Color.Lerp(lowPressureColor, mediumPressureColor, t);
            }
            else
            {
                float t = (pressure - 60) / 40f;
                targetColor = Color.Lerp(mediumPressureColor, highPressureColor, t);
            }

            spriteRenderer.color = targetColor;
        }

        private void OnDrawGizmos()
        {
            if (hitLinePoint == null) return;

            Gizmos.color = Color.cyan;
            Vector3 basePos = hitLinePoint.position + Vector3.up * baseYOffset;
            Gizmos.DrawWireSphere(basePos, ballRadius);

            Gizmos.color = Color.green;
            Vector3 maxPos = basePos + Vector3.up * maxUpwardDistance;
            Gizmos.DrawLine(basePos, maxPos);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(hitLinePoint.position, 0.05f);
        }
    }
}