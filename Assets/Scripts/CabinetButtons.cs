using UnityEngine;
using UnityEngine.UI;

public class CabinetButtons : MonoBehaviour
{
    [System.Serializable]
    public class KeyButton
    {
        public string name;
        public KeyCode[] keys;
        public Image image;
        public Sprite released;
        public Sprite pressed;
        public AudioClip clickSound;

        [HideInInspector] public bool wasDown;
        [HideInInspector] public Vector2 basePos;
    }

    public KeyButton[] buttons;

    [Tooltip("Если нет спрайта 'нажата' — кнопка просто опускается на столько пикселей")]
    public Vector2 pressedOffset = new Vector2(0f, -4f);

    void Awake()
    {
        foreach (var b in buttons)
        {
            if (b.image == null) continue;
            b.basePos = b.image.rectTransform.anchoredPosition;
            if (b.released != null) b.image.sprite = b.released;
        }
    }

    void Update()
    {
        foreach (var b in buttons)
        {
            if (b.image == null) continue;

            bool down = false;
            foreach (var k in b.keys)
                if (Input.GetKey(k)) { down = true; break; }

            if (down == b.wasDown) continue;
            b.wasDown = down;

            if (b.pressed != null && b.released != null)
                b.image.sprite = down ? b.pressed : b.released;

            b.image.rectTransform.anchoredPosition =
                (b.pressed == null && down) ? b.basePos + pressedOffset : b.basePos;

            if (down && b.clickSound != null && AudioManager.Instance != null)
                AudioManager.Instance.PlayUi(b.clickSound, 0.6f);
        }
    }
}
