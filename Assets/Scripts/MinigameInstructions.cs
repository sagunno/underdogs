using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class MinigameInstructions : MonoBehaviour
{
    [Header("Instruction UI")]
    public GameObject instructionPanel;
    public Button okayButton;

    private float previousTimeScale;
    private bool waiting;

    private void Awake()
    {
        // this thingy makes event systems if tehres none in the scene, if there are, it will skip!!!! horay!!!
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // Pause gameplay while the instructions are open.
        previousTimeScale = Time.timeScale;
        waiting = true;
        Time.timeScale = 0f;

        if (instructionPanel != null)
            instructionPanel.SetActive(true);

        if (okayButton != null)
            okayButton.onClick.AddListener(StartGame);
    }

    // LateUpdate so a game that also uses space (like batting) has already skipped this frame's press
    private void LateUpdate()
    {
        Keyboard keyboard = Keyboard.current;

        if (waiting && keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            StartGame();
    }

    public void StartGame()
    {
        if (!waiting)
            return;

        waiting = false;
        AudioManager.Instance.PlaySfx("textboxclick");
        Time.timeScale = previousTimeScale;

        if (instructionPanel != null)
            instructionPanel.SetActive(false);
    }

    // Other scripts can check this before accepting gameplay input
    public static bool IsPaused => Time.timeScale == 0f;

    private void OnDestroy()
    {
        if (okayButton != null)
            okayButton.onClick.RemoveListener(StartGame);

        if (waiting)
            Time.timeScale = previousTimeScale;
    }
}