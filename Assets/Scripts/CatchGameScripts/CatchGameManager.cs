using System.Collections;
using TMPro;
using UnityEngine;

public class CatchGameManager : MonoBehaviour
{
    public CatchGamePlayer player;
    public CatchGameSpawner spawner;
    public Camera gameCamera;

    [Header("Counter")]
    public TMP_Text catchCounter;

    [Header("Round")]
    public int totalBalls = 16;
    public int goodThreshold = 10;
    public float finishDelay = 1f;
    public string resultVariable = "$catchPracticeGood";

    [Header("Popup Images")]
    public Texture2D catchImage;
    public Texture2D missImage;
    public Vector2 imageSize = new Vector2(160f, 80f);
    public float popupDuration = 0.8f;
    public float popTime = 0.25f;

    public int Score { get; private set; }
    public int BallsThrown { get; private set; }
    public int BallsFinished { get; private set; }
    public bool IsPlaying { get; private set; }

    public bool CanSpawn => IsPlaying && BallsThrown < totalBalls;

    private Texture2D currentImage;
    private float messageTimer;
    private Vector2 messageOffset;

    void Start()
    {
        // Connect the player, spawner, and camera.
        if (player == null)
            player = FindFirstObjectByType<CatchGamePlayer>();

        if (spawner == null)
            spawner = FindFirstObjectByType<CatchGameSpawner>();

        if (gameCamera == null)
            gameCamera = Camera.main;

        if (player == null || spawner == null)
            return;

        totalBalls = Mathf.Max(1, totalBalls);

        player.gameManager = this;
        spawner.gameManager = this;
        spawner.player = player;

        player.ResetPlayer();
        spawner.ResetSpawner();

        Score = 0;
        BallsThrown = 0;
        BallsFinished = 0;

        // Yarn reads this: <<if $catchPracticeGood>>
        if (!string.IsNullOrEmpty(resultVariable))
            StoryState.Storage.SetValue(resultVariable, false);

        UpdateCounter();
        IsPlaying = true;
    }

    void Update()
    {
        if (messageTimer > 0f)
            messageTimer -= Time.deltaTime;
    }

    // Count balls released by the spawner.
    public void RecordThrow()
    {
        if (CanSpawn)
        {
            BallsThrown++;
            UpdateCounter();
        }
    }

    // Update catches and play the catch reaction.
    public void RecordCatch()
    {
        if (!IsPlaying)
            return;

        Score++;
        AudioManager.Instance.PlaySfx("goodchoice");
        AudioManager.Instance.PlaySfx("catch");
        UpdateCounter();

        player.ShowCatch();
        ShowImage(catchImage);
        FinishBall();
    }

    // Play the miss reaction.
    public void RecordMiss()
    {
        if (!IsPlaying)
            return;

        player.ShowMiss();
        AudioManager.Instance.PlaySfx("badchoice");
        ShowImage(missImage);
        FinishBall();
    }

    // Display how many balls are left to be thrown.
    void UpdateCounter()
    {
        if (catchCounter != null)
            catchCounter.text = Mathf.Max(0, totalBalls - BallsThrown).ToString();
    }

    // Finish after all balls are caught or missed.
    void FinishBall()
    {
        BallsFinished++;

        if (BallsFinished >= totalBalls)
        {
            IsPlaying = false;
            StartCoroutine(FinishRound());
        }
    }

    // More than 10 catches gives Yarn a good result.
    IEnumerator FinishRound()
    {
        yield return new WaitForSeconds(finishDelay);

        bool goodResult = Score > goodThreshold;
        if (!string.IsNullOrEmpty(resultVariable))
            StoryState.Storage.SetValue(resultVariable, goodResult);
        StoryMinigame storyMinigame = FindFirstObjectByType<StoryMinigame>();

        if (storyMinigame != null)
            storyMinigame.FinishMinigame(goodResult);
    }

    // Show a popup near the player.
    void ShowImage(Texture2D image)
    {
        currentImage = image;
        messageTimer = popupDuration;

        float angle = Random.Range(0f, 180f) * Mathf.Deg2Rad;
        float distance = Random.Range(20f, 50f);

        messageOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    // Draw the catch or miss image.
    void OnGUI()
    {
        if (PauseMenu.IsOpen || messageTimer <= 0f || currentImage == null || player == null || gameCamera == null)
            return;

        Vector3 screenPosition = gameCamera.WorldToScreenPoint(player.transform.position + Vector3.up * 0.5f);

        if (screenPosition.z <= 0f)
            return;

        float uiScale = Screen.height / 1080f;
        float x = screenPosition.x + messageOffset.x * uiScale;
        float y = Screen.height - screenPosition.y - messageOffset.y * uiScale;

        //punchy effect!!
        float t = Mathf.Clamp01((popupDuration - messageTimer) / Mathf.Max(popTime, 0.01f)) - 1f;
        float scale = 1f + 2.70158f * t * t * t + 1.70158f * t * t;

        Rect imageRect = new Rect(x - imageSize.x * scale * uiScale / 2f, y - imageSize.y * scale * uiScale / 2f, imageSize.x * scale * uiScale, imageSize.y * scale * uiScale);

        GUI.DrawTexture(imageRect, currentImage, ScaleMode.ScaleToFit, true);
    }
}