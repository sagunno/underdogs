using UnityEngine;
using UnityEngine.Serialization;

public class BenjiAcornAI : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite idleSprite; // Ready pose
    [SerializeField] private Sprite hitSprite;  // Swing pose
    [SerializeField] private Sprite missSprite; // Hurt pose

    [Header("Pitch Positions")]
    [FormerlySerializedAs("pitchPoint")]
    [SerializeField] private Transform hitPoint;   // where the acorn flies if Benji swings
    [SerializeField] private Transform missPoint;  // where it flies if it bonks his head
    [SerializeField] private Transform groundPoint;

    [Header("Reaction")]
    [SerializeField, Range(0f, 1f)] private float hitChance;
    [SerializeField, Min(0f)] private float reactionTime;
    [SerializeField, Min(0f)] private float recoveryTime;
    [SerializeField, Min(0f)] private float hurtTime;

    private float swingRemaining;
    private float recoveryRemaining;
    private float hurtRemaining;

    public Vector3 HitPoint => hitPoint.position;
    public Vector3 MissPoint => missPoint.position;
    public Vector3 GroundPoint => groundPoint.position;

    // Let the final swing or hurt pose finish before returning to Yarn.
    public bool IsReacting => swingRemaining > 0f || hurtRemaining > 0f;

    private void Awake()
    {
        UpdatePose();
    }

    private void Update()
    {
        if (PauseMenu.IsOpen || Time.timeScale <= 0f)
            return;

        float dt = Time.deltaTime;

        // Recovery starts once the swing animation is over.
        if (swingRemaining > 0f)
            swingRemaining = Mathf.Max(0f, swingRemaining - dt);
        else
            recoveryRemaining = Mathf.Max(0f, recoveryRemaining - dt);

        hurtRemaining = Mathf.Max(0f, hurtRemaining - dt);
        UpdatePose();
    }

    // The acorn rolls this BEFORE it flies, so it knows which point to aim for.
    public bool RollHit()
    {
        return Random.value < hitChance;
    }

    // The acorn calls this when it reaches its point.
    public void React(bool hit)
    {
        if (hit)
        {
            swingRemaining = reactionTime;
            recoveryRemaining = recoveryTime;
            UpdatePose();
            AudioManager.Instance.PlaySfx("weakhit");
            return;
        }

        // A new bonk refreshes the hurt pose, even if Benji is already hurt.
        hurtRemaining = hurtTime;
        UpdatePose();
        AudioManager.Instance.PlaySfx("womp");
    }

    private void UpdatePose()
    {
        if (hurtRemaining > 0f)
            spriteRenderer.sprite = missSprite;
        else if (swingRemaining > 0f)
            spriteRenderer.sprite = hitSprite;
        else
            spriteRenderer.sprite = idleSprite;
    }
}