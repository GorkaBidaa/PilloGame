using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class UISpritesAnimation : MonoBehaviour
{
    [Header("Pillow sprite animation")]
    public Image image;
    public Sprite[] sprites;
    public float duration = 0.5f;

    [Header("Multiplier burst animation")]
    [SerializeField] private Image[] burstSprites = new Image[0];
    [SerializeField, Min(0f)] private float burstRiseDistance = 48f;
    [SerializeField, Min(0.01f)] private float burstDuration = 0.75f;

    [Header("Multiplier text pop")]
    [SerializeField] private RectTransform multiplierText;
    [SerializeField] private RectTransform counterText;
    [SerializeField] private Vector2 textShift = new Vector2(12f, 12f);
    [SerializeField, Min(1f)] private float textScale = 1.2f;

    [Header("Multiplier sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip multiplierPopSfx;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    [Header("Multiplier vignette")]
    [SerializeField] private Image vignetteImage;
    [SerializeField, Range(0f, 1f)] private float vignettePeakAlpha = 0.6f;

    private Coroutine squeezeRoutine;
    private Coroutine burstRoutine;
    private Coroutine textPopRoutine;
    private Coroutine vignetteRoutine;

    private Vector2[] burstStartPositions;
    private Color[] burstOriginalColors;

    private Vector2 textStartPosition;
    private Vector3 textStartScale;
    private Color vignetteOriginalColor;

    private void Awake()
    {
        if (multiplierText != null)
        {
            textStartPosition = multiplierText.anchoredPosition;
            textStartScale = multiplierText.localScale;
        }

        if (vignetteImage != null)
        {
            vignetteOriginalColor = vignetteImage.color;
            vignetteImage.raycastTarget = false;
            SetVignetteAlpha(0f);
        }

        burstStartPositions = new Vector2[burstSprites.Length];
        burstOriginalColors = new Color[burstSprites.Length];

        for (int i = 0; i < burstSprites.Length; i++)
        {
            Image icon = burstSprites[i];

            burstStartPositions[i] = icon.rectTransform.anchoredPosition;
            burstOriginalColors[i] = icon.color;

            icon.raycastTarget = false;
            ResetBurstSprite(i);
        }
    }

    // successful hit.
    public void Squeeze()
    {
        if (image == null || sprites == null || sprites.Length == 0)
            return;

        if (squeezeRoutine != null)
            StopCoroutine(squeezeRoutine);

        squeezeRoutine = StartCoroutine(SqueezeRoutine());

        if (multiplierText != null)
        {
            if (textPopRoutine != null)
                StopCoroutine(textPopRoutine);

            ResetTextTransform();
            textPopRoutine = StartCoroutine(TextPopRoutine());
        }
    }

    public void MultiplierPop()
    {
        Squeeze(); // Also animates the multiplier text.

        if (burstRoutine != null)
            StopCoroutine(burstRoutine);

        for (int i = 0; i < burstSprites.Length; i++)
            ResetBurstSprite(i);

        burstRoutine = StartCoroutine(BurstRoutine());

        if (audioSource != null && multiplierPopSfx != null)
            audioSource.PlayOneShot(multiplierPopSfx, sfxVolume);

        if (vignetteImage != null)
        {
            if (vignetteRoutine != null)
                StopCoroutine(vignetteRoutine);

            SetVignetteAlpha(0f);
            vignetteRoutine = StartCoroutine(VignetteRoutine());
        }
    }

    // Call on a miss to clear feedback that is still playing.
    public void CancelMultiplierPop()
    {
        if (textPopRoutine != null)
            StopCoroutine(textPopRoutine);

        textPopRoutine = null;
        ResetTextTransform();

        if (burstRoutine != null)
            StopCoroutine(burstRoutine);

        burstRoutine = null;

        for (int i = 0; i < burstSprites.Length; i++)
            ResetBurstSprite(i);

        if (vignetteRoutine != null)
            StopCoroutine(vignetteRoutine);

        vignetteRoutine = null;
        SetVignetteAlpha(0f);
    }

    private IEnumerator SqueezeRoutine()
    {
        float frameTime = Mathf.Max(0.01f, duration) / sprites.Length;

        for (int i = 0; i < sprites.Length; i++)
        {
            image.sprite = sprites[i];

            float elapsed = 0f;
            while (elapsed < frameTime)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        image.sprite = sprites[0]; // First sprite
        squeezeRoutine = null;
    }

    private IEnumerator TextPopRoutine()
    {
        float elapsed = 0f;
        float total = Mathf.Max(0.01f, duration);

        while (elapsed < total)
        {
            elapsed += Time.unscaledDeltaTime;
            float amount = PopAmount(Mathf.Clamp01(elapsed / total));

            multiplierText.anchoredPosition =
                textStartPosition + textShift * amount;

            //counterText.anchoredPosition =
             //   textStartPosition + textShift * amount;

            multiplierText.localScale =
                textStartScale * (1f + (textScale - 1f) * amount);

            counterText.localScale =
                textStartScale * (1f + (textScale - 1f) * amount);

            yield return null;
        }

        ResetTextTransform();
        textPopRoutine = null;
    }

    private IEnumerator BurstRoutine()
    {
        for (int i = 0; i < burstSprites.Length; i++)
        {
            burstSprites[i].color = burstOriginalColors[i];
            burstSprites[i].gameObject.SetActive(true);
        }

        float elapsed = 0f;

        while (elapsed < burstDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / burstDuration);

            for (int i = 0; i < burstSprites.Length; i++)
            {
                Image icon = burstSprites[i];

                icon.rectTransform.anchoredPosition =
                    burstStartPositions[i]
                    + Vector2.up * (burstRiseDistance * t);

                Color color = burstOriginalColors[i];
                color.a *= 1f - t;
                icon.color = color;
            }

            yield return null;
        }

        for (int i = 0; i < burstSprites.Length; i++)
            ResetBurstSprite(i);

        burstRoutine = null;
    }

    private IEnumerator VignetteRoutine()
    {
        float elapsed = 0f;
        float total = Mathf.Max(0.01f, duration);

        while (elapsed < total)
        {
            elapsed += Time.unscaledDeltaTime;
            float amount = PopAmount(Mathf.Clamp01(elapsed / total));

            SetVignetteAlpha(vignettePeakAlpha * amount);
            yield return null;
        }

        SetVignetteAlpha(0f);
        vignetteRoutine = null;
    }

    
    private float PopAmount(float t)
    {
        if (t < 0.4f)
            return Mathf.SmoothStep(0f, 1f, t / 0.4f);

        return 1f - Mathf.SmoothStep(0f, 1f, (t - 0.4f) / 0.6f);
    }

    private void ResetTextTransform()
    {
        if (multiplierText == null)
            return;

        multiplierText.anchoredPosition = textStartPosition;
        multiplierText.localScale = textStartScale;
    }

    private void ResetBurstSprite(int index)
    {
        Image icon = burstSprites[index];

        icon.rectTransform.anchoredPosition = burstStartPositions[index];
        icon.rectTransform.localScale = Vector3.one;

        Color color = burstOriginalColors[index];
        color.a = 0f;
        icon.color = color;

        icon.gameObject.SetActive(false);
    }

    private void SetVignetteAlpha(float alpha)
    {
        if (vignetteImage == null)
            return;

        Color color = vignetteOriginalColor;
        color.a = alpha;
        vignetteImage.color = color;
    }
}