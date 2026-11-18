using UnityEngine;

public class CatchGamePlayer : MonoBehaviour
{
    public CatchGameManager gameManager;

    [Header("Movement")]
    public float maxSpeed;
    public float acceleration;
    public float braking;
    public float friction;
    public float moveLimit;

    [Header("Catching")]
    public Transform catchPoint;
    public float catchRadius = 1f;

    [Header("Player Images")]
    public SpriteRenderer playerRenderer;
    public Sprite moveImage1;
    public Sprite moveImage2;
    public Sprite catchImage;
    public Sprite missImage;

    [Header("Animation Settings")]
    public bool artworkFacesRight = true;
    public float distancePerFrame = 0.3f;
    public float reactionDuration = 0.4f;

    private float currentSpeed;
    private Vector3 startingPosition;

    private float walkDistance;
    private float reactionTimer;
    private Sprite reactionImage;

    void Awake()
    {
        startingPosition = transform.position;

        if (playerRenderer == null)
            playerRenderer = GetComponentInChildren<SpriteRenderer>();

        UpdateImage(false);
    }

    // Move with momentum and animate using the actual distance moved.
    void Update()
    {
        if (gameManager == null || !gameManager.IsPlaying)
        {
            currentSpeed = 0f;
            UpdateImage(false);
            return;
        }

        float input = 0f;

        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            input -= 1f;

        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            input += 1f;

        float changeRate = acceleration;

        if (input == 0f)
            changeRate = friction;
        else if (currentSpeed * input < 0f)
            changeRate = braking;

        currentSpeed = Mathf.MoveTowards(currentSpeed, input * maxSpeed, changeRate * Time.deltaTime);

        float previousX = transform.position.x;

        Vector3 position = transform.position;
        position.x += currentSpeed * Time.deltaTime;
        position.x = Mathf.Clamp(position.x, -moveLimit, moveLimit);

        if ((position.x >= moveLimit && currentSpeed > 0f) || (position.x <= -moveLimit && currentSpeed < 0f))
            currentSpeed = 0f;

        transform.position = position;

        float movement = position.x - previousX;
        bool moving = Mathf.Abs(movement) > 0.00001f;

        if (moving)
        {
            walkDistance = Mathf.Repeat(walkDistance + Mathf.Abs(movement), Mathf.Max(distancePerFrame, 0.01f) * 2f);

            // Flip the artwork without moving the catch point.
            if (playerRenderer != null)
            {
                bool movingRight = movement > 0f;
                playerRenderer.flipX = movingRight != artworkFacesRight;
            }
        }
        else
        {
            walkDistance = 0f;
        }

        reactionTimer = Mathf.Max(0f, reactionTimer - Time.deltaTime);

        UpdateImage(moving);
    }

    // Catch and miss images temporarily override the movement images.
    private void UpdateImage(bool moving)
    {
        if (playerRenderer == null)
            return;

        if (reactionTimer > 0f && reactionImage != null)
        {
            playerRenderer.sprite = reactionImage;
            return;
        }

        Sprite image = moveImage1;

        if (moving && walkDistance >= Mathf.Max(distancePerFrame, 0.01f))
            image = moveImage2;

        if (image != null)
            playerRenderer.sprite = image;
    }

    public void ShowCatch()
    {
        reactionImage = catchImage;
        reactionTimer = reactionDuration;

        UpdateImage(false);
    }

    public void ShowMiss()
    {
        reactionImage = missImage;
        reactionTimer = reactionDuration;

        UpdateImage(false);
    }

    // Check whether the ball is close enough to the catch point.
    public bool TryCatch(CatchGameBall ball)
    {
        if (gameManager == null || !gameManager.IsPlaying || catchPoint == null || ball == null)
            return false;

        float distance = Vector2.Distance(catchPoint.position, ball.transform.position);

        return distance <= catchRadius;
    }

    public void ResetPlayer()
    {
        currentSpeed = 0f;
        walkDistance = 0f;
        reactionTimer = 0f;
        reactionImage = null;

        transform.position = startingPosition;

        if (playerRenderer != null)
            playerRenderer.flipX = false;

        UpdateImage(false);
    }

    void OnDisable()
    {
        currentSpeed = 0f;
        reactionTimer = 0f;
        walkDistance = 0f;

        UpdateImage(false);
    }

    void OnDrawGizmosSelected()
    {
        if (catchPoint == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(catchPoint.position, catchRadius);
    }
}