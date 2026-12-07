using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class BattingGamePlayer : MonoBehaviour
{
    public BattingGameManager gameManager;

    [Header("Charging")]
    [Min(0f)] public float fullChargeTime;
    [Min(0f)] public float fullPowerHoldTime;
    [Min(0f)] public float overchargeDrainTime;
    [Range(0f, 1f)] public float minimumOverchargePower;

    [Header("Charge Bar")]
    [SerializeField] private RectTransform barRoot;
    [SerializeField] private Image fillImage;
    [SerializeField] private Color fillColor = Color.white;
    [SerializeField] private Color overchargeColor = Color.red;
    [Tooltip("Good, Great, Excellent, Perfect markers, in that order. Optional.")]
    [SerializeField] private RectTransform[] dividers;
    [Min(0f)] public float shakePixels;
    [Min(0f)] public float shakeFrequency;

    [Header("Spot Animation")]
    [SerializeField] private BattingSpriteAnimation spotAnimation;

    [Header("Overcharge Sprite Shake")]
    [SerializeField] private Transform spotVisual;
    [SerializeField, Min(0f)] private float spriteShakeDistance = 0.05f;

    private Vector2 barStart;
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
        if (spotVisual != null)
        {
            spotVisualStart = spotVisual.localPosition;
            hasSpotVisualStart = true;
        }

        if (barRoot != null)
        {
            barStart = barRoot.anchoredPosition;
            PlaceDividers();
        }
    }

    // Hold left mouse to charge. Release to swing once.
    private void Update()
    {
        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if ((mouse == null && keyboard == null) || gameManager == null || !gameManager.CanCharge ||
            Time.timeScale <= 0f)
        {
            if (charging)
                spotAnimation?.ReturnToIdle();

            charging = false;
            return;
        }

        bool pressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
                       (keyboard != null && keyboard.spaceKey.wasPressedThisFrame);
        bool released = (mouse != null && mouse.leftButton.wasReleasedThisFrame) ||
                        (keyboard != null && keyboard.spaceKey.wasReleasedThisFrame);
        bool held = (mouse != null && mouse.leftButton.isPressed) ||
                    (keyboard != null && keyboard.spaceKey.isPressed);

        if (pressed && !charging)
        {
            chargeStartedAt = Time.time;
            charging = true;
            spotAnimation?.BeginWindUp(fullChargeTime);
        }

        if (!charging)
            return;

        if (released)
        {
            float releasedCharge = Charge;
            charging = false;
            AudioManager.Instance.PlaySfx("woosh");
            spotAnimation?.Release();
            gameManager.Swing(releasedCharge);
        }
        else if (!held)
        {
            charging = false;
            spotAnimation?.ReturnToIdle();
        }
    }

    // Shake the sprite around its original position during overcharge.
    private void LateUpdate()
    {
        UpdateBar();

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

        if (barRoot != null)
            barRoot.gameObject.SetActive(false);
    }

    // Show the bar while charging, fill it, and shake it during overcharge.
    private void UpdateBar()
    {
        if (barRoot == null || fillImage == null)
            return;

        barRoot.gameObject.SetActive(charging);

        if (!charging)
            return;

        bool overcharging = IsOvercharging;
        float shake = overcharging
            ? Mathf.Sin(Time.time * shakeFrequency * 2f * Mathf.PI) * shakePixels
            : 0f;

        fillImage.fillAmount = Charge;
        fillImage.color = overcharging ? overchargeColor : fillColor;
        barRoot.anchoredPosition = barStart + Vector2.right * shake;
    }

    // Slide each marker along the bar to its grade threshold.
    private void PlaceDividers()
    {
        if (gameManager == null || dividers == null)
            return;

        float[] thresholds =
        {
            gameManager.GoodCharge,
            gameManager.GreatCharge,
            gameManager.ExcellentCharge,
            gameManager.PerfectCharge
        };

        for (int i = 0; i < dividers.Length && i < thresholds.Length; i++)
        {
            if (dividers[i] == null)
                continue;

            dividers[i].anchorMin = new Vector2(thresholds[i], dividers[i].anchorMin.y);
            dividers[i].anchorMax = new Vector2(thresholds[i], dividers[i].anchorMax.y);
            dividers[i].anchoredPosition = new Vector2(0f, dividers[i].anchoredPosition.y);
        }
    }
}
