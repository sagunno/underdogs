using UnityEngine;

public class CatchGameBall : MonoBehaviour
{
    public float approachDuration;
    public float incomingArcHeight;
    public float farSize;
    public float nearSize;

    public float missSpeed;

    private CatchGamePlayer player;
    private CatchGameManager gameManager;

    private Vector3 incomingStart;
    private Vector3 incomingEnd;

    private float travelTimer;
    private bool missed;
    private bool caught;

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
        transform.localScale = new Vector3(size, size, 1f);
    }
}