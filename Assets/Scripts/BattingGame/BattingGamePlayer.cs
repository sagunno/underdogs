using UnityEngine;
using UnityEngine.InputSystem;

public class BattingGamePlayer : MonoBehaviour
{
    public BattingGameManager gameManager;

    [Header("Charging")]
    public float fullChargeTime = 1.2f;

    [Header("Charge Bar")]
    public Vector2 barSize = new Vector2(100f, 12f);
    public float barHeight = 1.5f;

    private Camera gameCamera;
    private float chargeTimer;

    public float Charge => Mathf.Clamp01(chargeTimer / Mathf.Max(fullChargeTime, 0.1f));

    void Start()
    {
        gameCamera = Camera.main;
    }

    // Holding charges at any time. Releasing attempts a swing.
    void Update()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null)
        {
            chargeTimer = 0f;
            return;
        }

        if (mouse.leftButton.isPressed)
            chargeTimer = Mathf.Min(chargeTimer + Time.deltaTime, Mathf.Max(fullChargeTime, 0.1f));

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            float charge = Charge;
            chargeTimer = 0f;

            if (gameManager != null)
                gameManager.Swing(charge);
        }
    }

    // Display a simple bar above the player while charging.
    void OnGUI()
    {
        if (chargeTimer <= 0f || gameCamera == null)
            return;

        Vector3 screenPosition = gameCamera.WorldToScreenPoint(transform.position + Vector3.up * barHeight);

        if (screenPosition.z <= 0f)
            return;

        float x = screenPosition.x - barSize.x / 2f;
        float y = Screen.height - screenPosition.y - barSize.y / 2f;

        Color previousColor = GUI.color;

        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(x, y, barSize.x, barSize.y), Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, barSize.x * Charge, barSize.y), Texture2D.whiteTexture);

        GUI.color = previousColor;
    }

    void OnDisable()
    {
        chargeTimer = 0f;
    }
}