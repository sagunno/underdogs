using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PantsGameController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Image timerFill;
    [SerializeField, Min(0.1f)] private float timeLimit = 5f;

    [Header("Pants Layers")]
    [SerializeField] private Transform top;
    [SerializeField] private Transform middle;
    [SerializeField] private Transform bottom;
    [SerializeField] private BoxCollider2D grabZone;
    [SerializeField] private Transform pullTarget;

    [Header("Pull Feel")]
    [SerializeField, Min(0.01f)] private float pullSpeed = 2f;
    [SerializeField, Min(0.01f)] private float fallSpeed = 5f;
    [SerializeField, Min(0f)] private float middleTravel = 1f;
    [SerializeField, Min(0f)] private float bottomTravel = 1f;

    [Header("Hover Feedback")]
    [SerializeField, Min(1f)] private float hoverScale = 1.05f;
    [SerializeField, Min(0.1f)] private float hoverSpeed = 12f;

    [Header("Base Animation")]
    [SerializeField] private SpriteRenderer baseRenderer;
    [SerializeField] private Sprite frameOne;
    [SerializeField] private Sprite frameTwo;
    [SerializeField, Min(0.1f)] private float startingFrameRate = 1f;
    [SerializeField, Min(0.1f)] private float endingFrameRate = 5f;
    [SerializeField, Min(1f)] private float slipSpeedMultiplier = 2f;

    [Header("White Fade")]
    [SerializeField] private Image whiteFade;
    [SerializeField, Min(0.01f)] private float successFadeTime = 0.15f;
    [SerializeField, Min(0.01f)] private float failureFadeTime = 0.8f;

    private StoryMinigame storyMinigame;
    private Plane dragPlane;
    private Vector3 topStart;
    private Vector3 middleStart;
    private Vector3 bottomStart;
    private Vector3 topScale;
    private Vector3 middleScale;
    private Vector3 bottomScale;
    private float hoverCurrent = 1f;

    private float remainingTime;
    private float pullDistance;
    private float raisedDistance;
    private float grabOffsetY;
    private float animationPhase;

    private bool grabbed;
    private bool falling;
    private bool hasSlipped;
    private bool finished;

    // Record where the pants start and how far the waistband must travel.
    private void Start()
    {
        storyMinigame = FindAnyObjectByType<StoryMinigame>();

        if (gameCamera == null || top == null || middle == null ||
            bottom == null || grabZone == null || pullTarget == null)
        {
            Debug.LogError(
                "Pants Game: Assign Game Camera, Top, Middle, Bottom, Grab Zone, and Pull Target.",
                this);
            StartCoroutine(Finish(false));
            return;
        }

        topStart = top.position;
        middleStart = middle.position;
        bottomStart = bottom.position;
        topScale = top.localScale;
        middleScale = middle.localScale;
        bottomScale = bottom.localScale;

        Vector3 grabCenter = grabZone.transform.TransformPoint(grabZone.offset);
        dragPlane = new Plane(Vector3.forward, grabCenter);
        pullDistance = pullTarget.position.y - grabCenter.y;

        remainingTime = timeLimit;

        if (timerFill != null)
            timerFill.fillAmount = 1f;

        if (whiteFade != null)
        {
            whiteFade.color = new Color(1f, 1f, 1f, 0f);
            whiteFade.raycastTarget = false;
        }

        if (baseRenderer != null && frameOne != null)
            baseRenderer.sprite = frameOne;

        if (pullDistance <= 0f)
        {
            Debug.LogError(
                "Pants Game: Put Pull Target above the center of Grab Zone.",
                this);
            StartCoroutine(Finish(false));
        }
    }

    // Run the countdown, the drag, and the two-frame animation.
    private void Update()
    {
        if (finished || PauseMenu.IsOpen || Time.timeScale <= 0f)
            return;

        float dt = Time.deltaTime;
        remainingTime = Mathf.Max(0f, remainingTime - dt);
        float timeFraction = remainingTime / timeLimit;

        if (timerFill != null)
            timerFill.fillAmount = timeFraction;

        if (remainingTime <= 0f)
        {
            StartCoroutine(Finish(false));
            return;
        }

        UpdatePull(dt);
        UpdateHover(dt);
        AnimateBase(dt, timeFraction);

        if (grabbed && raisedDistance >= pullDistance - 0.001f)
        {
            MoveLayers(pullDistance);
            StartCoroutine(Finish(true));
        }
    }

    // Pull at a limited speed. The grab box moves with the waistband.
    private void UpdatePull(float dt)
    {
        if (falling)
        {
            MoveLayers(Mathf.MoveTowards(raisedDistance, 0f, fallSpeed * dt));
            falling = raisedDistance > 0f;
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || !TryGetMousePoint(mouse, out Vector3 point))
        {
            if (grabbed)
                Slip();

            return;
        }

        bool insideZone = IsInsideGrabZone(point);

        if (!grabbed)
        {
            if (!mouse.leftButton.wasPressedThisFrame || !insideZone)
                return;

            grabbed = true;
            AudioManager.Instance.PlaySfx("rustle");
            grabOffsetY = point.y - top.position.y;
        }

        if (!mouse.leftButton.isPressed || !insideZone)
        {
            Slip();
            return;
        }

        float desiredDistance = Mathf.Clamp(
            point.y - grabOffsetY - topStart.y, 0f, pullDistance);

        MoveLayers(Mathf.MoveTowards(
            raisedDistance, desiredDistance, pullSpeed * dt));
    }

    // feedbaccckkk hoverr graa
    private void UpdateHover(float dt)
    {
        Mouse mouse = Mouse.current;
        bool hovered = grabbed;

        if (!hovered && !falling && mouse != null && TryGetMousePoint(mouse, out Vector3 point))
            hovered = IsInsideGrabZone(point);

        float target = hovered ? hoverScale : 1f;
        hoverCurrent = Mathf.Lerp(hoverCurrent, target, 1f - Mathf.Exp(-hoverSpeed * dt));

        top.localScale = topScale * hoverCurrent;
        middle.localScale = middleScale * hoverCurrent;
        bottom.localScale = bottomScale * hoverCurrent;
    }

    private void Slip()
    {
        grabbed = false;
        falling = true;
        hasSlipped = true;
    }

    private void MoveLayers(float distance)
    {
        raisedDistance = distance;
        top.position = topStart + Vector3.up * distance;
        middle.position = middleStart + Vector3.up * (distance * middleTravel);
        bottom.position = bottomStart + Vector3.up * (distance * bottomTravel);
    }

    //ughhh
    private bool TryGetMousePoint(Mouse mouse, out Vector3 point)
    {
        Vector2 screenPoint = mouse.position.ReadValue();

        if (gameCamera.pixelRect.Contains(screenPoint))
        {
            Ray ray = gameCamera.ScreenPointToRay(screenPoint);

            if (dragPlane.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }
        }

        point = Vector3.zero;
        return false;
    }

    private bool IsInsideGrabZone(Vector3 point)
    {
        Vector2 localPoint = grabZone.transform.InverseTransformPoint(point);
        Vector2 offset = localPoint - grabZone.offset;
        Vector2 halfSize = grabZone.size * 0.5f;

        return Mathf.Abs(offset.x) <= halfSize.x &&
               Mathf.Abs(offset.y) <= halfSize.y;
    }

    // Flip faster as time runs out. The first slip doubles the rate.
    private void AnimateBase(float dt, float timeFraction)
    {
        if (baseRenderer == null || frameOne == null || frameTwo == null)
            return;

        float frameRate = Mathf.Lerp(
            startingFrameRate, endingFrameRate, 1f - timeFraction);

        if (hasSlipped)
            frameRate *= slipSpeedMultiplier;

        animationPhase = Mathf.Repeat(animationPhase + dt * frameRate, 2f);
        baseRenderer.sprite = animationPhase < 1f ? frameOne : frameTwo;
    }

    // Finish the fade before handing the result back to the story.
    private IEnumerator Finish(bool success)
    {
        finished = true;

        if (whiteFade != null)
        {
            float duration = Mathf.Max(
                0.01f, success ? successFadeTime : failureFadeTime);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (!PauseMenu.IsOpen)
                {
                    elapsed += Time.deltaTime;
                    float alpha = Mathf.Clamp01(elapsed / duration);
                    whiteFade.color = new Color(1f, 1f, 1f, alpha);
                }

                yield return null;
            }
        }

        if (storyMinigame != null)
        {
            StoryState.Storage.SetValue("$pantsGameWon", success);
            storyMinigame.FinishMinigame(success);
        }
    }
}