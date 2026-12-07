using System.Collections;
using UnityEngine;

public class EventAnnouncer : MonoBehaviour
{
    [SerializeField] private RectTransform banner;
    [SerializeField, Min(0f)] private float enterDelay = 1f;
    [SerializeField, Min(0.01f)] private float dropTime = 0.9f;
    [SerializeField, Min(0f)] private float exitDelay = 2f;
    [SerializeField, Min(0.01f)] private float leaveTime = 0.5f;
    [SerializeField] private float gapFromTop = 20f;

    private float hiddenY;
    private float shownY;
    private bool started;
    private bool done;

    // A minigame can hide this object mid-banner, which kills the coroutine.
    // When it comes back, just slide the banner away so it never gets stuck.
    private void OnEnable()
    {
        if (started && !done)
            StartCoroutine(LeaveNow());
    }

    private void Start()
    {
        if (banner == null)
            banner = (RectTransform)transform;

        banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 1f);
        banner.pivot = new Vector2(0.5f, 1f);

        hiddenY = banner.rect.height * banner.localScale.y;
        shownY = -gapFromTop;
        SetY(hiddenY);

        started = true;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        yield return new WaitForSeconds(enterDelay);
        yield return Slide(hiddenY, shownY, dropTime, true);
        yield return new WaitForSeconds(exitDelay);
        yield return Slide(shownY, hiddenY, leaveTime, false);
        done = true;
    }

    private IEnumerator LeaveNow()
    {
        yield return Slide(banner.anchoredPosition.y, hiddenY, leaveTime, false);
        done = true;
    }

    private IEnumerator Slide(float from, float to, float seconds, bool bounce)
    {
        bool landed = false;

        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            float progress = time / seconds;
            float eased = bounce ? EaseOutBounce(progress) : progress * progress;

            SetY(Mathf.LerpUnclamped(from, to, eased));

            if (bounce && !landed && progress >= 1f / 2.75f)
            {
                landed = true;
                AudioManager.Instance.PlaySfx("textboxclick");
            }

            yield return null;
        }

        SetY(to);
    }

    private void SetY(float y)
    {
        banner.anchoredPosition = new Vector2(0f, y);
    }

    private static float EaseOutBounce(float x)
    {
        if (x < 1f / 2.75f)
            return 7.5625f * x * x;

        if (x < 2f / 2.75f)
        {
            x -= 1.5f / 2.75f;
            return 7.5625f * x * x + 0.75f;
        }

        if (x < 2.5f / 2.75f)
        {
            x -= 2.25f / 2.75f;
            return 7.5625f * x * x + 0.9375f;
        }

        x -= 2.625f / 2.75f;
        return 7.5625f * x * x + 0.984375f;
    }
}
