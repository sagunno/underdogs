using UnityEngine;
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
        // Pause gameplay while the instructions are open.
        previousTimeScale = Time.timeScale;
        waiting = true;
        Time.timeScale = 0f;

        if (instructionPanel != null)
            instructionPanel.SetActive(true);

        if (okayButton != null)
            okayButton.onClick.AddListener(StartGame);
    }

    public void StartGame()
    {
        if (!waiting)
            return;

        waiting = false;
        Time.timeScale = previousTimeScale;

        if (instructionPanel != null)
            instructionPanel.SetActive(false);
    }

    // Other scripts can check this before accepting gameplay input.
    public static bool IsPaused => Time.timeScale == 0f;

    private void OnDestroy()
    {
        if (okayButton != null)
            okayButton.onClick.RemoveListener(StartGame);

        if (waiting)
            Time.timeScale = previousTimeScale;
    }
}