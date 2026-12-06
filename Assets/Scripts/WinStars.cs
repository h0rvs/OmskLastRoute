using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WinStars : MonoBehaviour
{
    [Header("Звёзды (поверх мест на спрайте победы)")]
    public Image starFinish;
    public Image starTime;
    public Image starMoney;

    [Header("Подписи под звёздами (необязательно)")]
    public TMP_Text labelFinish;
    public TMP_Text labelTime;
    public TMP_Text labelMoney;
    public string finishEarned = "Доехали!";
    public string timeEarned = "Уложились во время";
    public string timeMissed = "Не уложились во время";
    public string moneyEarned = "Собрали выручку";
    public string moneyMissed = "Не хватило выручки";
    public Color missedColor = new Color(1f, 1f, 1f, 0.45f);

    [Header("Анимация")]
    public float startDelay = 0.6f;
    public float delayBetween = 0.5f;
    public float flyTime = 0.55f;
    public Vector2 flyFrom = new Vector2(0f, 450f);
    public float startScale = 3f;
    public float spinDegrees = 360f;
    public float landPunch = 1.3f;
    public float overshoot = 1.8f;

    [Header("Звук (необязательно)")]
    public AudioClip starSound;
    [Range(0f, 1f)] public float volume = 1f;
    public float pitchStep = 0.15f;

    struct StarData { public Image img; public Vector2 pos; public Vector3 scale; }

    StarData[] stars;
    AudioSource src;
    Coroutine routine;

    void Awake()
    {
        stars = new[]
        {
            new StarData { img = starFinish },
            new StarData { img = starTime },
            new StarData { img = starMoney }
        };
        for (int i = 0; i < stars.Length; i++)
            if (stars[i].img != null)
            {
                stars[i].pos = stars[i].img.rectTransform.anchoredPosition;
                stars[i].scale = stars[i].img.rectTransform.localScale;
            }

        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
    }

    void OnEnable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        var gm = GameManager.Instance;
        bool[] earned =
        {
            gm != null && gm.StarFinish,
            gm != null && gm.StarTime,
            gm != null && gm.StarMoney
        };

        for (int i = 0; i < stars.Length; i++)
            if (stars[i].img != null) stars[i].img.gameObject.SetActive(false);

        SetLabel(labelFinish, earned[0] ? finishEarned : "", earned[0]);
        SetLabel(labelTime, earned[1] ? timeEarned : timeMissed, earned[1]);
        SetLabel(labelMoney, earned[2] ? moneyEarned : moneyMissed, earned[2]);

        yield return new WaitForSecondsRealtime(startDelay);

        int shown = 0;
        for (int i = 0; i < stars.Length; i++)
        {
            if (!earned[i] || stars[i].img == null) continue;

            yield return StartCoroutine(FlyIn(stars[i].img, stars[i].pos, stars[i].scale, shown));
            shown++;
            yield return new WaitForSecondsRealtime(delayBetween);
        }
        routine = null;
    }

    void SetLabel(TMP_Text label, string text, bool earned)
    {
        if (label == null) return;
        label.text = text;
        label.color = earned ? Color.white : missedColor;
    }

    float EaseOutBack(float x)
    {
        float c1 = overshoot, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    IEnumerator FlyIn(Image star, Vector2 target, Vector3 baseScale, int index)
    {
        var rt = star.rectTransform;
        var cg = star.GetComponent<CanvasGroup>();
        if (cg == null) cg = star.gameObject.AddComponent<CanvasGroup>();

        star.gameObject.SetActive(true);

        for (float t = 0f; t < flyTime; t += Time.unscaledDeltaTime)
        {
            float k = t / flyTime;
            float e = EaseOutBack(k);
            rt.anchoredPosition = Vector2.LerpUnclamped(target + flyFrom, target, e);
            rt.localScale = baseScale * Mathf.LerpUnclamped(startScale, 1f, e);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpUnclamped(spinDegrees, 0f, e));
            cg.alpha = Mathf.Clamp01(k * 4f);
            yield return null;
        }

        if (starSound != null)
        {
            src.pitch = 1f + pitchStep * index;
            src.PlayOneShot(starSound, volume);
        }

        const float punchTime = 0.18f;
        for (float t = 0f; t < punchTime; t += Time.unscaledDeltaTime)
        {
            float k = t / punchTime;
            rt.localScale = baseScale * Mathf.Lerp(landPunch, 1f, k);
            yield return null;
        }

        rt.anchoredPosition = target;
        rt.localScale = baseScale;
        rt.localRotation = Quaternion.identity;
        cg.alpha = 1f;
    }
}
