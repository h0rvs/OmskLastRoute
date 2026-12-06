using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class Landmark
{
    public string title;
    [TextArea(2, 6)] public string guideText;
    public Sprite buildingSprite;
    public Sprite photo;
    public Sprite[] morePhotos;
    public AudioClip voice;

    [Tooltip("На какой дистанции маршрута здание ПОЯВИТСЯ в кадре и экскурсовод начнёт говорить")]
    public float atDistance = 300f;
    [Tooltip("Позиция по X: минус = слева, плюс = справа")]
    public float x = 3.5f;
    public float scale = 1f;

    [System.NonSerialized] public bool spawned;
}

public class LandmarkManager : MonoBehaviour
{
    public static LandmarkManager Instance { get; private set; }


    public bool IsNarrating => narratorPaused || (audioSource != null && audioSource.isPlaying);

    [Header("Достопримечательности")]
    public Landmark[] landmarks;

    [Header("Здания")]
    public int buildingSortingOrder = -5;
    [Range(0.1f, 1f)]
    [Tooltip("Здание едет медленнее дороги (эффект дали). 1 = ровно с дорогой")]
    public float parallax = 0.5f;
    [Tooltip("Если есть озвучка, подогнать скорость здания, чтобы оно было в кадре, пока говорит экскурсовод")]
    public bool autoParallax = true;
    public float expectedSpeed = 5f;
    public float minParallax = 0.3f;

    [Header("Окно экскурсовода (внутри HUD)")]
    public GameObject popupPanel;
    public Image photoImage;
    public TMP_Text titleText;
    public TMP_Text guideText;
    public float minShowTime = 6f;
    public float extraShowTime = 1f;
    [Tooltip("Окно остаётся на экране до следующей достопримечательности")]
    public bool keepPopupUntilNext = true;
    public float photoSwitchTime = 4f;

    [Header("Эффекты смены")]
    public float swapOutTime = 0.2f;
    public float swapInTime = 0.5f;
    public float slideDistance = 600f;
    public float overshoot = 2f;
    public AudioClip popupSound;
    public float photoPunchTime = 0.3f;
    public float photoPunchScale = 1.15f;

    class Active
    {
        public Transform t;
        public float halfH;
        public float parallax;
    }

    readonly List<Active> active = new List<Active>();
    AudioSource audioSource;
    float narrationTimer;
    bool narratorPaused;
    List<Sprite> currentPhotos = new List<Sprite>();
    int photoIndex;
    float photoTimer;

    RectTransform panelRect;
    CanvasGroup panelGroup;
    Vector2 panelBasePos;
    Coroutine panelAnim, photoAnim;
    AudioSource sfx;

