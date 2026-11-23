using UnityEngine;

public class BattingGameBall : MonoBehaviour
{
    [Header("Pitch Curve")]
    public float curveHeight;
    [Min(0f)] public float missedPitchTravelTime;

    [Header("Ring Settings")]
    public Material ringMaterial;
    [Min(0f)] public float targetRadius;
    [Min(0f)] public float startingRadius;
    [Min(0f)] public float targetRingWidth;
    [Min(0f)] public float closingRingWidth;
    [Min(3)] public int ringSegments;
    public float ringDepthOffset;
    public int ringSortingOrder;

    [Header("Hit Movement")]
    [Min(0f)] public float gravity;
    [Min(0f)] public float groundRollSpeed;

    public float TravelTime => Time.time - launchTime;
    public float Duration { get; private set; }

    private enum BallState
    {
        Incoming,
        Missed,
        Hit
    }

    private BallState state;
    private BattingGameManager gameManager;

    private Vector3 startPosition;
    private Vector3 targetPosition;
    private Vector3 exitVelocity;
    private Vector3 hitVelocity;

    private float launchTime;
    private float groundY;
    private bool rolling;

    private LineRenderer targetRing;
    private LineRenderer closingRing;
    private Material generatedMaterial;

    // Pitch setup and movement

    public void Initialize(
        BattingGameManager manager, Vector3 destination, float duration)
    {
        gameManager = manager;
        startPosition = transform.position;
        targetPosition = destination;
        Duration = Mathf.Max(duration, Time.deltaTime, Mathf.Epsilon);
        launchTime = Time.time;
        state = BallState.Incoming;

        // Match the speed and direction at the end of the incoming arc.
        exitVelocity =
            (targetPosition - startPosition - Vector3.up * (4f * curveHeight))
            / Duration;

        SetUpRings();
    }

    private void Update()
    {
        if (gameManager == null)
            return;

        if (state == BallState.Hit)
        {
            MoveHitBall(Time.deltaTime);
            return;
        }

        transform.position = GetPitchPosition();

        if (state == BallState.Missed)
        {
            if (TravelTime >= Duration + missedPitchTravelTime)
                Destroy(gameObject);

            return;
        }

        if (closingRing != null)
        {
            float progress = Mathf.Clamp01(TravelTime / Duration);
            DrawRing(closingRing, Mathf.Lerp(startingRadius, targetRadius, progress));
        }

        gameManager.CheckPitchPassed(this);
    }

    // The manager uses the same position calculation when checking a swing.

    public Vector3 GetPitchPosition()
    {
        float elapsed = TravelTime;

        if (elapsed >= Duration)
            return targetPosition + exitVelocity * (elapsed - Duration);

        float progress = Mathf.Clamp01(elapsed / Duration);
        Vector3 position = Vector3.Lerp(startPosition, targetPosition, progress);
        position.y += 4f * curveHeight * progress * (1f - progress);

        return position;
    }

    // Contact, missed pitches, and ground rolling

    public void Hit(float horizontalSpeed, float liftSpeed, float fieldGroundY)
    {
        if (state != BallState.Incoming)
            return;

        transform.position = GetPitchPosition();
        state = BallState.Hit;
        groundY = fieldGroundY;
        rolling = false;

        float direction = targetPosition.x >= startPosition.x ? -1f : 1f;
        hitVelocity = new Vector3(direction * horizontalSpeed, liftSpeed, 0f);

        HideRings();
    }

    public void Miss()
    {
        if (state != BallState.Incoming)
            return;

        state = BallState.Missed;
        HideRings();
    }

    private void MoveHitBall(float deltaTime)
    {
        Vector3 position = transform.position + hitVelocity * deltaTime;

        if (!rolling)
        {
            position.y -= gravity * deltaTime * deltaTime / 2f;
            hitVelocity.y -= gravity * deltaTime;

            if (position.y <= groundY && hitVelocity.y <= 0f)
            {
                position.y = groundY;
                hitVelocity.x = Mathf.Sign(hitVelocity.x) * groundRollSpeed;
                hitVelocity.y = 0f;
                rolling = true;
            }
        }

        transform.position = position;
    }

    // Rings are drawn in local space so they follow the ball.

    private void SetUpRings()
    {
        Material material = ringMaterial;

        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            if (shader == null)
            {
                Debug.LogWarning("Assign Ring Material on the ball prefab.", this);
                return;
            }

            generatedMaterial = new Material(shader);
            material = generatedMaterial;
        }

        targetRing = CreateRing("Target Ring", material, targetRingWidth);
        closingRing = CreateRing("Closing Ring", material, closingRingWidth);

        DrawRing(targetRing, targetRadius);
        DrawRing(closingRing, startingRadius);
    }

    private LineRenderer CreateRing(string objectName, Material material, float width)
    {
        GameObject ringObject = new GameObject(objectName);
        ringObject.transform.SetParent(transform, false);
        ringObject.transform.localPosition = Vector3.forward * ringDepthOffset;

        LineRenderer ring = ringObject.AddComponent<LineRenderer>();
        ring.sharedMaterial = material;
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = Mathf.Max(3, ringSegments);
        ring.widthMultiplier = width;
        ring.sortingOrder = ringSortingOrder;

        return ring;
    }

    private static void DrawRing(LineRenderer ring, float radius)
    {
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = 2f * Mathf.PI * i / ring.positionCount;
            ring.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius,
                0f));
        }
    }

    private void HideRings()
    {
        if (targetRing != null)
            targetRing.enabled = false;

        if (closingRing != null)
            closingRing.enabled = false;
    }

    private void OnDestroy()
    {
        if (generatedMaterial != null)
            Destroy(generatedMaterial);
    }
}