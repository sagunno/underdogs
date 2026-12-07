using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CutInAnimation : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0.01f)] private float frameTime = 0.04f;
    [SerializeField, Min(0f)] private float holdTime = 0.25f;

    private Coroutine playing;

    private void Awake()
    {
        if (image == null)
            image = GetComponent<Image>();

        image.enabled = false;
    }

    //play frames forward, hold the last one, then REVERSE THAT SHI JONNN
    public void Play()
    {
        if (frames == null || frames.Length == 0)
            return;

        if (playing != null)
            StopCoroutine(playing);

        playing = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        image.enabled = true;

        for (int i = 0; i < frames.Length; i++)
        {
            image.sprite = frames[i];
            yield return new WaitForSeconds(frameTime);
        }

        yield return new WaitForSeconds(holdTime);

        for (int i = frames.Length - 2; i >= 0; i--)
        {
            image.sprite = frames[i];
            yield return new WaitForSeconds(frameTime);
        }

        image.enabled = false;
        playing = null;
    }
}
