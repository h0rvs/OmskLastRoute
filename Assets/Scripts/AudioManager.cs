using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Мотор")]
    public AudioClip engineStart;
    public AudioClip engineLoop;
    [Range(0f, 1f)] public float engineVolume = 0.6f;
    public float idlePitch = 0.75f;
    public float maxPitch = 1.5f;
    public float loopStartOverlap = 0.5f;
    public float engineFadeTime = 0.5f;

    [Header("Музыка (8-бит)")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    public bool musicInMenu = true;
    [Range(0f, 1f)] public float duckedVolume = 0.2f;
    [Range(0f, 1f)] public float endVolumeFactor = 0.6f;

    [Header("Перезапуск")]
    [Tooltip("Музыка не прерывается при нажатии 'Ещё раз'")]
    public bool persistAcrossRestart = true;

    AudioSource engineSrc, musicSrc, sfxSrc;
    GameState prevState = GameState.Menu;
    bool engineOn;
    float engineLoopAt;
    float engineVol;

    void Awake()
    {
        if (persistAcrossRestart)
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            DontDestroyOnLoad(gameObject);
        }
        Instance = this;

        engineSrc = MakeSource(true);
        engineSrc.clip = engineLoop;
        engineSrc.volume = 0f;

        musicSrc = MakeSource(true);
        musicSrc.clip = music;
        musicSrc.volume = 0f;

        sfxSrc = MakeSource(false);
    }

    public void PlayUi(AudioClip clip, float volume = 1f)
    {
        if (clip != null && sfxSrc != null) sfxSrc.PlayOneShot(clip, volume);
    }

    AudioSource MakeSource(bool loop)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f;
        return s;
    }

    void Update()
    {
        if (Instance != this) return;
        float udt = Time.unscaledDeltaTime;
        var gm = GameManager.Instance;
        GameState st = gm != null ? gm.State : GameState.Menu;

        if (st != prevState)
        {
            OnStateChanged(prevState, st);
            prevState = st;
        }

        UpdateEngine(gm, udt);
        UpdateMusic(st, udt);
    }

    void OnStateChanged(GameState from, GameState to)
    {
        if (to == GameState.Playing)
        {
            engineOn = true;
            if (engineStart != null)
            {
                sfxSrc.PlayOneShot(engineStart, engineVolume);
                engineLoopAt = Time.unscaledTime + Mathf.Max(0f, engineStart.length - loopStartOverlap);
            }
            else
            {
                engineLoopAt = Time.unscaledTime;
            }
        }
        else
        {
            engineOn = false;
        }
    }

    void UpdateEngine(GameManager gm, float udt)
    {
        if (engineLoop != null)
        {
            if (engineOn && !engineSrc.isPlaying && Time.unscaledTime >= engineLoopAt)
                engineSrc.Play();

            float target = (engineOn && Time.unscaledTime >= engineLoopAt) ? engineVolume : 0f;
            engineVol = Mathf.MoveTowards(engineVol, target, udt / Mathf.Max(0.01f, engineFadeTime) * engineVolume);
            engineSrc.volume = engineVol;

            if (gm != null)
            {
                float speed01 = Mathf.Clamp01(gm.RoadSpeed / Mathf.Max(0.01f, gm.maxSpeed));
                float targetPitch = Mathf.Lerp(idlePitch, maxPitch, speed01);
                engineSrc.pitch = Mathf.Lerp(engineSrc.pitch, targetPitch, Mathf.Clamp01(6f * udt));
            }

            if (!engineOn && engineVol <= 0f && engineSrc.isPlaying) engineSrc.Stop();
        }
    }

    void UpdateMusic(GameState st, float udt)
    {
        if (music == null) return;

        bool shouldPlay = musicInMenu || st != GameState.Menu;
        if (shouldPlay && !musicSrc.isPlaying) musicSrc.Play();

        float target = shouldPlay ? musicVolume : 0f;
        if (st == GameState.Win || st == GameState.Lose) target *= endVolumeFactor;

        bool someoneTalks =
            (LandmarkManager.Instance != null && LandmarkManager.Instance.IsNarrating) ||
            (PassengerReactions.Instance != null && PassengerReactions.Instance.IsSpeaking);
        if (someoneTalks) target = Mathf.Min(target, duckedVolume);

        musicSrc.volume = Mathf.Lerp(musicSrc.volume, target, Mathf.Clamp01(5f * udt));
    }
}
