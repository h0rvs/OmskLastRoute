using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("Префабы")]
    public FallingObject[] obstaclePrefabs;
    public FallingObject stopPrefab;

    [Header("Позиции")]
    public float[] laneX = { -2f, 0f, 2f };
    public float[] stopX = { 2.5f };
    public float spawnY = 7f;

    [Header("Частота (в единицах расстояния)")]
    public float obstacleEvery = 9f;
    public float stopEvery = 25f;
    public float firstStopAfter = 12f;
    public float quietGapAfterStop = 6f;
    public float noSpawnLastUnits = 20f;

    float obstacleAcc;
    float stopAcc;

    void Start()
    {
        stopAcc = stopEvery - firstStopAfter;
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        if (gm.Distance > gm.routeLength - noSpawnLastUnits) return;

        float d = gm.RoadSpeed * Time.deltaTime;
        obstacleAcc += d;
        stopAcc += d;

        if (obstacleAcc >= obstacleEvery)
        {
            SpawnObstacle();
            obstacleAcc = 0f;
        }

        if (stopAcc >= stopEvery)
        {
            SpawnStop();
            stopAcc = 0f;
            obstacleAcc = -quietGapAfterStop;
        }
    }

    void SpawnObstacle()
    {
        if (obstaclePrefabs.Length == 0 || laneX.Length == 0) return;
        var prefab = obstaclePrefabs[Random.Range(0, obstaclePrefabs.Length)];
        float x = laneX[Random.Range(0, laneX.Length)];
        Instantiate(prefab, new Vector3(x, spawnY, 0f), Quaternion.identity);
    }

    void SpawnStop()
    {
        if (stopPrefab == null || stopX.Length == 0) return;
        float x = stopX[Random.Range(0, stopX.Length)];
        Instantiate(stopPrefab, new Vector3(x, spawnY, 0f), Quaternion.identity);
    }
}
