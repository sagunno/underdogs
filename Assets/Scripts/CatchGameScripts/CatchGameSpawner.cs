using UnityEngine;

public class CatchGameSpawner : MonoBehaviour
{
    public CatchGameBall ballPrefab;
    public CatchGamePlayer player;

    public float spawnSpeed;

    public float landingRange;

    private float spawnTimer;

    void Update()
    {
        if (ballPrefab == null || player == null || player.catchPoint == null)
        {
            return;
        }

        float secondsBetweenBalls = 1f / Mathf.Max(spawnSpeed, 0.01f);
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

        Vector3 destination = new Vector3(Random.Range(-landingRange, landingRange), player.catchPoint.position.y, 0f);
        CatchGameBall ball = Instantiate(ballPrefab,start,Quaternion.identity);

        ball.Initialize(player, destination);
    }
}
