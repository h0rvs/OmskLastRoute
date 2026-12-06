using UnityEngine;

public enum ObjectKind { Hole, Car, BusStop, Snowdrift }

public class FallingObject : MonoBehaviour
{
    public ObjectKind kind = ObjectKind.Hole;

    [Tooltip("Для машин: с какой скоростью она едет вперёд сама (например 2). Для ямы и остановки оставь 0.")]
    public float ownSpeed = 0f;

    public float killY = -8f;
    public float killTopY = 9f;

    bool used;

    void Update()
    {
        var gm = GameManager.Instance;

        if (gm != null && gm.State == GameState.Crashed) return;

        float roadSpeed = gm != null ? gm.RoadSpeed : 5f;

        float screenSpeed = roadSpeed - ownSpeed;
        transform.Translate(Vector3.down * screenSpeed * Time.deltaTime, Space.World);

        float y = transform.position.y;
        if (y < killY || y > killTopY) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used || !other.CompareTag("Player")) return;

        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        switch (kind)
        {
            case ObjectKind.Hole:
                used = true;
                gm.HitHole();
                break;

            case ObjectKind.Car:
                if (gm.IsStopped) return;
                used = true;
                gm.Crash();
                break;

            case ObjectKind.BusStop:
                used = true;
                gm.ArriveAtStop(GetComponent<BusStopVisual>());
                break;

            case ObjectKind.Snowdrift:
                used = true;
                gm.HitSnowdrift();
                break;
        }
    }
}
