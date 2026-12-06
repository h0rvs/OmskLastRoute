using System.Collections;
using UnityEngine;

[System.Serializable]
public class Reaction
{
    public AudioClip clip;
    public string text;
}

public class PassengerReactions : MonoBehaviour
{
    public static PassengerReactions Instance { get; private set; }

    [Header("Реплики (случайная при каждом ударе)")]
    public Reaction[] reactions;

    [Header("Настройки")]
    [Range(0f, 1f)] public float volume = 1f;
    [Range(0f, 1f)] public float chance = 1f;
    public float cooldown = 2f;
    public float narratorResumeDelay = 0.25f;

    public bool IsSpeaking { get; private set; }

    AudioSource src;
    float nextAllowed;
    int lastIndex = -1;

    void Awake()
    {
        Instance = this;
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
    }

    public void OnBump()
    {
        if (reactions == null || reactions.Length == 0) return;
        if (IsSpeaking || Time.unscaledTime < nextAllowed) return;
        if (Random.value > chance) return;

        int i = Random.Range(0, reactions.Length);
        if (reactions.Length > 1 && i == lastIndex) i = (i + 1) % reactions.Length;
        lastIndex = i;

        StartCoroutine(SpeakRoutine(reactions[i]));
    }

    IEnumerator SpeakRoutine(Reaction r)
    {
        IsSpeaking = true;

        if (LandmarkManager.Instance != null) LandmarkManager.Instance.PauseNarration();

        if (r.clip != null) src.PlayOneShot(r.clip, volume);
        if (!string.IsNullOrEmpty(r.text) && GameManager.Instance != null)
            GameManager.Instance.Toast(r.text);

        float duration = r.clip != null ? r.clip.length : 1.5f;
        yield return new WaitForSecondsRealtime(duration + narratorResumeDelay);

        if (LandmarkManager.Instance != null) LandmarkManager.Instance.ResumeNarration();

        IsSpeaking = false;
        nextAllowed = Time.unscaledTime + cooldown;
    }
}
