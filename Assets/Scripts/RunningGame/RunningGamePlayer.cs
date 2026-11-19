using UnityEngine;

public class RunningGamePlayer : MonoBehaviour
{
    [Header("Movement")]
    public float startingSpeed = 3f;
    public float maxSpeed = 9f;
    public float acceleration = 12f;
    public int correctPressesToMax = 3;

    [Range(0f, 1f)]
    public float speedKeptOnMistake = 0.75f;

    [Header("Animation")]
    public SpriteRenderer playerRenderer;
    public Sprite idleSprite;
    public Sprite runSprite1;
    public Sprite runSprite2;
    public float distancePerFrame = 0.4f;

    public float CurrentSpeed { get; private set; }
    public bool IsAtMaxSpeed => CurrentSpeed >= Mathf.Max(0f, maxSpeed) - 0.05f;

    private float targetSpeed;
    private float animationDistance;

    private void Awake()
    {
        if (playerRenderer == null)
            playerRenderer = GetComponentInChildren<SpriteRenderer>();

        StopRunning();
    }
    public void StartRunning()
    {
        CurrentSpeed = Mathf.Clamp(startingSpeed, 0f, Mathf.Max(0f, maxSpeed));
        targetSpeed = CurrentSpeed;
        animationDistance = 0f;
    }

    // Three correct presses build from starting speed to maximum
    public void CorrectPress()
    {
        float limit = Mathf.Max(0f, maxSpeed);
        float baseSpeed = Mathf.Clamp(startingSpeed, 0f, limit);
        float speedGain = (limit - baseSpeed) / Mathf.Max(1, correctPressesToMax);

        targetSpeed = Mathf.Min(targetSpeed + speedGain, limit);
    }

    // Smoothly build toward the target speed
    public void MovePlayer(float finishX)
    {
        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, Mathf.Max(0f, acceleration) * Time.deltaTime);

        Vector3 position = transform.position;
        float previousX = position.x;

        position.x = Mathf.Min(position.x + CurrentSpeed * Time.deltaTime, finishX);
        transform.position = position;

        UpdateAnimation(Mathf.Abs(position.x - previousX));
    }

    // Mistakes remove some momentum
    // Lose less momentum at low speed and more at high speed
    public void LoseMomentum()
    {
        float speedRatio = Mathf.Clamp01(CurrentSpeed / Mathf.Max(0.01f, maxSpeed));
        float lossPercentage = Mathf.Lerp(0.05f, 0.35f, speedRatio);
        float multiplier = 1f - lossPercentage;

        CurrentSpeed *= multiplier;
        targetSpeed *= multiplier;
    }

    public void StopRunning()
    {
        CurrentSpeed = 0f;
        targetSpeed = 0f;
        animationDistance = 0f;

        ShowIdle();
    }

    // Swap sprites faster as movement gets faster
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