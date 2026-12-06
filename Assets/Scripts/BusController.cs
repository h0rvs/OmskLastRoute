
using UnityEngine;

public class BusController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float acceleration = 12f;
    public float deceleration = 15f;

    [Header("Road Limits")]
    public float minX = -3f;
    public float maxX = 3f;

    [Header("Bus Position")]
    public float busY = -3f;

    [Header("Turning")]
    public float maxTiltAngle = 12f;
    public float tiltSpeed = 8f;

    private float horizontalInput;
    private float currentSpeed;
    private float currentTilt;

    void Start()
    {
        transform.position = new Vector3(
            0f,
            busY,
            0f
        );
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        if (gm.IsStopped) horizontalInput = 0f;
        else HandleInput();

        MoveBus();
        TiltBus();
    }

    void HandleInput()
    {
        horizontalInput = 0f;

        if (Input.GetKey(KeyCode.A) ||
            Input.GetKey(KeyCode.LeftArrow))
        {
            horizontalInput = -1f;
        }

        if (Input.GetKey(KeyCode.D) ||
            Input.GetKey(KeyCode.RightArrow))
        {
            horizontalInput = 1f;
        }
    }

    void MoveBus()
    {
        float targetSpeed = horizontalInput * moveSpeed;

        float speedChange = horizontalInput != 0f
            ? acceleration
            : deceleration;

        currentSpeed = Mathf.MoveTowards(
            currentSpeed,
            targetSpeed,
            speedChange * Time.deltaTime
        );

        Vector3 position = transform.position;

        position.x += currentSpeed * Time.deltaTime;

        position.x = Mathf.Clamp(
            position.x,
            minX,
            maxX
        );

        position.y = busY;

        transform.position = position;
    }

    void TiltBus()
    {
        float targetTilt = -currentSpeed / moveSpeed * maxTiltAngle;

        currentTilt = Mathf.Lerp(
            currentTilt,
            targetTilt,
            tiltSpeed * Time.deltaTime
        );

        transform.rotation = Quaternion.Euler(
            0f,
            0f,
            currentTilt
        );
    }
}
