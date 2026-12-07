using System.Collections;
using TMPro;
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
        public Color color = new Color(0.2f, 0.2f, 0.2f, 1f);
        public string sound;
        public bool showCutIn;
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
    public HitSettings ok = new HitSettings { sound = "weakhit" };
    public HitSettings good = new HitSettings { sound = "weakhit" };
    public HitSettings great = new HitSettings();
    public HitSettings excellent = new HitSettings { color = new Color(0.2f, 0.75f, 0.3f, 1f), sound = "stronghit", showCutIn = true };
    public HitSettings perfect = new HitSettings { color = new Color(0.2f, 0.75f, 0.3f, 1f), sound = "stronghit", showCutIn = true };

    [Header("Popups")]
    public HitPopup resultPopupPrefab;
    public HitPopup readyPopupPrefab;
    [Min(0f)] public float popupDuration;
    [Min(0f)] public float resultWorldHeight;
    [Min(0f)] public float popupScatter = 0.5f;
    public Vector2 readyWorldOffset;
    public CutInAnimation cutInAnimation;
    public Color missColor = new Color(0.85f, 0.15f, 0.15f, 1f);

    [Header("Pitch Counter")]
    public TMP_Text pitchesLeftText;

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
    public string resultVariable = "$battingGood";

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

    private float cameraShakeStartedAt;
    private float cameraShakeStrength;
    private Vector3 cameraShakeOffset;

    private int pitchesDone;
    private int strongHits;
    private bool roundOver;
    private bool lastHitHadCutIn;
    private int pitchesThrown;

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
        StoryState.Storage.SetValue(resultVariable, false);

        phase = Phase.Waiting;
        phaseTimer = pitchDelay;
        ShowPitchesLeft();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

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
                AudioManager.Instance.PlaySfx("bark");

                if (readyPopupPrefab != null)
                    Instantiate(readyPopupPrefab, pitchPoint.position + (Vector3)readyWorldOffset, Quaternion.identity).Show("READY!", readyDuration);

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
        pitchesThrown++;
        ShowPitchesLeft();
    }

    private void ShowPitchesLeft()
    {
        if (pitchesLeftText != null)
            pitchesLeftText.text = ": " + Mathf.Max(0, totalPitches - pitchesThrown);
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
            ApplyHit(perfect, "PERFECT", true, perfectCameraShake);
        else if (charge >= excellent.minimumCharge)
            ApplyHit(excellent, "EXCELLENT", true, excellentCameraShake);
        else if (charge >= great.minimumCharge)
            ApplyHit(great, "GREAT", true, regularCameraShake);
        else if (charge >= good.minimumCharge)
            ApplyHit(good, "GOOD", false, regularCameraShake);
        else
            ApplyHit(ok, "OK", false, regularCameraShake);
    }

    private void ApplyHit(
        HitSettings settings,
        string label,
        bool strongHit,
        float shakeStrength)
    {
        currentBall.Hit(
            settings.horizontalSpeed,
            settings.liftSpeed,
            fieldGround.position.y);

        ShowResult(label, settings.color);

        if (!string.IsNullOrEmpty(settings.sound))
            AudioManager.Instance.PlaySfx(settings.sound);

        bool playCutIn = settings.showCutIn && !lastHitHadCutIn;
        lastHitHadCutIn = playCutIn;

        if (playCutIn)
        {
            AudioManager.Instance.PlaySfx("superpositive");

            if (cutInAnimation != null)
                cutInAnimation.Play();
        }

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

        ShowResult("MISS", missColor);
        lastHitHadCutIn = false;
        AudioManager.Instance.PlaySfx("badchoice");
        RecordPitch(false);
    }

    // yarn winnn state for story graa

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

        StoryState.Storage.SetValue(resultVariable, won);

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

    private void ShowResult(string label, Color color)
    {
        if (resultPopupPrefab == null)
            return;

        float angle = Random.Range(0f, Mathf.PI);
        Vector3 scatter = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(popupScatter * 0.5f, popupScatter);
        Vector3 position = player.transform.position + Vector3.up * resultWorldHeight + scatter;

        Instantiate(resultPopupPrefab, position, Quaternion.identity).Show(label, popupDuration, color);
    }
}
