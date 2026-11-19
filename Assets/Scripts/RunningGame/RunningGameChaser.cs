using UnityEngine;

public class RunningGameChaser : MonoBehaviour
{
    [Header("Chasing")]
    public float moveSpeed = 4f;
    public float speedWhenPlayerIsMax = 8f;
    public float acceleration = 5f;
    public float startDelay = 2f;
    public float caughtDistance = 0.6f;

    [Header("Animation")]
    public SpriteRenderer chaserRenderer;
    public Sprite idleSprite;
    public Sprite runSprite1;
    public Sprite runSprite2;
    public float distancePerFrame = 0.4f;

    private float currentSpeed;
    private float chaseTimer;
    private float animationDistance;

    private void Awake()
    {
        if (chaserRenderer == null)
            chaserRenderer = GetComponentInChildren<SpriteRenderer>();

        StopChasing();
    }

    // Speed up when Spot reaches maximum speed
    public void MoveChaser(RunningGamePlayer player)
    {
        if (player == null)
            return;

        chaseTimer += Time.deltaTime;

        if (chaseTimer < startDelay)
            return;

        float targetSpeed = player.IsAtMaxSpeed ? speedWhenPlayerIsMax : moveSpeed;

        currentSpeed = Mathf.MoveTowards(currentSpeed, Mathf.Max(0f, targetSpeed), Mathf.Max(0f, acceleration) * Time.deltaTime);

        Vector3 position = transform.position;
        float previousX = position.x;

        position.x = Mathf.MoveTowards(position.x, player.transform.position.x, currentSpeed * Time.deltaTime);
        transform.position = position;

        UpdateAnimation(Mathf.Abs(position.x - previousX));
    }

    // Check whether the chaser has reached Spot
    public bool HasCaughtPlayer(Transform player)
    {
        if (player == null)
            return false;

        return Vector2.Distance(transform.position, player.position) <= Mathf.Max(0f, caughtDistance);
    }

    private void UpdateAnimation(float distanceMoved)
    {
        if (chaserRenderer == null || distanceMoved <= 0f)
            return;

        float frameDistance = Mathf.Max(0.01f, distancePerFrame);
        animationDistance = Mathf.Repeat(animationDistance + distanceMoved, frameDistance * 2f);

        Sprite sprite = animationDistance < frameDistance ? runSprite1 : runSprite2;

        if (sprite != null)
            chaserRenderer.sprite = sprite;
    }

    public void StopChasing()
    {
        currentSpeed = 0f;

        if (chaserRenderer == null)
            return;

        Sprite sprite = idleSprite != null ? idleSprite : runSprite1;

        if (sprite != null)
            chaserRenderer.sprite = sprite;
    }
}