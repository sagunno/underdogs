using UnityEngine;

public class CatchGameBall : MonoBehaviour
{
    public float approachDuration;
    public float incomingArcHeight;
    public float farSize;
    public float nearSize;

    public float missSpeed;
    public float spinSpeed = 360f;

    private SpriteRenderer spriteRenderer;
    private CatchGamePlayer player;
    private CatchGameManager gameManager;

    private Vector3 incomingStart;
    private Vector3 incomingEnd;

    private float travelTimer;
    private bool missed;
    private bool caught;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Initialize(
        CatchGamePlayer catchingPlayer,
        Vector3 destination)
    {
        player = catchingPlayer;
        gameManager = player.gameManager;

        incomingStart = transform.position;
        incomingEnd = destination;

        travelTimer = 0f;
        missed = false;
        caught = false;

        SetSize(farSize);

        // Start at a random angle so every ball looks different.
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
    }

    void Update()
    {
        if (player == null ||
            gameManager == null ||
            !gameManager.IsPlaying ||
            caught)
        {
            return;
        }

        // SPIN IN THE AIR BITCH!!!!
        transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        // A missed ball falls away.
        if (missed)
        {
            transform.position +=
                Vector3.down * missSpeed * Time.deltaTime;

            if (transform.position.y < -6f)
            {
                Destroy(gameObject);
            }

            return;
        }

        // Move toward the landing position.
        travelTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(
            travelTimer / Mathf.Max(approachDuration, 0.01f)
        );

        Vector3 position = Vector3.Lerp(
            incomingStart,
            incomingEnd,
            progress
        );

        position.y +=
            Mathf.Sin(progress * Mathf.PI) * incomingArcHeight;

        transform.position = position;

        // Make the ball grow as it approaches.
        SetSize(Mathf.Lerp(farSize, nearSize, progress));

        // Allow catching during the final part of the flight.
        if (progress >= 0.9f && player.TryCatch(this))
        {
            caught = true;

            gameManager.RecordCatch();

            Destroy(gameObject);
            return;
        }

        // Record the miss once, then start falling.
        if (progress >= 1f)
        {
            missed = true;

            gameManager.RecordMiss();
        }
    }

    void SetSize(float size)
    {
        // Divide by the sprite's width so any sprite ends up the same on-screen size.
        float scale = size / spriteRenderer.sprite.bounds.size.x;
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}