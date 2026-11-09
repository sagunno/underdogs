using UnityEngine;
using UnityEngine.InputSystem;

public class RunningMinigame : MonoBehaviour
{
    [SerializeField] private Transform finishLine;
    [SerializeField, Min(0.1f)] private float stepDistance = 0.8f;
    [SerializeField, Min(0.1f)] private float moveSpeed = 9f;
    [SerializeField] private float promptOffset = 55f;

    private Camera gameCamera;
    private GUIStyle letterStyle;
    private float targetX;
    private bool expectA;

    private void Awake()
    {
        gameCamera = Camera.main;
        targetX = transform.position.x;
        expectA = Random.value < 0.5f;
    }

    private void Update()
    {
        if (finishLine == null)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        bool correctKeyPressed = keyboard != null &&
            (expectA ? keyboard.aKey.wasPressedThisFrame: keyboard.dKey.wasPressedThisFrame);

        float finishX = finishLine.position.x;

        if (correctKeyPressed && targetX < finishX)
        {
            targetX = Mathf.Min(targetX + stepDistance, finishX);
            expectA = Random.value < 0.5f;
        }

        Vector3 position = transform.position;
        position.x = Mathf.MoveTowards(position.x, targetX, moveSpeed * Time.deltaTime);
        transform.position = position;
    }

    private void OnGUI()
    {
        if (gameCamera == null || finishLine == null ||transform.position.x >= finishLine.position.x)
        {
            return;
        }

        if (letterStyle == null)
        {
            letterStyle = new GUIStyle(GUI.skin.label);
            letterStyle.alignment = TextAnchor.MiddleCenter;
            letterStyle.fontStyle = FontStyle.Bold;
            letterStyle.fontSize = 36;
        }

        Vector3 screenPoint = gameCamera.WorldToScreenPoint(transform.position);
        float x = screenPoint.x + (expectA ? -promptOffset : promptOffset);
        float y = Screen.height - screenPoint.y;

        letterStyle.normal.textColor = expectA ? Color.cyan : Color.yellow;

        GUI.Label(new Rect(x - 24f, y - 28f, 48f, 56f),expectA ? "A" : "D",letterStyle);
    }
}