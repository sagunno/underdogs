using UnityEngine;

// gives tmp idle anims!!!!
public class TextSway : MonoBehaviour
{
    [Header("Tilt")]
    [SerializeField] private float tiltDegrees = 3f;
    [SerializeField] private float tiltPeriod = 3f;

    [Header("Float")]
    [SerializeField] private float floatDistance = 6f;
    [SerializeField] private float floatPeriod = 2.5f;

    [Tooltip("just in case i have multiple in here, idk doe")]
    [SerializeField] private bool randomStart = true;

    private RectTransform rect;
    private Vector2 startAnchored;
    private Vector3 startLocal;
    private Quaternion startRotation;
    private float offset;

    private void OnEnable()
    {
        rect = transform as RectTransform;
        startAnchored = rect != null ? rect.anchoredPosition : Vector2.zero;
        startLocal = transform.localPosition;
        startRotation = transform.localRotation;
        offset = randomStart ? Random.value * 10f : 0f;
    }

    private void Update()
    {
        float time = Time.unscaledTime + offset;
        float tilt = Mathf.Sin(time * (Mathf.PI * 2f / Mathf.Max(0.1f, tiltPeriod))) * tiltDegrees;
        float bob = Mathf.Sin(time * (Mathf.PI * 2f / Mathf.Max(0.1f, floatPeriod))) * floatDistance;

        transform.localRotation = startRotation * Quaternion.Euler(0f, 0f, tilt);

        if (rect != null)
            rect.anchoredPosition = startAnchored + Vector2.up * bob;
        else
            transform.localPosition = startLocal + Vector3.up * bob;
    }
}