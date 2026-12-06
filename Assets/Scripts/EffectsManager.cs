using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EffectsManager : MonoBehaviour
{
    public static EffectsManager Instance { get; private set; }

    [Header("Звуки (необязательные)")]
    public AudioClip crashSound;
    public AudioClip holeSound;
    public AudioClip snowdriftSound;
    public AudioClip brakeSound;
    public AudioClip departSound;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("Автобус")]
    public Transform bus;
    public float frontOffset = 1.2f;
    public float rearOffset = 1.4f;

    [Header("Столкновение с машиной")]
    public float crashHitStop = 0.12f;

    [Header("Камера: разгон и торможение")]
    public bool speedCamera = true;
    [Tooltip("При разгоне камера отъезжает (0.06 = на 6%)")]
    public float zoomOutOnAccel = 0.06f;
    [Tooltip("При торможении камера приближается")]
    public float zoomInOnBrake = 0.06f;
    [Tooltip("Постоянный отъезд на максимальной скорости (ощущение скорости)")]
    public float highSpeedZoom = 0.04f;
    [Tooltip("Сдвиг камеры по Y: при разгоне вверх (видно больше дороги впереди), при торможении вниз. Отрицательное — наоборот")]
    public float cameraShiftY = 0.5f;
    public float cameraSmooth = 6f;
    public float accelReference = 8f;

    [Header("Куда рисовать вспышку (пусто = первый Canvas)")]
    public Canvas targetCanvas;
    [Tooltip("Куда класть вспышку. Для автомата — GameScreen, чтобы не заливало рамку")]
    public RectTransform flashParent;

    class Puff
    {
        public Transform t;
        public SpriteRenderer sr;
        public Vector3 vel;
        public float age, life, s0, s1, drag;
        public Color color;
    }

    readonly List<Puff> puffs = new List<Puff>();
    Sprite circle;
    AudioSource sfx;

    Camera cam;
    Vector3 camBase;
    float baseOrthoSize;
    float lastSpeed, accelSmooth, camZoom, camOffsetY;
    float shakeAmp, shakeLeft, shakeTotal;
    bool shaking;

    Image flashImage;
    Color flashColor;
    float flashAlpha, flashStart, flashFade;

    Vector3 busBaseScale = Vector3.one;
    Coroutine busAnim;

    void Awake()
    {
        Instance = this;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
        circle = MakeCircle();
    }

    void Start()
    {
        cam = Camera.main;
        if (cam != null)
        {
            camBase = cam.transform.position;
            baseOrthoSize = cam.orthographicSize;
        }
        if (GameManager.Instance != null) lastSpeed = GameManager.Instance.RoadSpeed;

        var b = GetBus();
        if (b != null) busBaseScale = b.localScale;

        var canvas = targetCanvas != null ? targetCanvas : FindFirstObjectByType<Canvas>();
        Transform flashHost = flashParent != null ? (Transform)flashParent
                            : (canvas != null ? canvas.transform : null);
        if (flashHost != null)
        {
            var go = new GameObject("FX_Flash", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(flashHost, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            flashImage = go.GetComponent<Image>();
            flashImage.raycastTarget = false;
            flashImage.color = new Color(1f, 1f, 1f, 0f);
            go.transform.SetAsLastSibling();
        }
    }

    Transform GetBus()
    {
        if (bus != null) return bus;
        if (GameManager.Instance != null) return GameManager.Instance.bus;
        return null;
    }

    Vector3 Front() { var b = GetBus(); return b != null ? b.position + Vector3.up * frontOffset : Vector3.zero; }
    Vector3 Rear()  { var b = GetBus(); return b != null ? b.position + Vector3.down * rearOffset : Vector3.zero; }

    public void OnCrash()
    {
        Play(crashSound);
        Shake(0.4f, 0.6f);
        Flash(new Color(1f, 0.1f, 0.1f), 0.55f, 0.6f);
        Burst(Front(), 18, new Color(1f, 0.7f, 0.2f), 5f, 0.22f, 0.6f, Vector2.zero, 0.5f);
        Burst(Front(), 12, new Color(0.35f, 0.35f, 0.38f), 1.2f, 0.7f, 1.5f, Vector2.up * 0.5f, 1.5f);
        BusPunch(new Vector2(1.1f, 0.9f), 0.25f);
        StartCoroutine(HitStop());
    }

    public void OnHole()
    {
        Play(holeSound);
        Shake(0.14f, 0.2f);
        Burst(Front(), 7, new Color(0.55f, 0.5f, 0.45f), 2f, 0.3f, 0.6f, Vector2.zero, 1f);
        BusPunch(new Vector2(1.06f, 0.95f), 0.2f);
    }

    public void OnSnowdrift()
    {
        Play(snowdriftSound);
        Shake(0.08f, 0.3f);
        Flash(Color.white, 0.25f, 0.4f);
        Burst(Front(), 22, new Color(0.95f, 0.97f, 1f), 3.5f, 0.3f, 0.9f, Vector2.zero, 2f);
        BusPunch(new Vector2(1.04f, 0.96f), 0.25f);
    }

    public void OnBrake()
    {
        Play(brakeSound);
        Shake(0.04f, 0.25f);
        Burst(Rear(), 8, new Color(0.7f, 0.7f, 0.75f), 1.2f, 0.35f, 0.9f, Vector2.down * 0.5f, 1.5f);
        BusPunch(new Vector2(1.03f, 0.94f), 0.3f);
    }

    public void OnDepart()
    {
        Play(departSound);
        Shake(0.06f, 0.35f);
        BusPunch(new Vector2(0.97f, 1.06f), 0.35f);
        StartCoroutine(ExhaustRoutine(4, 0.2f));
    }

    IEnumerator ExhaustRoutine(int times, float interval)
    {
        for (int i = 0; i < times; i++)
        {
            Burst(Rear(), 5, new Color(0.9f, 0.9f, 0.95f), 1.2f, 0.3f, 0.9f, Vector2.down * 1.2f, 1.2f);
            yield return new WaitForSeconds(interval);
        }
    }

    IEnumerator HitStop()
    {
        if (crashHitStop <= 0f) yield break;
        Time.timeScale = 0.1f;
        yield return new WaitForSecondsRealtime(crashHitStop);
        Time.timeScale = 1f;
    }

    void Play(AudioClip c)
    {
        if (c != null) sfx.PlayOneShot(c, sfxVolume);
    }

    public void Shake(float amplitude, float duration)
    {
        shakeAmp = amplitude;
        shakeLeft = shakeTotal = duration;
        shaking = true;
    }

    public void Flash(Color color, float alpha, float fadeTime)
    {
        flashColor = color;
        flashAlpha = flashStart = alpha;
        flashFade = Mathf.Max(0.01f, fadeTime);
    }

    public void BusPunch(Vector2 scale, float time)
    {
        var b = GetBus();
        if (b == null) return;
        if (busAnim != null) { StopCoroutine(busAnim); b.localScale = busBaseScale; }
        busAnim = StartCoroutine(BusPunchRoutine(b, scale, time));
    }

    IEnumerator BusPunchRoutine(Transform b, Vector2 punch, float time)
    {
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            float k = t / time;
            float e = 1f - (1f - k) * (1f - k);
            b.localScale = new Vector3(
                busBaseScale.x * Mathf.Lerp(punch.x, 1f, e),
                busBaseScale.y * Mathf.Lerp(punch.y, 1f, e),
                busBaseScale.z);
            yield return null;
        }
        b.localScale = busBaseScale;
        busAnim = null;
    }

    public void Burst(Vector3 center, int count, Color color, float speed, float size,
                      float life, Vector2 bias, float spread)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("fx");
            go.transform.position = center + (Vector3)(Random.insideUnitCircle * 0.25f * spread);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.sortingOrder = 20;
            sr.color = color;

            float s = size * Random.Range(0.6f, 1.3f);
            go.transform.localScale = Vector3.one * s;

            puffs.Add(new Puff
            {
                t = go.transform,
                sr = sr,
                vel = (Vector3)(Random.insideUnitCircle * speed * spread) + (Vector3)bias,
                life = life * Random.Range(0.7f, 1.2f),
                s0 = s,
                s1 = s * 2f,
                drag = 2f,
                color = color
            });
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        var gm = GameManager.Instance;
        float drift = gm != null ? gm.RoadSpeed * dt : 0f;

        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            var p = puffs[i];
            p.age += dt;
            float k = p.age / p.life;
            if (k >= 1f)
            {
                Destroy(p.t.gameObject);
                puffs.RemoveAt(i);
                continue;
            }
            p.t.position += p.vel * dt + Vector3.down * drift;
            p.vel *= Mathf.Max(0f, 1f - p.drag * dt);
            p.t.localScale = Vector3.one * Mathf.Lerp(p.s0, p.s1, k);
            var c = p.color; c.a = p.color.a * (1f - k);
            p.sr.color = c;
        }
    }

    void LateUpdate()
    {
        float udt = Time.unscaledDeltaTime;

        if (cam != null)
        {
            UpdateSpeedCamera(udt);

            Vector3 pos = camBase + new Vector3(0f, camOffsetY, 0f);
            if (shakeLeft > 0f)
            {
                shakeLeft -= udt;
                float k = Mathf.Clamp01(shakeLeft / shakeTotal);
                Vector2 o = Random.insideUnitCircle * shakeAmp * k;
                pos += new Vector3(o.x, o.y, 0f);
            }
            shaking = shakeLeft > 0f;
            cam.transform.position = pos;
            cam.orthographicSize = baseOrthoSize * (1f + camZoom);
        }

        if (flashImage != null)
        {
            if (flashAlpha > 0f)
            {
                flashAlpha -= flashStart * udt / flashFade;
                var c = flashColor; c.a = Mathf.Max(0f, flashAlpha);
                flashImage.color = c;
            }
        }
    }
    void UpdateSpeedCamera(float udt)
    {
        var gm = GameManager.Instance;
        float targetZoom = 0f, targetOffset = 0f;

        if (gm != null && speedCamera && udt > 0f)
        {
            float v = gm.RoadSpeed;
            float rawAccel = (v - lastSpeed) / udt;
            lastSpeed = v;
            accelSmooth = Mathf.Lerp(accelSmooth, rawAccel, Mathf.Clamp01(10f * udt));

            float a = Mathf.Clamp(accelSmooth / Mathf.Max(0.01f, accelReference), -1f, 1f);
            float speed01 = Mathf.InverseLerp(gm.minSpeed, gm.maxSpeed, v);

            targetZoom = (a > 0f ? a * zoomOutOnAccel : a * zoomInOnBrake) + speed01 * highSpeedZoom;
            targetOffset = a * cameraShiftY;
        }

        float s = Mathf.Clamp01(cameraSmooth * udt);
        camZoom = Mathf.Lerp(camZoom, targetZoom, s);
        camOffsetY = Mathf.Lerp(camOffsetY, targetOffset, s);
    }

    static Sprite MakeCircle()
    {
        int n = 32;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float r = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(d));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }
}
