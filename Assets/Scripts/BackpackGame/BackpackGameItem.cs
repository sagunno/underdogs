using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
public class BackpackgameItem : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public bool IsDragging { get; private set; }

    private RectTransform itemRect;
    private RectTransform parentRect;
    private CanvasGroup canvasGroup;

    private Vector2 startingPosition;
    private Vector2 pointerOffset;
    private bool originalBlocksRaycasts;

    private void Awake()
    {
        itemRect = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        parentRect = transform.parent as RectTransform;
    }

    // Store the starting spot and let the backpack receive the drop.
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            parentRect == null)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, eventData.pressEventCamera,
                out Vector2 pointerPosition))
        {
            return;
        }

        startingPosition = itemRect.anchoredPosition;
        pointerOffset = startingPosition - pointerPosition;

        originalBlocksRaycasts = canvasGroup.blocksRaycasts;
        canvasGroup.blocksRaycasts = false;
        IsDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsDragging)
            return;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, eventData.pressEventCamera,
                out Vector2 pointerPosition))
        {
            itemRect.anchoredPosition = pointerPosition + pointerOffset;
        }
    }

    // If the backpack didn't accept the item, put it back.
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!IsDragging)
            return;

        itemRect.anchoredPosition = startingPosition;
        StopDragging();
    }

    public void Pack()
    {
        StopDragging();
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        // Restore an interrupted drag if this item is disabled mid-drag.
        if (!IsDragging)
            return;

        itemRect.anchoredPosition = startingPosition;
        StopDragging();
    }

    private void StopDragging()
    {
        IsDragging = false;
        canvasGroup.blocksRaycasts = originalBlocksRaycasts;
    }
}