using UnityEngine;

public class RunningGameChaser : MonoBehaviour
{
    [Header("Chasing")]
    public float moveSpeed = 3f;
    public float startDelay = 2f;
    public float caughtDistance = 0.5f;

    [Header("Animation")]
    public SpriteRenderer chaserRenderer;
    public Sprite idleSprite;
    public Sprite runSprite1;
    public Sprite runSprite2;
    public float distancePerFrame = 0.7f;

    private float chaseTimer;
    private float animationDistance;

    private void Awake()
    {
        if (chaserRenderer == null)
            chaserRenderer = GetComponentInChildren<SpriteRenderer>();

        StopChasing();
    }
    public void MoveChaser(Transform player)
    {
        if (player == null)
            return;

        chaseTimer += Time.deltaTime;

        if (chaseTimer < startDelay)
            return;

        Vector3 position = transform.position;
        float previousX = position.x;

        position.x = Mathf.MoveTowards(position.x, player.position.x, Mathf.Max(0f, moveSpeed) * Time.deltaTime);
        transform.position = position;

        UpdateAnimation(Mathf.Abs(position.x - previousX));
    }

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
        if (chaserRenderer == null)
            return;

        Sprite sprite = idleSprite != null ? idleSprite : runSprite1;

        if (sprite != null)
            chaserRenderer.sprite = sprite;
    }
}