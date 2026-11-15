using UnityEngine;

public class CatchGameSpawner : MonoBehaviour
{
    [Header("Game Manager")]
    public CatchGameManager gameManager;

    [Header("References")]
    public CatchGameBall ballPrefab;
    public CatchGamePlayer player;

    [Header("Spawning")]
    public float spawnSpeed;
    public float landingRange;

    private float spawnTimer;

    void Update()
    {
        if (gameManager == null || !gameManager.IsPlaying)
        {
            return;
        }

        if (ballPrefab == null ||
            player == null ||
            player.catchPoint == null)
        {
            return;
        }

        float secondsBetweenBalls =
            1f / Mathf.Max(spawnSpeed, 0.01f);

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= secondsBetweenBalls)
        {
            spawnTimer -= secondsBetweenBalls;
            SpawnBall();
        }
    }

    void SpawnBall()
    {
        Vector3 start = transform.position;
        start.z = 0f;

        Vector3 destination = new Vector3(
            Random.Range(-landingRange, landingRange),
            player.catchPoint.position.y,
            0f
        );

        CatchGameBall ball = Instantiate(
            ballPrefab,
            start,
            Quaternion.identity,
            transform
        );

        ball.Initialize(player, destination);
    }

    public void ResetSpawner()
    {
        spawnTimer = 0f;

        // Find and clear balls belonging to this spawner.
        CatchGameBall[] balls =
            GetComponentsInChildren<CatchGameBall>(true);

        foreach (CatchGameBall ball in balls)
        {
            ball.gameObject.SetActive(false);
            Destroy(ball.gameObject);
        }
    }
}