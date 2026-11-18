using UnityEngine;
using UnityEngine.SceneManagement;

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

    [Header("Thrower Animation")]
    public SpriteRenderer throwerRenderer;
    public Sprite idleImage;
    public Sprite throwFrame1;
    public Sprite throwFrame2;
    public Sprite throwFrame3;
    public float frameDuration = 0.15f;

    private float spawnTimer;
    private float animationTimer;
    private bool throwing;
    private int currentFrame;

    void Start()
    {
        ShowFrame(idleImage);
    }

    void Update()
    {
        if (gameManager == null || !gameManager.IsPlaying)
            return;

        if (ballPrefab == null || player == null || player.catchPoint == null)
            return;

        // Finish the throwing animation before preparing another ball.
        if (throwing)
        {
            UpdateThrowAnimation();
            return;
        }

        float secondsBetweenBalls = 1f / Mathf.Max(spawnSpeed, 0.01f);

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= secondsBetweenBalls)
        {
            spawnTimer = 0f;
            animationTimer = 0f;
            currentFrame = 0;
            throwing = true;

            ShowFrame(throwFrame1);
        }

        if (gameManager == null || !gameManager.CanSpawn)
            return;
    }

    // Show all three frames, then release the ball.
    private void UpdateThrowAnimation()
    {
        animationTimer += Time.deltaTime;

        float duration = Mathf.Max(frameDuration, 0.01f);

        while (throwing && animationTimer >= duration)
        {
            animationTimer -= duration;
            currentFrame++;

            if (currentFrame == 1)
            {
                ShowFrame(throwFrame2);
            }
            else if (currentFrame == 2)
            {
                ShowFrame(throwFrame3);
            }
            else
            {
                throwing = false;

                SpawnBall();
                ShowFrame(idleImage);
            }
        }
    }

    private void ShowFrame(Sprite image)
    {
        if (throwerRenderer != null && image != null)
            throwerRenderer.sprite = image;
    }

    // Release the ball from the spawner's position.
    void SpawnBall()
    {
        Vector3 start = transform.position;
        start.z = 0f;

        Vector3 destination = new Vector3(Random.Range(-landingRange, landingRange), player.catchPoint.position.y, 0f);
        CatchGameBall ball = Instantiate(ballPrefab, start, Quaternion.identity);

        SceneManager.MoveGameObjectToScene(ball.gameObject, gameObject.scene);

        ball.Initialize(player, destination);
        gameManager.RecordThrow();
    }

    // Clear the balls and reset the throwing animation.
    public void ResetSpawner()
    {
        spawnTimer = 0f;
        animationTimer = 0f;
        currentFrame = 0;
        throwing = false;

        ShowFrame(idleImage);

        CatchGameBall[] balls = GetComponentsInChildren<CatchGameBall>(true);

        foreach (CatchGameBall ball in balls)
        {
            ball.gameObject.SetActive(false);
            Destroy(ball.gameObject);
        }
    }
}