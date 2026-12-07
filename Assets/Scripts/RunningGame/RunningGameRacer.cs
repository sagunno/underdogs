using UnityEngine;

public class RunningGameRacer : MonoBehaviour
{
    [Header("Speed")]
    public float minSpeed = 4f;
    public float maxSpeed = 8f;
    public float changeInterval = 1f;
    public float acceleration = 5f;
    public float startDelay = 2f;

    [Header("Stay Behind (leave empty for Blitz)")]
    public Transform stayBehind;
    public float gapBehind = 1f;

    [Header("Animation")]
    public SpriteRenderer racerRenderer;
    public Sprite idleSprite;
    public Sprite runSprite1;
    public Sprite runSprite2;
    public float distancePerFrame = 0.4f;

    private float currentSpeed;
    private float targetSpeed;
    private float raceTimer;
    private float changeTimer;
    private float animationDistance;

    private void Awake()
    {
        if (racerRenderer == null)
            racerRenderer = GetComponentInChildren<SpriteRenderer>();

        StopRacing();
    }

    // Run forward at a speed that keeps changing, never passing the racer to stay behind
    public void Race()
    {
        raceTimer += Time.deltaTime;

        if (raceTimer < startDelay)
            return;

        changeTimer -= Time.deltaTime;

        if (changeTimer <= 0f)
        {
            targetSpeed = Random.Range(Mathf.Max(0f, minSpeed), Mathf.Max(minSpeed, maxSpeed));
            changeTimer = Mathf.Max(0.01f, changeInterval);
        }

        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, Mathf.Max(0f, acceleration) * Time.deltaTime);

        Vector3 position = transform.position;
        float previousX = position.x;

        position.x += currentSpeed * Time.deltaTime;

        if (stayBehind != null)
            position.x = Mathf.Min(position.x, Mathf.Max(previousX, stayBehind.position.x - gapBehind));

        transform.position = position;

        UpdateAnimation(Mathf.Abs(position.x - previousX));
    }

    private void UpdateAnimation(float distanceMoved)
    {
        if (racerRenderer == null || distanceMoved <= 0f)
            return;

        float frameDistance = Mathf.Max(0.01f, distancePerFrame);
        animationDistance = Mathf.Repeat(animationDistance + distanceMoved, frameDistance * 2f);

        Sprite sprite = animationDistance < frameDistance ? runSprite1 : runSprite2;

        if (sprite != null)
            racerRenderer.sprite = sprite;
    }

    public void StopRacing()
    {
        currentSpeed = 0f;
        targetSpeed = 0f;
        raceTimer = 0f;
        changeTimer = 0f;

        if (racerRenderer == null)
            return;

        Sprite sprite = idleSprite != null ? idleSprite : runSprite1;

        if (sprite != null)
            racerRenderer.sprite = sprite;
    }
}
