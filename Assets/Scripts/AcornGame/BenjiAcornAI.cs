using UnityEngine;

public class BenjiAcornAI : MonoBehaviour
{
    [Header("Sprites")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite idleSprite; // Ready pose
    [SerializeField] private Sprite hitSprite;  // Swing pose
    [SerializeField] private Sprite missSprite; // Hurt pose

    [Header("Pitch Positions")]
    [SerializeField] private Transform pitchPoint;
    [SerializeField] private Transform groundPoint;

    [Header("Reaction")]
    [SerializeField, Range(0f, 1f)] private float hitChance;
    [SerializeField, Min(0f)] private float reactionTime;
    [SerializeField, Min(0f)] private float recoveryTime;
    [SerializeField, Min(0f)] private float hurtTime;

    private float swingRemaining;
    private float recoveryRemaining;
    private float hurtRemaining;

    public Vector3 PitchPoint => pitchPoint.position;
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

    // The acorn calls this when it reaches PitchPoint.
    public bool TryHitPitch()
    {
        bool canSwing = swingRemaining <= 0f &&
                        recoveryRemaining <= 0f &&
                        hurtRemaining <= 0f;

        if (canSwing && Random.value < hitChance)
        {
            swingRemaining = reactionTime;
            recoveryRemaining = recoveryTime;
            UpdatePose();
            AudioManager.Instance.PlaySfx("weakhit");
            return true;
        }

        // A new bonk refreshes the hurt pose, even if Benji is already hurt.
        hurtRemaining = hurtTime;
        UpdatePose();
        AudioManager.Instance.PlaySfx("womp");
        return false;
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