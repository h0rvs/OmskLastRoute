using UnityEngine;

public class LaneMarker : MonoBehaviour
{
    public float speed = 5f;
    public float resetY = 7f;
    public float startY = -7f;

    void Update()
    {
        float s = GameManager.Instance != null ? GameManager.Instance.RoadSpeed : speed;
        transform.Translate(Vector3.down * s * Time.deltaTime, Space.World);

        if (transform.position.y < startY)
        {
            Vector3 pos = transform.position;
            pos.y = resetY;
            transform.position = pos;
        }
    }
}