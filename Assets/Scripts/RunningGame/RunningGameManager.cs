using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

    [Header("Finish Run-Out")]
    [SerializeField] private Image whiteFade;
    [SerializeField, Min(0f)] private float maxRunOutTime = 3f;
    [SerializeField, Min(0f)] private float whiteFadeTime = 0.45f;
    [SerializeField, Min(0f)] private float finishDelay = 1f;

    public bool IsPlaying { get; private set; }

    private float promptTimer;
    private float delayTimer;
    private float protectionEndsAt;
    private bool expectA;
    private bool promptVisible;
    private bool finishing;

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

        if (whiteFade != null)
        {
            whiteFade.color = new Color(1f, 1f, 1f, 0f);
            whiteFade.raycastTarget = false;
            if (whiteFade.TryGetComponent(out CanvasGroup group))
                group.alpha = 1f;
        }

        StoryState.Storage.SetValue("$runningWon", false);

        player.StartRunning();
        SchedulePrompt();
        protectionEndsAt = Time.time + protectionDuration;
        IsPlaying = true;
    }

    private void Update()
    {
        if (!IsPlaying || finishing || Time.timeScale <= 0f)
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
            StartCoroutine(PlayFinishSequence());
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
        {
            player.CorrectPress();
            AudioManager.Instance.PlaySfx("goodchoice");
        }
        else
        {
            ApplyMomentumPenalty();
        }

        SchedulePrompt();
    }

    // Apply speed loss only after the protection period.
    private void ApplyMomentumPenalty()
    {
        AudioManager.Instance.PlaySfx("badchoice");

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

    // Freeze the camera and let both characters run out of the shot.
    private IEnumerator PlayFinishSequence()
    {
        finishing = true;
        promptVisible = false;

        if (gameCamera != null &&
            gameCamera.TryGetComponent(out RunningCameraFollow cameraFollow))
        {
            cameraFollow.enabled = false;
        }

        // The race already moved both characters on the finish frame.
        yield return null;

        float elapsed = 0f;

        while (elapsed < maxRunOutTime && !BothRunnersOffScreen())
        {
            MoveRunnersPastFinish();
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (whiteFade != null)
        {
            elapsed = 0f;

            while (elapsed < whiteFadeTime)
            {
                MoveRunnersPastFinish();
                elapsed += Time.deltaTime;

                float alpha = Mathf.Clamp01(elapsed / whiteFadeTime);
                whiteFade.color = new Color(1f, 1f, 1f, alpha);

                yield return null;
            }

            whiteFade.color = Color.white;
            ScreenWhite.Hold();
            yield return null;
        }

        yield return new WaitForSeconds(finishDelay);

        FinishGame(true);
    }

    private void MoveRunnersPastFinish()
    {
        if (Time.timeScale <= 0f)
            return;

        // Remove Spot's finish-line clamp for the exit shot.
        player.MovePlayer(float.PositiveInfinity);
        chaser.MoveChaser(player);
    }

    private bool BothRunnersOffScreen()
    {
        if (gameCamera == null)
            return false;

        float spotX = gameCamera.WorldToViewportPoint(player.transform.position).x;
        float blitzX = gameCamera.WorldToViewportPoint(chaser.transform.position).x;

        return spotX > 1.1f && blitzX > 1.1f;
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
        if (PauseMenu.IsOpen || !IsPlaying || !promptVisible || gameCamera == null || player == null)
            return;

        Texture2D image = expectA ? aImage : dImage;

        if (image == null)
            return;

        Vector3 screenPoint = gameCamera.WorldToScreenPoint(player.transform.position);

        if (screenPoint.z <= 0f)
            return;

        float uiScale = Screen.height / 1080f;
        float x = screenPoint.x + (expectA ? -promptOffset : promptOffset) * uiScale;
        float y = Screen.height - screenPoint.y;
        Vector2 size = keyImageSize * uiScale;

        Rect imageRect = new Rect(
            x - size.x / 2f,
            y - size.y / 2f,
            size.x,
            size.y);

        GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit, true);
    }
}