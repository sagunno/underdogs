using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class AcornGameController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private AcornProjectile acornPrefab;
    [SerializeField] private Transform throwOrigin;
    [SerializeField] private SpriteRenderer heldAcorn;
    [SerializeField] private BenjiAcornAI benji;
    [SerializeField] private AcornCounter counter;

    [Header("Throw Timing")]
    [SerializeField, Min(1)] private int totalAcorns;
    [SerializeField, Min(0f)] private float timeBetweenThrows;
    [SerializeField, Min(0.01f)] private float burstWindow;
    [SerializeField, Min(0f)] private float reloadTime;
    [SerializeField, Min(0f)] private float finishDelay = 1f;

    [Header("Held Acorn")]
    [SerializeField, Min(0f)] private float bobHeight;
    [SerializeField, Min(0f)] private float bobSpeed;

    private StoryMinigame storyMinigame;
    private int remainingAcorns;
    private int acornsInFlight;
    private int throwsInBurst;
    private float burstStart;
    private float nextThrowTime;
    private Vector3 heldStart;
    private bool finished;

    private void Start()
    {
        storyMinigame = FindAnyObjectByType<StoryMinigame>();
        remainingAcorns = totalAcorns;
        heldStart = heldAcorn.transform.localPosition;

        counter.ShowCount(remainingAcorns);
    }

    private void Update()
    {
        if (finished || PauseMenu.IsOpen || Time.timeScale <= 0f)
            return;

        // Wait for the last acorn and Benji's reaction before returning.
        if (remainingAcorns == 0 && acornsInFlight == 0 &&
            !benji.IsReacting)
        {
            finished = true;
            StartCoroutine(FinishAfterDelay());

            return;
        }

        float now = Time.time;
        bool canThrow = remainingAcorns > 0 && now >= nextThrowTime;
        heldAcorn.enabled = canThrow;

        if (!canThrow)
            return;

        heldAcorn.transform.localPosition =
            heldStart + Vector3.up * (Mathf.Sin(now * bobSpeed) * bobHeight);

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            ThrowAcorn(now);
    }

    private void ThrowAcorn(float now)
    {
        if (throwsInBurst == 0 || now - burstStart > burstWindow)
        {
            burstStart = now;
            throwsInBurst = 0;
        }

        throwsInBurst++;
        nextThrowTime = now + timeBetweenThrows;

        if (throwsInBurst == 3)
        {
            nextThrowTime = now + Mathf.Max(reloadTime, timeBetweenThrows);
            throwsInBurst = 0;
        }

        remainingAcorns--;
        acornsInFlight++;
        counter.ShowCount(remainingAcorns);
        heldAcorn.enabled = false;

        AcornProjectile acorn = Instantiate(
            acornPrefab, throwOrigin.position, Quaternion.identity, transform);

        acorn.Launch(benji, OnAcornFinished);
    }

    private IEnumerator FinishAfterDelay()
    {
        yield return new WaitForSeconds(finishDelay);

        if (storyMinigame != null)
            storyMinigame.FinishMinigame(true);
    }

    private void OnAcornFinished()
    {
        acornsInFlight--;
    }
}