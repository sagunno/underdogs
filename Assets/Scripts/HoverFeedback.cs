using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//put this on any UI button, it grows a tiny bit while the mouse is over it so the player knows its clickable!!!
public class HoverFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("1 = normal size, 1.06 = 6% bigger!!!")]
    [SerializeField] private float hoverScale = 1.06f;
    [Tooltip("Higher = snappier, lower = floatier")]
    [SerializeField] private float speed = 12f;

    private Vector3 baseScale;
    private Selectable selectable;
    private float current = 1f;   // size right now, as a multiplier
    private float target = 1f;    // size we are easing toward

    private void Awake()
    {
        baseScale = transform.localScale;
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // a greyed out button shouldnt be clickable lowkey
        if (selectable != null && !selectable.interactable)
            return;

        target = hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        target = 1f;
    }

    private void Update()
    {
        if (Mathf.Approximately(current, target))
            return;

        // unscaled time so it still works while the pause menu has time stopped
        current = Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));

        if (Mathf.Abs(current - target) < 0.0005f)
            current = target;

        transform.localScale = baseScale * current;
    }

    // if the button gets hidden while hovered, it comes back normal size!!!
    private void OnDisable()
    {
        current = 1f;
        target = 1f;
        transform.localScale = baseScale;
    }
}
