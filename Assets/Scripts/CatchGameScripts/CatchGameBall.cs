using UnityEngine;

public class CatchGameBall : MonoBehaviour
{
    public float approachDuration;
    public float incomingArcHeight;
    public float farSize;
    public float nearSize;

    public float missSpeed;
        
    private CatchGamePlayer player;
    private Vector3 incomingStart;
    private Vector3 incomingEnd;
    private float travelTimer;
    private bool missed;

    public void Initialize(
        CatchGamePlayer catchingPlayer,
        Vector3 destination)
    {
        player = catchingPlayer;
        incomingStart = transform.position;
        incomingEnd = destination;

        SetSize(farSize);
    }

    void Update()
    {
        if (player == null)
        {
            return;
        }

        if (missed)
        {
            transform.position += Vector3.down * missSpeed * Time.deltaTime;

            if (transform.position.y < -6f)
            {
                Destroy(gameObject);
            }

            return;
        }

        travelTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(travelTimer / Mathf.Max(approachDuration, 0.01f));

        Vector3 position = Vector3.Lerp(incomingStart, incomingEnd, progress);
        position.y += Mathf.Sin(progress * Mathf.PI) * incomingArcHeight;
        transform.position = position;

        SetSize(Mathf.Lerp(farSize, nearSize, progress));

        if (progress >= 0.9f && player.TryCatch(this))
        {
            Destroy(gameObject);
            return;
        }

        if (progress >= 1f)
        {
            missed = true;
        }
    }

    void SetSize(float size)
    {
        transform.localScale = new Vector3(size, size, 1f);
    }
}