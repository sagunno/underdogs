using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class BattingGameManager : MonoBehaviour
{
    [System.Serializable]
    public class HitSettings
    {
        [Range(0f, 1f)] public float minimumCharge;
        [Min(0f)] public float horizontalSpeed;
        public float liftSpeed;
    }

    [Header("References")]
    public BattingGamePlayer player;
    public BattingGameBall ballPrefab;
    public Transform pitchPoint;
    public Transform hitPoint;
    public BoxCollider2D hitZone;
    public Transform fieldGround;

    [Header("Pitch Timing")]
    [Min(0f)] public float pitchDelay;
    [Min(0f)] public float readyDuration;
    [SerializeField, Min(0f)] private float ballReleaseDelay = 0.2f;
    [Min(0f)] public float pitchDuration;
    [Min(0f)] public float resultDuration;

    [Header("Hit Grades")]
    public HitSettings ok = new HitSettings();
    public HitSettings good = new HitSettings();
    public HitSettings great = new HitSettings();
    public HitSettings excellent = new HitSettings();
    public HitSettings perfect = new HitSettings();

    [Header("PNG Images")]
    public Texture2D readyImage;
    public Texture2D okImage;
    public Texture2D goodImage;
    public Texture2D greatImage;
    public Texture2D excellentImage;
    public Texture2D perfectImage;
    public Texture2D missImage;

    [Header("Popup Layout")]
    public Vector2 imageSize;
    [Min(0f)] public float popupDuration;
    [Min(0f)] public float resultWorldHeight;
    public Vector2 readyOffset;
    [Min(0f)] public float popupMinDistance;
    [Min(0f)] public float popupMaxDistance;
    [Min(0)] public int popupFontSize;

    [Header("Camera Shake")]
    [Min(0f)] public float regularCameraShake;
    [Min(0f)] public float excellentCameraShake;
    [Min(0f)] public float perfectCameraShake;
    [Min(0f)] public float cameraShakeDuration;
    [Min(0f)] public float cameraShakeFrequency;

    [Header("Story Result")]
    [Min(1)] public int totalPitches;
    [Min(1)] public int strongHitsToWin;
    [Min(0f)] public float finishDelay;

    [SerializeField] private BattingSpriteAnimation pitcherAnimation;

    public bool CanCharge => isActiveAndEnabled && !roundOver;
    public float GoodCharge => good.minimumCharge;
    public float GreatCharge => great.minimumCharge;
    public float ExcellentCharge => excellent.minimumCharge;
    public float PerfectCharge => perfect.minimumCharge;

    private enum Phase
    {
        Waiting,
        Ready,
        WindUp,
        Pitching,
        Result
    }

    private Phase phase;
    private float phaseTimer;
    private Camera gameCamera;
    private BattingGameBall currentBall;

    private Texture2D resultImage;
    private string resultText;
    private Vector2 popupOffset;
    private float popupTimer;
    private GUIStyle popupStyle;

    private float cameraShakeStartedAt;
    private float cameraShakeStrength;
    private Vector3 cameraShakeOffset;

    private int pitchesDone;
    private int strongHits;
    private bool roundOver;

    // Setup and pitch cycle

    private void Start()
    {
        gameCamera = Camera.main;

        if (player == null || ballPrefab == null || pitchPoint == null ||
            hitPoint == null || hitZone == null || fieldGround == null ||
            gameCamera == null)
        {
            Debug.LogError("Assign the batting references");
            enabled = false;
            return;
        }

        player.gameManager = this;
        StoryState.Storage.SetValue("$battingGood", false);

        phase = Phase.Waiting;
        phaseTimer = pitchDelay;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        popupTimer = Mathf.Max(0f, popupTimer - Time.deltaTime);

        if (roundOver)
            return;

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

        switch (phase)
        {
            case Phase.Waiting:
                phase = Phase.Ready;
                phaseTimer = readyDuration;
                break;

            case Phase.Ready:
                if (pitcherAnimation != null && pitcherAnimation.isActiveAndEnabled)
                {
                    pitcherAnimation.Release();
                    phase = Phase.WindUp;
                    phaseTimer = ballReleaseDelay;
                    break;
                }

                ThrowBall();
                break;

            case Phase.WindUp:
                ThrowBall();
                break;

            case Phase.Result:
                if (currentBall != null)
                    Destroy(currentBall.gameObject);

                currentBall = null;
                phase = Phase.Waiting;
                phaseTimer = pitchDelay;
                break;
        }
    }

    private void ThrowBall()
    {
        currentBall = Instantiate(ballPrefab, pitchPoint.position, Quaternion.identity);
        currentBall.Initialize(this, hitPoint.position, pitchDuration);
        phase = Phase.Pitching;
    }

    // The hit zone decides contact. Released charge decides the grade.

    public void Swing(float charge)
    {
        if (roundOver || phase != Phase.Pitching || currentBall == null)
            return;

        if (!hitZone.OverlapPoint(currentBall.GetPitchPosition()))
        {
            Miss();
            return;
        }

        charge = Mathf.Clamp01(charge);

        if (charge >= perfect.minimumCharge)
            ApplyHit(perfect, perfectImage, "PERFECT", true, perfectCameraShake);
        else if (charge >= excellent.minimumCharge)
            ApplyHit(excellent, excellentImage, "EXCELLENT", true, excellentCameraShake);
        else if (charge >= great.minimumCharge)
            ApplyHit(great, greatImage, "GREAT", true, regularCameraShake);
        else if (charge >= good.minimumCharge)
            ApplyHit(good, goodImage, "GOOD", false, regularCameraShake);
        else
            ApplyHit(ok, okImage, "OK", false, regularCameraShake);
    }

    private void ApplyHit(
        HitSettings settings,
        Texture2D image,
        string label,
        bool strongHit,
        float shakeStrength)
    {
        currentBall.Hit(
            settings.horizontalSpeed,
            settings.liftSpeed,
            fieldGround.position.y);

        ShowResult(image, label);

        cameraShakeStartedAt = Time.time;
        cameraShakeStrength = Mathf.Max(regularCameraShake, shakeStrength);

        RecordPitch(strongHit);
    }

    public void CheckPitchPassed(BattingGameBall ball)
    {
        if (ball != currentBall || phase != Phase.Pitching || roundOver)
            return;

        if (ball.TravelTime >= ball.Duration &&
            !hitZone.OverlapPoint(ball.transform.position))
        {
            Miss();
        }
    }

    public void Miss()
    {
        if (roundOver || phase != Phase.Pitching || currentBall == null)
            return;

        // The missed ball finishes its flight while the round moves on.
        currentBall.Miss();
        currentBall = null;

        ShowResult(missImage, "MISS");
        RecordPitch(false);
    }

    // Great, Excellent, and Perfect count toward the Yarn win.

    private void RecordPitch(bool strongHit)
    {
        phase = Phase.Result;
        phaseTimer = resultDuration;
        pitchesDone++;

        if (strongHit)
            strongHits++;

        if (pitchesDone >= Mathf.Max(1, totalPitches))
        {
            bool won = strongHits >= Mathf.Max(1, strongHitsToWin);
            StartCoroutine(FinishRound(won, finishDelay));
        }
    }

    private IEnumerator FinishRound(bool won, float delay)
    {
        roundOver = true;

        if (currentBall != null)
        {
            if (phase == Phase.Pitching)
                currentBall.Miss();
            else
                Destroy(currentBall.gameObject, Mathf.Min(phaseTimer, delay));

            currentBall = null;
        }

        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        StoryState.Storage.SetValue("$battingGood", won);

        StoryMinigame storyMinigame = FindFirstObjectByType<StoryMinigame>();
        if (storyMinigame != null)
            storyMinigame.FinishMinigame(won);
    }

    // Camera shake runs after gameplay updates.

    private void LateUpdate()
    {
        if (gameCamera == null)
            return;

        // Replace the previous offset each frame so the camera doesn't drift.
        ClearCameraShakeOffset();

        float elapsed = Time.time - cameraShakeStartedAt;
        if (cameraShakeStrength <= 0f || elapsed >= cameraShakeDuration)
            return;

        float fade = 1f - elapsed / cameraShakeDuration;
        float wave = elapsed * cameraShakeFrequency * 2f * Mathf.PI;
        Transform cameraTransform = gameCamera.transform;

        Vector3 shakeDirection =
            cameraTransform.right * Mathf.Cos(wave) +
            cameraTransform.up * Mathf.Sin(wave);

        cameraShakeOffset = shakeDirection * (cameraShakeStrength * fade);
        cameraTransform.position += cameraShakeOffset;
    }

    private void ClearCameraShakeOffset()
    {
        if (gameCamera != null)
            gameCamera.transform.position -= cameraShakeOffset;

        cameraShakeOffset = Vector3.zero;
    }

    private void OnDisable()
    {
        ClearCameraShakeOffset();
        cameraShakeStrength = 0f;
    }

    // Popups use the camera's unshaken position for their screen placement.

    private void ShowResult(Texture2D image, string label)
    {
        resultImage = image;
        resultText = label;
        popupTimer = popupDuration;

        float angle = Random.Range(0f, Mathf.PI);
        float distance = Random.Range(popupMinDistance, popupMaxDistance);
        popupOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    private void OnGUI()
    {
        if (!isActiveAndEnabled || gameCamera == null)
            return;

        if (!roundOver && phase == Phase.Ready && readyImage != null)
            DrawPopup(readyImage, null, pitchPoint.position, readyOffset);

        if (popupTimer <= 0f || player == null)
            return;

        Vector3 position = player.transform.position + Vector3.up * resultWorldHeight;
        DrawPopup(resultImage, resultText, position, popupOffset);
    }

    private void DrawPopup(
        Texture2D image, string label, Vector3 position, Vector2 offset)
    {
        Vector3 screen = gameCamera.WorldToScreenPoint(position + cameraShakeOffset);
        if (screen.z <= 0f)
            return;

        Rect rect = new Rect(
            screen.x + offset.x - imageSize.x / 2f,
            Screen.height - screen.y - offset.y - imageSize.y / 2f,
            imageSize.x,
            imageSize.y);

        if (image != null)
        {
            GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit, true);
            return;
        }

        if (popupStyle == null)
        {
            popupStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
        }

        popupStyle.fontSize = popupFontSize;
        GUI.Label(rect, label, popupStyle);
    }
}