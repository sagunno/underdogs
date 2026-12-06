using UnityEngine;
using UnityEngine.InputSystem;

public class BattingGamePlayer : MonoBehaviour
{
    public BattingGameManager gameManager;

    [Header("Charging")]
    [Min(0f)] public float fullChargeTime;
    [Min(0f)] public float fullPowerHoldTime;
    [Min(0f)] public float overchargeDrainTime;
    [Range(0f, 1f)] public float minimumOverchargePower;

    [Header("Charge Bar")]
    public Vector2 barSize;
    public float barHeight;
    [Min(0f)] public float shakePixels;
    [Min(0f)] public float shakeFrequency;
    [Min(0f)] public float dividerWidth;

    [Header("Spot Animation")]
    [SerializeField] private BattingSpriteAnimation spotAnimation;

    [Header("Overcharge Sprite Shake")]
    [SerializeField] private Transform spotVisual;
    [SerializeField, Min(0f)] private float spriteShakeDistance = 0.05f;

    private Camera gameCamera;
    private float chargeStartedAt;
    private bool charging;
    private Vector3 spotVisualStart;
    private bool hasSpotVisualStart;

    private float HeldTime => charging ? Time.time - chargeStartedAt : 0f;
    private float OverchargeStart => fullChargeTime + fullPowerHoldTime;
    private bool IsOvercharging => charging && HeldTime > OverchargeStart;

    // Charge fills, holds at full power, then drains during overcharge.
    public float Charge
    {
        get
        {
            if (!charging)
                return 0f;

            float heldTime = HeldTime;

            if (heldTime <= OverchargeStart)
                return fullChargeTime > 0f ? Mathf.Clamp01(heldTime / fullChargeTime) : 1f;

            float decay = overchargeDrainTime > 0f
                ? (heldTime - OverchargeStart) / overchargeDrainTime
                : 1f;

            return Mathf.Lerp(1f, minimumOverchargePower, decay);
        }
    }

    private void Start()
    {
        gameCamera = Camera.main;

        if (spotVisual != null)
        {
            spotVisualStart = spotVisual.localPosition;
            hasSpotVisualStart = true;
        }
    }

    // Hold left mouse to charge. Release to swing once.
    private void Update()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null || gameManager == null || !gameManager.CanCharge ||
            Time.timeScale <= 0f)
        {
            if (charging)
                spotAnimation?.ReturnToIdle();

            charging = false;
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            chargeStartedAt = Time.time;
            charging = true;
            spotAnimation?.BeginWindUp(fullChargeTime);
        }

        if (!charging)
            return;

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            float releasedCharge = Charge;
            charging = false;
            spotAnimation?.Release();
            gameManager.Swing(releasedCharge);
        }
        else if (!mouse.leftButton.isPressed)
        {
            charging = false;
            spotAnimation?.ReturnToIdle();
        }
    }

    // Shake the sprite around its original position during overcharge.
    private void LateUpdate()
    {
        if (!hasSpotVisualStart || spotVisual == null)
            return;

        float offsetX = 0f;

        if (IsOvercharging && Time.timeScale > 0f)
        {
            float overchargeTime = HeldTime - OverchargeStart;
            float wave = Mathf.Sin(overchargeTime * shakeFrequency * 2f * Mathf.PI);
            offsetX = wave * spriteShakeDistance;
        }

        spotVisual.localPosition = spotVisualStart + Vector3.right * offsetX;
    }

    private void OnDisable()
    {
        charging = false;
        spotAnimation?.ReturnToIdle();

        if (hasSpotVisualStart && spotVisual != null)
            spotVisual.localPosition = spotVisualStart;
    }

    // Draw the bar above Spot with a divider at each grade threshold.
    private void OnGUI()
    {
        if (!charging || gameCamera == null || gameManager == null ||
            !gameManager.CanCharge || Time.timeScale <= 0f)
        {
            return;
        }

        Vector3 position = transform.position + Vector3.up * barHeight;
        Vector3 screen = gameCamera.WorldToScreenPoint(position);

        if (screen.z <= 0f)
            return;

        float x = screen.x - barSize.x / 2f;
        float y = Screen.height - screen.y - barSize.y / 2f;
        bool overcharging = IsOvercharging;

        if (overcharging)
            x += Mathf.Sin(Time.time * shakeFrequency * 2f * Mathf.PI) * shakePixels;

        Color previousColor = GUI.color;
        Texture2D pixel = Texture2D.whiteTexture;

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x, y, barSize.x, barSize.y), pixel);

        GUI.color = overcharging ? Color.red : Color.white;
        GUI.DrawTexture(new Rect(x, y, barSize.x * Charge, barSize.y), pixel);

        GUI.color = Color.gray;
        DrawDivider(x, y, gameManager.GoodCharge);
        DrawDivider(x, y, gameManager.GreatCharge);
        DrawDivider(x, y, gameManager.ExcellentCharge);
        DrawDivider(x, y, gameManager.PerfectCharge);

        GUI.color = previousColor;
    }

    private void DrawDivider(float x, float y, float threshold)
    {
        float dividerX = x + barSize.x * threshold;
        GUI.DrawTexture(
            new Rect(dividerX, y, dividerWidth, barSize.y),
            Texture2D.whiteTexture);
    }
}