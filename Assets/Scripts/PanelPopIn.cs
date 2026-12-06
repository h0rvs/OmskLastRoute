using System.Collections;
using UnityEngine;

public class PanelPopIn : MonoBehaviour
{
    public float startDelay = 0f;
    public float duration = 0.5f;
    public float startScale = 0.6f;
    public float overshoot = 1.7f;

    RectTransform rt;
    CanvasGroup cg;
    Vector3 baseScale;
    Coroutine routine;

    void Awake()
    {
        rt = (RectTransform)transform;
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        baseScale = rt.localScale;
    }

    void OnEnable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Play());
    }

    float EaseOutBack(float x)
    {
        float c1 = overshoot, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    IEnumerator Play()
    {
        rt.localScale = baseScale * startScale;
        cg.alpha = 0f;

        if (startDelay > 0f) yield return new WaitForSecondsRealtime(startDelay);

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            rt.localScale = baseScale * Mathf.LerpUnclamped(startScale, 1f, EaseOutBack(k));
            cg.alpha = Mathf.Clamp01(k * 3f);
            yield return null;
        }
        rt.localScale = baseScale;
        cg.alpha = 1f;
        routine = null;
    }
}
