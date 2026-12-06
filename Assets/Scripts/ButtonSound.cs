using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public AudioClip clickSound;
    public AudioClip hoverSound;
    [Range(0f, 1f)] public float volume = 1f;

    Button button;

    void Awake()
    {
        button = GetComponent<Button>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button.interactable) Play(hoverSound);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (button.interactable) Play(clickSound);
    }

    void Play(AudioClip clip)
    {
        if (clip == null) return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayUi(clip, volume);
        else
            AudioSource.PlayClipAtPoint(clip,
                Camera.main != null ? Camera.main.transform.position : Vector3.zero, volume);
    }
}
