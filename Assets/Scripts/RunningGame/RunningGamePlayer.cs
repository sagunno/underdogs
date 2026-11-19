using UnityEngine;

public class RunningGamePlayer : MonoBehaviour
{
    [Header("Movement")]
    public float speedPerCorrect = 1.5f;
    public float maxSpeed = 9f;
    public float acceleration = 12f;

    [Header("Animation")]
    public SpriteRenderer playerRenderer;
    public Sprite idleSprite;
    public Sprite runSprite1;
    public Sprite runSprite2;
    public float distancePerFrame = 0.4f;

    public float CurrentSpeed { get; private set; }

    private float targetSpeed;
    private float animationDistance;

    private void Awake()
    {
        if (playerRenderer == null)
            playerRenderer = GetComponentInChildren<SpriteRenderer>();

        StopRunning();
    }

    // Correct presses increase the target speed.
    public void CorrectPress()
    {
        targetSpeed = Mathf.Min(targetSpeed + Mathf.Max(0f, speedPerCorrect), Mathf.Max(0f, maxSpeed));
    }

    // The manager calls this while the game is running.
    public void MovePlayer(float finishX)
    {
        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, Mathf.Max(0f, acceleration) * Time.deltaTime);

        Vector3 position = transform.position;
        float previousX = position.x;

        position.x = Mathf.Min(position.x + CurrentSpeed * Time.deltaTime, finishX);
        transform.position = position;

        UpdateAnimation(Mathf.Abs(position.x - previousX));
    }

    // A mistake removes all momentum.
    public void StopRunning()
    {
        CurrentSpeed = 0f;
        targetSpeed = 0f;
        animationDistance = 0f;

        ShowIdle();
    }

    // Movement distance controls how quickly sprites swap.
    private void UpdateAnimation(float distanceMoved)
    {
        if (playerRenderer == null)
            return;

        if (distanceMoved <= 0f)
        {
            ShowIdle();
            return;
        }

        float frameDistance = Mathf.Max(0.01f, distancePerFrame);
        animationDistance = Mathf.Repeat(animationDistance + distanceMoved, frameDistance * 2f);

        Sprite sprite = animationDistance < frameDistance ? runSprite1 : runSprite2;

        if (sprite != null)
            playerRenderer.sprite = sprite;
    }

    private void ShowIdle()
    {
        if (playerRenderer == null)
            return;

        Sprite sprite = idleSprite != null ? idleSprite : runSprite1;

        if (sprite != null)
            playerRenderer.sprite = sprite;
    }

    private void OnDisable()
    {
        StopRunning();
    }
}