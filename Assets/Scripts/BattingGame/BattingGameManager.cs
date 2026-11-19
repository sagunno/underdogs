using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class BattingGameManager : MonoBehaviour
{
    [Header("References")]
    public BattingGamePlayer player;
    public BattingGameBall ballPrefab;
    public Transform pitchPoint;
    public Transform hitPoint;

    [Header("Pitch Timing")]
    public float pitchDelay = 1.5f;
    public float readyDuration = 0.6f;
    public float pitchDuration = 1.5f;
    public float resultDuration = 1f;

    [Header("Hit Timing")]
    public float perfectWindow = 0.07f;
    public float greatWindow = 0.13f;
    public float goodWindow = 0.22f;

    [Header("Hit Range")]
    public float hitRange = 0.7f;

    [Header("PNG Images")]
    public Texture2D readyImage;
    public Texture2D goodImage;
    public Texture2D greatImage;
    public Texture2D perfectImage;
    public Texture2D missImage;

    [Header("Popup Settings")]
    public Vector2 imageSize = new Vector2(160f, 80f);
    public float popupDuration = 0.8f;

    //hai sagunn touched this for pacing/story impementation keep eyeesss
    [Header("Story Result")]
    public int totalPitches = 10;         
    public int strongHitsToWin = 4;       
    public float finishDelay = 1f;

    private enum Phase
    {
        Waiting,
        Ready,
        Pitching,
        Result
    }

    private Phase phase;
    private float phaseTimer;
    private Camera gameCamera;
    private BattingGameBall currentBall;

    private Texture2D resultImage;
    private float popupTimer;
    private Vector2 popupOffset;

    private int pitchesDone;
    private int strongHits;
    private bool roundOver;

    // Start the automatic pitching cycle.
    void Start()
    {
        gameCamera = Camera.main;

        if (player == null || ballPrefab == null || pitchPoint == null || hitPoint == null || gameCamera == null)
        {
            Debug.LogError("Assign Player, Ball Prefab, Pitch Point, Hit Point, and a Main Camera.", this);
            enabled = false;
            return;
        }

        player.gameManager = this;

        // Yarn reads this: <<if $battingGood>>
        StoryState.Storage.SetValue("$battingGood", false);

        phase = Phase.Waiting;
        phaseTimer = Mathf.Max(0f, pitchDelay);
    }

    // Pitch timing runs independently from mouse input.
    void Update()
    {
        popupTimer = Mathf.Max(0f, popupTimer - Time.deltaTime);

        if (roundOver)
            return;

        // press R to skip. Counts as a loss!!! JUST LIKE THE FIELDINGGGG
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            StartCoroutine(FinishRound(false, 0f));
            return;
        }

        if (phase == Phase.Pitching)
            return;

        phaseTimer -= Time.deltaTime;

        if (phaseTimer > 0f)
            return;

        if (phase == Phase.Waiting)
        {
            phase = Phase.Ready;
            phaseTimer = Mathf.Max(0f, readyDuration);
        }
        else if (phase == Phase.Ready)
        {
            ThrowBall();
        }
        else if (phase == Phase.Result)
        {
            if (currentBall != null)
                Destroy(currentBall.gameObject);

            currentBall = null;
            phase = Phase.Waiting;
            phaseTimer = Mathf.Max(0f, pitchDelay);
        }
    }

    private void ThrowBall()
    {
        phase = Phase.Pitching;

        currentBall = Instantiate(ballPrefab, pitchPoint.position, Quaternion.identity);
        currentBall.Initialize(this, hitPoint.position, pitchDuration);
    }

    // The ball must be close enough and the swing must be timed correctly.
    public void Swing(float charge)
    {
        if (phase != Phase.Pitching || currentBall == null)
            return;

        float distance = Vector2.Distance(currentBall.transform.position, hitPoint.position);

        if (distance > hitRange)
        {
            Miss();
            return;
        }

        float timingError = Mathf.Abs(currentBall.TravelTime - currentBall.Duration);

        if (timingError > Mathf.Max(goodWindow, 0f))
        {
            Miss();
            return;
        }

        bool strongHit = timingError <= greatWindow;

        if (timingError <= perfectWindow)
            ShowResult(perfectImage);
        else if (timingError <= greatWindow)
            ShowResult(greatImage);
        else
            ShowResult(goodImage);

        currentBall.Hit(charge);
        BeginResult();
        RecordResult(strongHit);
    }

    public void Miss()
    {
        if (phase != Phase.Pitching || currentBall == null)
            return;

        currentBall.Miss();
        ShowResult(missImage);
        BeginResult();
        RecordResult(false);
    }

    // win by getting enuff great or perfect pitches!!! (could lowkey simplify to perfect, good, miss...)
    // ermmm implemented story tracking for dis!!!!
    private void RecordResult(bool strongHit)
    {
        if (roundOver)
            return;

        pitchesDone++;

        if (strongHit)
            strongHits++;

        if (pitchesDone >= Mathf.Max(1, totalPitches))
            StartCoroutine(FinishRound(strongHits >= strongHitsToWin, finishDelay));
    }

    private IEnumerator FinishRound(bool won, float delay)
    {
        roundOver = true;

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        StoryState.Storage.SetValue("$battingGood", won);

        StoryMinigame storyMinigame = FindFirstObjectByType<StoryMinigame>();

        if (storyMinigame != null)
            storyMinigame.FinishMinigame(won);
    }

    private void BeginResult()
    {
        phase = Phase.Result;
        phaseTimer = Mathf.Max(0.1f, resultDuration);
    }

    // Pick a random result position above the player.
    private void ShowResult(Texture2D image)
    {
        resultImage = image;
        popupTimer = popupDuration;

        float angle = Random.Range(0f, 180f) * Mathf.Deg2Rad;
        float distance = Random.Range(80f, 140f);

        popupOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    // Draw Ready above the pitcher and result images around the player.
    void OnGUI()
    {
        if (!enabled || gameCamera == null)
            return;

        if (phase == Phase.Ready && readyImage != null)
            DrawImage(readyImage, pitchPoint.position, new Vector2(0f, 100f));

        if (popupTimer > 0f && resultImage != null && player != null)
            DrawImage(resultImage, player.transform.position + Vector3.up, popupOffset);
    }

    private void DrawImage(Texture2D image, Vector3 worldPosition, Vector2 offset)
    {
        Vector3 screenPosition = gameCamera.WorldToScreenPoint(worldPosition);

        if (screenPosition.z <= 0f)
            return;

        float x = screenPosition.x + offset.x;
        float y = Screen.height - screenPosition.y - offset.y;

        Rect imageRect = new Rect(x - imageSize.x / 2f, y - imageSize.y / 2f, imageSize.x, imageSize.y);

        GUI.DrawTexture(imageRect, image, ScaleMode.ScaleToFit, true);
    }
}