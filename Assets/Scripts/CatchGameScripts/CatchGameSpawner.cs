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
    public Sprite[] idleFrames;
    public float idleFrameTime = 0.2f;
    public Sprite throwFrame1;
    public Sprite throwFrame2;
    public Sprite throwFrame3;
    public float frameDuration = 0.15f;

    private float spawnTimer;
    private float animationTimer;
    private float idleTimer;
    private bool throwing;
    private int currentFrame;

    void Start()
    {
        ShowIdle();
    }

    void Update()
    {
        if (!throwing)
            AnimateIdle();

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
                idleTimer = 0f;

                SpawnBall();
                ShowIdle();
            }
        }
    }

    // Loop the idle frames while waiting between throws.
    private void AnimateIdle()
    {
        if (idleFrames == null || idleFrames.Length == 0)
            return;

        idleTimer += Time.deltaTime;

        int index = Mathf.FloorToInt(idleTimer / Mathf.Max(idleFrameTime, 0.01f)) % idleFrames.Length;
        ShowFrame(idleFrames[index]);
    }

    private void ShowIdle()
    {
        bool hasFrames = idleFrames != null && idleFrames.Length > 0;
        ShowFrame(hasFrames ? idleFrames[0] : idleImage);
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
        idleTimer = 0f;
        currentFrame = 0;
        throwing = false;

        ShowIdle();

        CatchGameBall[] balls = GetComponentsInChildren<CatchGameBall>(true);

        foreach (CatchGameBall ball in balls)
        {
            ball.gameObject.SetActive(false);
            Destroy(ball.gameObject);
        }
    }
}