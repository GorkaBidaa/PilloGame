using System.Collections;
using UnityEngine;

public class SqueezeAnimation : MonoBehaviour
{

    private Vector3 restScale;
    private Coroutine animationRoutine;

    private void Awake()
    {
        restScale = transform.localScale;
    }

    public void Play()
    {
        if (animationRoutine != null)
            StopCoroutine(animationRoutine);

        animationRoutine = StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        yield return ScaleTo(Vector3.Scale(restScale, new Vector3(0.92f, 0.92f, 1f)), 0.06f);
        yield return ScaleTo(Vector3.Scale(restScale, new Vector3(1.08f, 1.08f, 1f)), 0.10f);
        yield return ScaleTo(restScale, 0.08f);
    }

    private IEnumerator ScaleTo(Vector3 target, float duration)
    {
        Vector3 start = transform.localScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
            transform.localScale = Vector3.Lerp(start, target, t);
            yield return null;

        }
        transform.localScale = target;
    }
    
    void Start()
    {
       
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
