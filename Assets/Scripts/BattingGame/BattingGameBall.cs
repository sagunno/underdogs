using UnityEngine;

public class BattingGameBall : MonoBehaviour
{
    [Header("Pitch Curve")]
    public float curveHeight = 0.5f;

    [Header("Ring Settings")]
    public Material ringMaterial;
    public float targetRadius = 0.3f;
    public float startingRadius = 1.2f;

    [Header("Hit Movement")]
    public float minimumHitSpeed = 7f;
    public float maximumHitSpeed = 15f;
    public float gravity = 12f;

    public float TravelTime => Time.time - launchTime;
    public float Duration { get; private set; }

    private enum BallState
    {
        Incoming,
        Hit,
        Miss
    }

    private BallState state;
    private BattingGameManager gameManager;

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private Vector3 velocity;

    private float launchTime;
    private LineRenderer targetRing;
    private LineRenderer closingRing;
    private Material generatedMaterial;

    // Prepare the flight and create rings attached to the ball.
    public void Initialize(BattingGameManager manager, Vector3 destination, float duration)
    {
        gameManager = manager;
        startPosition = transform.position;
        targetPosition = destination;

        Duration = Mathf.Max(duration, 0.1f);
        launchTime = Time.time;
        state = BallState.Incoming;

        if (ringMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
            {
                Debug.LogError("Assign Ring Material on the ball prefab.", this);
                return;
            }

            generatedMaterial = new Material(shader);
            ringMaterial = generatedMaterial;
        }

        targetRing = CreateRing("Target Ring", 0.025f);
        closingRing = CreateRing("Closing Ring", 0.045f);

        UpdateRings(0f);
    }

    // Move the ball along a shallow arc.
    void Update()
    {
        if (gameManager == null)
            return;

        if (state == BallState.Hit)
        {
            velocity += Vector3.down * gravity * Time.deltaTime;
            transform.position += velocity * Time.deltaTime;
            return;
        }

        if (state == BallState.Miss)
        {
            transform.position += new Vector3(4f, -3f, 0f) * Time.deltaTime;
            return;
        }

        float progress = Mathf.Clamp01(TravelTime / Duration);

        Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);
        position.y += 4f * curveHeight * progress * (1f - progress);

        transform.position = position;

        UpdateRings(progress);

        if (TravelTime > Duration + Mathf.Max(gameManager.goodWindow, 0f))
            gameManager.Miss();
    }

    // Send the ball back in the opposite direction.
    public void Hit(float charge)
    {
        state = BallState.Hit;

        float power = Mathf.Lerp(minimumHitSpeed, maximumHitSpeed, Mathf.Clamp01(charge));
        float direction = targetPosition.x >= startPosition.x ? -1f : 1f;

        velocity = new Vector3(direction * power, power * 0.7f, 0f);

        HideRings();
    }

    public void Miss()
    {
        state = BallState.Miss;
        HideRings();
    }

    // Both rings follow the ball. The larger one shrinks.
    private void UpdateRings(float progress)
    {
        if (targetRing == null || closingRing == null)
            return;

        DrawRing(targetRing, targetRadius);
        DrawRing(closingRing, Mathf.Lerp(startingRadius, targetRadius, progress));
    }

    private void HideRings()
    {
        if (targetRing != null)
            targetRing.gameObject.SetActive(false);

        if (closingRing != null)
            closingRing.gameObject.SetActive(false);
    }

    private LineRenderer CreateRing(string objectName, float width)
    {
        GameObject ringObject = new GameObject(objectName);
        ringObject.transform.SetParent(transform, false);

        LineRenderer ring = ringObject.AddComponent<LineRenderer>();

        ring.sharedMaterial = ringMaterial;
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = 64;
        ring.widthMultiplier = width;
        ring.sortingOrder = 10;

        return ring;
    }

    private void DrawRing(LineRenderer ring, float radius)
    {
        Vector3 center = transform.position + Vector3.back * 0.1f;

        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / ring.positionCount;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;

            ring.SetPosition(i, center + offset);
        }
    }

    void OnDestroy()
    {
        if (generatedMaterial != null)
            Destroy(generatedMaterial);
    }
}