using UnityEngine;
using UnityEngine.InputSystem;

public class RunningGameManager : MonoBehaviour
{
    [Header("References")]
    public RunningGamePlayer player;
    public RunningGameChaser chaser;
    public Transform finishLine;
    public Camera gameCamera;

    [Header("Prompts")]
    public float promptDuration = 0.5f;
    public float minimumDelay = 0.2f;
    public float maximumDelay = 0.7f;
    public float promptOffset = 55f;

    [Header("Key Images")]
    public Texture2D aImage;
    public Texture2D dImage;
    public Vector2 keyImageSize = new Vector2(50f, 50f);

    [Header("Start Protection")]
    [Min(0f)] public float protectionDuration = 3f;

    public bool IsPlaying { get; private set; }

    private float promptTimer;
    private float delayTimer;
    private float protectionEndsAt;
    private bool expectA;
    private bool promptVisible;

    private void Start()
    {
        // Connect the scene objects.
        if (player == null)
            player = FindFirstObjectByType<RunningGamePlayer>();

        if (chaser == null)
            chaser = FindFirstObjectByType<RunningGameChaser>();

        if (gameCamera == null)
            gameCamera = Camera.main;

        if (player == null || chaser == null || finishLine == null)
            return;

        StoryState.Storage.SetValue("$runningWon", false);

        player.StartRunning();
        SchedulePrompt();
        protectionEndsAt = Time.time + protectionDuration;
        IsPlaying = true;
    }

    private void Update()
    {
        if (!IsPlaying || Time.timeScale <= 0f)
            return;

        UpdatePrompt();
        player.MovePlayer(finishLine.position.x);
        chaser.MoveChaser(player);

        if (chaser.HasCaughtPlayer(player.transform))
        {
            FinishGame(false);
            return;
        }

        if (player.transform.position.x >= finishLine.position.x)
            FinishGame(true);
    }

    // Handle key presses and prompt timing.
    private void UpdatePrompt()
    {
        Keyboard keyboard = Keyboard.current;

        bool pressedA = keyboard != null && keyboard.aKey.wasPressedThisFrame;
        bool pressedD = keyboard != null && keyboard.dKey.wasPressedThisFrame;

        if (!promptVisible)
        {
            if (pressedA || pressedD)
                ApplyMomentumPenalty();

            delayTimer -= Time.deltaTime;

            if (delayTimer <= 0f)
            {
                expectA = Random.value < 0.5f;
                promptVisible = true;
                promptTimer = Mathf.Max(0.01f, promptDuration);
            }

            return;
        }

        promptTimer -= Time.deltaTime;

        if (promptTimer <= 0f)
        {
            ApplyMomentumPenalty();
            SchedulePrompt();
            return;
        }

        if (!pressedA && !pressedD)
            return;

        bool correctKey = expectA ? pressedA && !pressedD : pressedD && !pressedA;

        if (correctKey)
            player.CorrectPress();
        else
            ApplyMomentumPenalty();

        SchedulePrompt();
    }

    // Apply speed loss only after the protection period.
    private void ApplyMomentumPenalty()
    {
        if (Time.time >= protectionEndsAt)
            player.LoseMomentum();
    }

    // Wait a random time before showing the next prompt.
    private void SchedulePrompt()
    {
        promptVisible = false;

        float shortestDelay = Mathf.Max(0.01f, minimumDelay);
        float longestDelay = Mathf.Max(shortestDelay, maximumDelay);

        delayTimer = Random.Range(shortestDelay, longestDelay);
    }

    // Save the result and resume the story.
    public void FinishGame(bool won)
    {
        if (!IsPlaying)
            return;

        IsPlaying = false;
        promptVisible = false;

        player.StopRunning();
        chaser.StopChasing();

        StoryState.Storage.SetValue("$runningWon", won);

        StoryMinigame storyMinigame = FindFirstObjectByType<StoryMinigame>();

        if (storyMinigame != null)
            storyMinigame.FinishMinigame(won);
    }

    private void OnGUI()
    {
        if (!IsPlaying || !promptVisible || gameCamera == null || player == null)
            return;

        Texture2D image = expectA ? aImage : dImage;

        if (image == null)
            return;

        Vector3 screenPoint = gameCamera.WorldToScreenPoint(player.transform.position);

        if (screenPoint.z <= 0f)
            return;

        float x = screenPoint.x + (expectA ? -promptOffset : promptOffset);
        float y = Screen.height - screenPoint.y;

        Rect imageRect = new Rect(
            x - keyImageSize.x / 2f,
            y - keyImageSize.y / 2f,
            keyImageSize.x,
            keyImageSize.y);

        GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit, true);
    }
}