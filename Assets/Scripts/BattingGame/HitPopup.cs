using TMPro;
using UnityEngine;

public class HitPopup : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField, Min(0.01f)] private float lifetime = 0.8f;
    [SerializeField, Min(0f)] private float riseDistance = 1f;
    [SerializeField, Min(0.01f)] private float popTime = 0.25f;
    [SerializeField, Min(0.01f)] private float fadeTime = 0.3f;

    private Vector3 startPosition;
    private Vector3 startScale;
    private float age;

    //ugghh sexy gyat animationsss 
    public void Show(string label, float duration = 0f)
    {
        if (text == null)
            text = GetComponentInChildren<TMP_Text>();

        text.text = label;

        if (duration > 0f)
            lifetime = duration;
    }

    public void Show(string label, float duration, Color color)
    {
        Show(label, duration);
        text.color = color;
    }

    private void Start()
    {
        startPosition = transform.position;
        startScale = transform.localScale;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / lifetime);

        transform.position = startPosition + Vector3.up * (riseDistance * (1f - (1f - t) * (1f - t)));

        float pop = Mathf.Clamp01(age / popTime) - 1f;
        transform.localScale = startScale * (1f + 2.70158f * pop * pop * pop + 1.70158f * pop * pop);

        text.alpha = Mathf.Clamp01((lifetime - age) / fadeTime);

        if (age >= lifetime)
            Destroy(gameObject);
    }
}