    void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;
    }

    void Start()
    {
        if (popupPanel != null)
        {
            panelRect = popupPanel.GetComponent<RectTransform>();
            panelGroup = popupPanel.GetComponent<CanvasGroup>();
            if (panelGroup == null) panelGroup = popupPanel.AddComponent<CanvasGroup>();
            panelBasePos = panelRect.anchoredPosition;
        }
        HidePopup();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        var cam = Camera.main;
        if (gm == null || cam == null) return;

        
        if (gm.State != GameState.Playing && popupPanel != null && popupPanel.activeSelf)
            HidePopup();

        float camHeight = cam.orthographicSize * 2f;
        float top = cam.transform.position.y + cam.orthographicSize;
        float bottom = cam.transform.position.y - cam.orthographicSize;

        if (gm.State == GameState.Playing && landmarks != null)
        {
            foreach (var l in landmarks)
            {
                if (l.spawned || l.buildingSprite == null) continue;
                if (narrationTimer > 0f) break;
                if (gm.Distance >= l.atDistance) SpawnAndAnnounce(l, top, camHeight);
            }
        }

        
        float roadMove = gm.RoadSpeed * Time.deltaTime;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var a = active[i];
            a.t.position += Vector3.down * roadMove * a.parallax;

            if (a.t.position.y < bottom - a.halfH - 1f)
            {
                Destroy(a.t.gameObject);
                active.RemoveAt(i);
            }
        }

        
        if (narrationTimer > 0f && !narratorPaused)
        {
            narrationTimer -= Time.deltaTime;
            if (narrationTimer <= 0f && !keepPopupUntilNext) HidePopup();
        }

        if (popupPanel != null && popupPanel.activeSelf && currentPhotos.Count > 1 && photoImage != null)
        {
            photoTimer -= Time.deltaTime;
            if (photoTimer <= 0f)
            {
                photoIndex = (photoIndex + 1) % currentPhotos.Count;
                photoImage.sprite = currentPhotos[photoIndex];
                photoTimer = photoSwitchTime;
                if (photoAnim != null) StopCoroutine(photoAnim);
                photoAnim = StartCoroutine(PhotoPunch());
            }
        }
    }

    void SpawnAndAnnounce(Landmark l, float top, float camHeight)
    {
        l.spawned = true;

        float halfH = l.buildingSprite.bounds.size.y * l.scale * 0.5f;

        var go = new GameObject("Landmark_" + l.title);
        go.transform.position = new Vector3(l.x, top + halfH, 0f);
        go.transform.localScale = Vector3.one * l.scale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = l.buildingSprite;
        sr.sortingOrder = buildingSortingOrder;

        float p = parallax;
        if (autoParallax && l.voice != null)
        {
            float travel = camHeight + 2f * halfH;
            p = Mathf.Clamp(travel / (l.voice.length * expectedSpeed), minParallax, 1f);
        }

        active.Add(new Active { t = go.transform, halfH = halfH, parallax = p });
        Show(l);
    }

    void Show(Landmark l)
    {
        audioSource.Stop();
        narratorPaused = false;
        float duration = minShowTime;

        if (l.voice != null)
        {
            audioSource.clip = l.voice;
            audioSource.Play();
            duration = Mathf.Max(minShowTime, l.voice.length + extraShowTime);
        }
        narrationTimer = duration;

        if (popupSound != null) sfx.PlayOneShot(popupSound);

        bool wasVisible = popupPanel != null && popupPanel.activeSelf;
        if (panelAnim != null) StopCoroutine(panelAnim);
        panelAnim = StartCoroutine(PanelChange(l, wasVisible));
    }

    
    void ApplyContent(Landmark l)
    {
        if (titleText) titleText.text = l.title;
        if (guideText) guideText.text = l.guideText;

        currentPhotos.Clear();
        if (l.photo != null) currentPhotos.Add(l.photo);
        if (l.morePhotos != null)
            foreach (var ph in l.morePhotos)
                if (ph != null) currentPhotos.Add(ph);
        photoIndex = 0;
        photoTimer = photoSwitchTime;

        if (photoImage)
        {
            photoImage.preserveAspect = true;
            photoImage.enabled = currentPhotos.Count > 0;
            if (currentPhotos.Count > 0) photoImage.sprite = currentPhotos[0];
            photoImage.rectTransform.localScale = Vector3.one;
            var c = photoImage.color; c.a = 1f; photoImage.color = c;
        }
    }

    void SetPanel(float offsetX, float alpha, float scale)
    {
        if (panelRect == null) return;
        panelRect.anchoredPosition = panelBasePos + new Vector2(offsetX, 0f);
        panelRect.localScale = Vector3.one * scale;
        panelGroup.alpha = alpha;
    }

    float EaseOutBack(float x)
    {
        float c1 = overshoot;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    IEnumerator PanelChange(Landmark l, bool wasVisible)
    {
        if (panelRect == null)
        {
            ApplyContent(l);
            if (popupPanel) popupPanel.SetActive(true);
            yield break;
        }

    
        if (wasVisible)
        {
            for (float t = 0f; t < swapOutTime; t += Time.deltaTime)
            {
                float k = t / swapOutTime;
                SetPanel(-slideDistance * k * k, 1f - k, Mathf.Lerp(1f, 0.92f, k));
                yield return null;
            }
        }

    
        SetPanel(-slideDistance, 0f, 0.92f);
        ApplyContent(l);
        popupPanel.SetActive(true);

    
        for (float t = 0f; t < swapInTime; t += Time.deltaTime)
        {
            float k = t / swapInTime;
            float e = EaseOutBack(k);
            SetPanel(-slideDistance * (1f - e), Mathf.Clamp01(k * 3f), Mathf.Lerp(0.92f, 1f, e));
            yield return null;
        }
        SetPanel(0f, 1f, 1f);
        panelAnim = null;
    }

    IEnumerator PhotoPunch()
    {
        var rt = photoImage.rectTransform;
        for (float t = 0f; t < photoPunchTime; t += Time.deltaTime)
        {
            float k = t / photoPunchTime;
            rt.localScale = Vector3.one * Mathf.Lerp(photoPunchScale, 1f, k);
            var c = photoImage.color; c.a = Mathf.Lerp(0.3f, 1f, k); photoImage.color = c;
            yield return null;
        }
        rt.localScale = Vector3.one;
        var c2 = photoImage.color; c2.a = 1f; photoImage.color = c2;
        photoAnim = null;
    }

    public void PauseNarration()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Pause();
            narratorPaused = true;
        }
    }

    public void ResumeNarration()
    {
        if (narratorPaused && audioSource != null)
        {
            audioSource.UnPause();
            narratorPaused = false;
        }
    }

    void HidePopup()
    {
        if (panelAnim != null) { StopCoroutine(panelAnim); panelAnim = null; }
        if (photoAnim != null) { StopCoroutine(photoAnim); photoAnim = null; }
        SetPanel(0f, 1f, 1f);
        if (popupPanel) popupPanel.SetActive(false);
        if (audioSource) audioSource.Stop();
        narratorPaused = false;
        narrationTimer = 0f;
        currentPhotos.Clear();
    }
}
