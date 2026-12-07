using System.Collections;
using UnityEngine;
using UnityEngine.UI;

//MINIAME FADE OUT FROM RUNNING GIHGAHIOAGHJKLASGJKLSGADGAJKLAGJKL
public class ScreenWhite : MonoBehaviour
{
    private static ScreenWhite instance;
    private CanvasGroup group;

    private static ScreenWhite Get()
    {
        if (instance != null)
            return instance;

        GameObject root = new GameObject("ScreenWhite", typeof(Canvas), typeof(CanvasGroup), typeof(ScreenWhite));
        DontDestroyOnLoad(root);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        GameObject imageObject = new GameObject("White", typeof(Image));
        imageObject.transform.SetParent(root.transform, false);

        Image image = imageObject.GetComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = Vector2.zero;
        image.rectTransform.offsetMax = Vector2.zero;

        instance = root.GetComponent<ScreenWhite>();
        instance.group = root.GetComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        return instance;
    }

    // Cover the screen in white instantly (call this once the game's own white fade is full).
    public static void Hold()
    {
        Get().group.alpha = 1f;
    }

    // Fade the white away. Does nothing if the screen isn't white.
    public static IEnumerator FadeOut(float seconds)
    {
        if (instance == null || instance.group.alpha <= 0f)
            yield break;

        float start = instance.group.alpha;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            elapsed += Time.unscaledDeltaTime;
            instance.group.alpha = Mathf.Lerp(start, 0f, Mathf.Clamp01(elapsed / seconds));
            yield return null;
        }

        instance.group.alpha = 0f;
    }
}
