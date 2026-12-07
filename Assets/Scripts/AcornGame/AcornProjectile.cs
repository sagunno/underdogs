using System;
using System.Collections;
using UnityEngine;

public class AcornProjectile : MonoBehaviour
{
    [Header("Pitch")]
    [SerializeField, Min(0.01f)] private float flightTime;
    [SerializeField, Min(0f)] private float arcHeight;
    [SerializeField, Min(0.01f)] private float farScale;
    [SerializeField, Min(0f)] private float pitchSpread;

    [Header("Hit")]
    [SerializeField, Min(0.01f)] private float hitFlightTime;
    [SerializeField] private Vector2 hitSpeedRange = new Vector2(5f, 10f);
    [SerializeField] private Vector2 hitHeightRange = new Vector2(0.5f, 1f);

    [Header("Miss")]
    [SerializeField, Min(0.01f)] private float dropTime;
    [SerializeField, Min(0.01f)] private float rollTime;
    [SerializeField, Min(0f)] private float rollDistance;

    public void Launch(BenjiAcornAI benji, Action onFinished)
    {
        StartCoroutine(Fly(benji, onFinished));
    }

    private IEnumerator Fly(BenjiAcornAI benji, Action onFinished)
    {
        bool willHit = benji.RollHit();
        Vector3 pitchEnd = willHit ? benji.HitPoint : benji.MissPoint;

        if (willHit)
            pitchEnd += Vector3.up * UnityEngine.Random.Range(-pitchSpread, pitchSpread);

        Vector3 startScale = transform.localScale;
        Vector3 endScale = startScale * farScale;

        yield return MoveAlongArc(
            pitchEnd, flightTime, arcHeight, endScale);

        benji.React(willHit);

        if (willHit)
        {
            // Send it back toward Spot at a different speed and height.
            float speed = UnityEngine.Random.Range(hitSpeedRange.x, hitSpeedRange.y);
            float height = UnityEngine.Random.Range(hitHeightRange.x, hitHeightRange.y);

            Vector3 hitEnd = transform.position +
                Vector3.left * (speed * hitFlightTime) + Vector3.up * 0.5f;

            yield return MoveAlongArc(hitEnd, hitFlightTime, height, endScale);
        }
        else
        {
            Vector3 ground = benji.GroundPoint;
            ground.x += UnityEngine.Random.Range(-0.3f, 0.3f);

            yield return MoveAlongArc(ground, dropTime, 0f, endScale);
            yield return Roll(ground);
        }

        onFinished?.Invoke();
        Destroy(gameObject);
    }

    private IEnumerator MoveAlongArc(
        Vector3 end, float duration, float height, Vector3 endScale)
    {
        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (!PauseMenu.IsOpen)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                transform.position = Vector3.Lerp(start, end, t) +
                    Vector3.up * (Mathf.Sin(t * Mathf.PI) * height);
                transform.localScale = Vector3.Lerp(startScale, endScale, t);
            }

            yield return null;
        }

        transform.position = end;
        transform.localScale = endScale;
    }

    private IEnumerator Roll(Vector3 start)
    {
        float direction = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        float elapsed = 0f;

        while (elapsed < rollTime)
        {
            if (!PauseMenu.IsOpen)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / rollTime);
                float slowedT = 1f - (1f - t) * (1f - t);

                transform.position = start +
                    Vector3.right * (direction * rollDistance * slowedT);
                transform.rotation = Quaternion.Euler(
                    0f, 0f, -direction * 360f * slowedT);
            }

            yield return null;
        }
    }
}