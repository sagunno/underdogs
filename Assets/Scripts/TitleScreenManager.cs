using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TitleScreenManager : MonoBehaviour
{
    [Serializable]
    public class ParallaxLayer
    {
        public Transform target;
        public float uiStrength = 15f;
        [Tooltip("max drift in world units if this is a normal sprite.")]
        public float worldStrength = 0.15f;
    }

    [SerializeField] private string musicId = "maintheme";

    [Header("Floating title")]
    [SerializeField] private Transform titleImage;
    [SerializeField] private float uiDistance = 12f;
    [SerializeField] private float worldDistance = 0.1f;
    [SerializeField] private float floatPeriod = 4f;

    [Header("Mouse look (parallax)")]
    [Tooltip("Things that shift slightly as the mouse moves. Leave the buttons OUT of this list.")]
    [SerializeField] private ParallaxLayer[] layers;
    [Tooltip("Higher = snappier, lower = floatier")]
    [SerializeField] private float followSpeed = 4f;
    [Tooltip("Tick this to make layers move WITH the mouse instead of against it")]
    [SerializeField] private bool moveWithMouse = false;

    [Header("Sprite animation (swaps frames on a timer)")]
    [Tooltip("The sprite in the scene that gets its image swapped")]
    [SerializeField] private SpriteRenderer animatedSprite;
    [Tooltip("The frames in order. Loops back to the first one at the end")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float secondsPerFrame = 0.25f;

    private readonly Dictionary<Transform, Vector2> startAnchored = new Dictionary<Transform, Vector2>();
    private readonly Dictionary<Transform, Vector3> startLocal = new Dictionary<Transform, Vector3>();
    private Vector2 look;   // smoothed mouse offset, -1 to 1 on each axis
    private int frameIndex;
    private float frameTimer;

    private void Start()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMusic(musicId, 0f);   // 0 = no fade, starts instantly

        if (frames != null && frames.Length > 0)
            SetFrame(frames[0]);

        Remember(titleImage);
        if (layers != null)
        {
            foreach (ParallaxLayer layer in layers)
                if (layer != null) Remember(layer.target);
        }
    }

    private void Remember(Transform t)
    {
        if (t == null || startLocal.ContainsKey(t))
            return;

        startLocal[t] = t.localPosition;
        RectTransform rect = t as RectTransform;
        startAnchored[t] = rect != null ? rect.anchoredPosition : Vector2.zero;
    }

    private void Update()
    {
        // mouse position as -1..1 from the center of the screen
        Vector2 target = Vector2.zero;
        if (Mouse.current != null)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            Vector2 half = new Vector2(Screen.width, Screen.height) * 0.5f;
            target = new Vector2(
                Mathf.Clamp((mouse.x - half.x) / Mathf.Max(1f, half.x), -1f, 1f),
                Mathf.Clamp((mouse.y - half.y) / Mathf.Max(1f, half.y), -1f, 1f));
        }

        look = Vector2.Lerp(look, target, 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));

        //sine wave for the floating title!!!
        float wave = Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / Mathf.Max(0.1f, floatPeriod)));
        float direction = moveWithMouse ? 1f : -1f;

        bool titleHandled = false;

        if (layers != null)
        {
            foreach (ParallaxLayer layer in layers)
            {
                if (layer == null || layer.target == null)
                    continue;

                bool isUI = layer.target is RectTransform;
                Vector2 shift = look * direction * (isUI ? layer.uiStrength : layer.worldStrength);

                float bob = 0f;
                if (layer.target == titleImage)
                {
                    bob = wave * (isUI ? uiDistance : worldDistance);
                    titleHandled = true;
                }

                Place(layer.target, shift + Vector2.up * bob);
            }
        }

        if (!titleHandled && titleImage != null)
        {
            bool isUI = titleImage is RectTransform;
            Place(titleImage, Vector2.up * (wave * (isUI ? uiDistance : worldDistance)));
        }

        AnimateFrames();
    }

    // yayyy
    private void AnimateFrames()
    {
        if (frames == null || frames.Length < 2)
            return;

        float interval = Mathf.Max(0.02f, secondsPerFrame);
        frameTimer += Time.unscaledDeltaTime;

        if (frameTimer < interval)
            return;

        frameTimer -= interval;
        frameIndex = (frameIndex + 1) % frames.Length;
        SetFrame(frames[frameIndex]);
    }

    private void SetFrame(Sprite sprite)
    {
        if (animatedSprite != null)
            animatedSprite.sprite = sprite;
    }

    private void Place(Transform t, Vector2 offset)
    {
        if (!startLocal.ContainsKey(t))
            return;

        RectTransform rect = t as RectTransform;
        if (rect != null)
            rect.anchoredPosition = startAnchored[t] + offset;
        else
            t.localPosition = startLocal[t] + (Vector3)offset;
    }
}
