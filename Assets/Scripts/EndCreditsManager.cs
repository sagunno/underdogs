using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// scrolls camera downnnn manager time
public class EndCreditsManager : MonoBehaviour
{
    [Header("Scrolling")]
    [SerializeField] private Camera scrollCamera;
    [SerializeField, Min(0f)] private float scrollSpeed = 1f;
    [SerializeField, Min(0f)] private float startDelay = 2f;
    [SerializeField] private Transform stopPoint;
    [SerializeField, Min(0f)] private float endDelay = 0.5f;

    [Header("Ending text")]
    [SerializeField] private TMP_Text endingText;

    [Header("Ending photo")]
    [SerializeField] private SpriteRenderer photoRenderer;
    [SerializeField] private Sprite[] endingPhotos = new Sprite[4];

    [Header("Music")]
    [SerializeField] private string musicId = "endcredit";
    [SerializeField, Min(0f)] private float musicFadeIn = 3f;

    [Header("Thank you text")]
    [SerializeField] private RectTransform thankYou;
    [SerializeField, Min(0f)] private float slideDistance = 650f;
    [SerializeField, Min(0.01f)] private float thankYouSlideTime = 1f;
    [SerializeField, Min(0.01f)] private float shakeTime = 0.5f;
    [SerializeField] private float shakeDistance = 12f;
    [SerializeField] private float shakeCount = 4f;

    [Header("Skip")]
    [SerializeField] private CanvasGroup skipText;
    [SerializeField] private CanvasGroup blackout;
    [SerializeField] private string titleScene = "Title";
    [SerializeField, Min(0f)] private float skipFadeTime = 0.4f;
    [SerializeField, Min(0f)] private float confirmWindow = 3f;
    [SerializeField, Min(0f)] private float blackoutTime = 2f;


    [Header("Testing/LEAVE AT ZERO FOR BUILD, number = ending test")]
    [SerializeField, Range(0, 4)] private int testEnding;

    private float timer;
    private bool skipPrompted;
    private bool leaving;
    private Vector2 thankYouRest;

    private void Start()
    {
        if (scrollCamera == null)
            scrollCamera = Camera.main;

        int ending = testEnding > 0 ? testEnding : GetEnding();

        if (endingText != null)
            endingText.text = "Ending " + ending;

        Sprite photo = ending - 1 < endingPhotos.Length ? endingPhotos[ending - 1] : null;

        if (photoRenderer != null)
            photoRenderer.sprite = photo;

        if (thankYou != null)
        {
            thankYouRest = thankYou.anchoredPosition;
            thankYou.anchoredPosition = thankYouRest + Vector2.down * slideDistance;
        }

        if (skipText != null)
            skipText.alpha = 0f;

        if (blackout != null)
        {
            blackout.alpha = 0f;
            blackout.blocksRaycasts = false;
        }

        AudioManager.Instance.PlayMusic(musicId, musicFadeIn);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (!leaving && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (skipPrompted)
            {
                StopAllCoroutines();
                StartCoroutine(LeaveToTitle());
            }
            else
            {
                StartCoroutine(ShowSkipPrompt());
            }
        }

        if (scrollCamera == null)
            return;

        timer += Time.deltaTime;
        if (timer < startDelay)
            return;

        Transform cam = scrollCamera.transform;

        if (stopPoint != null && cam.position.y <= stopPoint.position.y)
        {
            if (!leaving)
            {
                StopAllCoroutines();
                StartCoroutine(FinishCredits());
            }

            return;
        }

        cam.position += Vector3.down * scrollSpeed * Time.deltaTime;
    }

    private IEnumerator ShowSkipPrompt()
    {
        skipPrompted = true;

        yield return Fade(skipText, 1f, skipFadeTime);
        yield return new WaitForSeconds(confirmWindow);
        yield return Fade(skipText, 0f, skipFadeTime);

        skipPrompted = false;
    }

    private IEnumerator FinishCredits()
    {
        leaving = true;

        if (skipText != null)
            skipText.alpha = 0f;

        yield return PlayThankYou();
        yield return new WaitForSeconds(endDelay);
        yield return LeaveToTitle();
    }

    private IEnumerator PlayThankYou()
    {
        if (thankYou == null)
            yield break;

        Vector2 start = thankYou.anchoredPosition;

        for (float time = 0f; time < thankYouSlideTime; time += Time.deltaTime)
        {
            float progress = time / thankYouSlideTime;
            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            thankYou.anchoredPosition = Vector2.LerpUnclamped(start, thankYouRest, eased);
            yield return null;
        }

        thankYou.anchoredPosition = thankYouRest;

        for (float time = 0f; time < shakeTime; time += Time.deltaTime)
        {
            float progress = time / shakeTime;
            float offset = Mathf.Sin(progress * shakeCount * 2f * Mathf.PI) * shakeDistance * (1f - progress);
            thankYou.anchoredPosition = thankYouRest + Vector2.up * offset;
            yield return null;
        }

        thankYou.anchoredPosition = thankYouRest;
    }

    private IEnumerator LeaveToTitle()
    {
        leaving = true;

        AudioManager.Instance.StopMusic(blackoutTime);
        yield return Fade(blackout, 1f, blackoutTime);

        SceneManager.LoadScene(titleScene);
    }

    private IEnumerator Fade(CanvasGroup group, float target, float seconds)
    {
        if (group == null)
            yield break;

        float start = group.alpha;

        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, time / seconds);
            yield return null;
        }

        group.alpha = target;
    }

    // gets the edning based on firend score and skill score so it can 
    // ouuugghh i love ternary operatorssss
    private int GetEnding()
    {
        StoryState.Storage.TryGetValue("$friendScore", out float friend);
        StoryState.Storage.TryGetValue("$skillScore", out float skill);

        if (friend >= 7f)
            return skill >= 7f ? 4 : 3;

        return skill >= 7f ? 2 : 1;
    }
}
