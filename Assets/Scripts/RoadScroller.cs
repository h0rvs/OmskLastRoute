using UnityEngine;

public class RoadScroller : MonoBehaviour
{
    [Header("Тайл")]
    public Sprite tileSprite;
    public float tileScale = 1f;
    public int copies = 3;
    public float overlap = 0.02f;
    public int sortingOrder = -10;

    SpriteRenderer[] tiles;
    float step;

    void Awake()
    {
        if (tileSprite == null) { Debug.LogError("RoadScroller: не назначен Tile Sprite"); enabled = false; return; }

        step = tileSprite.bounds.size.y * tileScale - overlap;
        tiles = new SpriteRenderer[copies];

        for (int i = 0; i < copies; i++)
        {
            var go = new GameObject("RoadTile" + i);
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * tileScale;
            go.transform.localPosition = new Vector3(0f, (i - copies / 2) * step, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = tileSprite;
            sr.sortingOrder = sortingOrder;
            tiles[i] = sr;
        }
    }

    void Update()
    {
        float speed = GameManager.Instance != null ? GameManager.Instance.RoadSpeed : 3f;
        float limit = -step * copies * 0.5f;

        foreach (var t in tiles)
        {
            Vector3 p = t.transform.localPosition;
            p.y -= speed * Time.deltaTime;
            if (p.y < limit) p.y += step * copies;
            t.transform.localPosition = p;
        }
    }

    public void SetTint(Color c)
    {
        if (tiles == null) return;
        foreach (var t in tiles) t.color = c;
    }

    public void SetSprite(Sprite s)
    {
        if (tiles == null || s == null) return;
        foreach (var t in tiles) t.sprite = s;
    }
}
