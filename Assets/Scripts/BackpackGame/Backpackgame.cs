using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Backpackgame : MonoBehaviour
{
    [Header("Scene References")]
    [SerializeField] private Camera gameCamera;
    [SerializeField] private Collider2D backpackDropZone;
    [SerializeField] private Collider2D[] itemColliders;

    [Header("Return to Story")]
    [SerializeField] private StoryMinigame storyMinigame;
    [SerializeField] private string returnSceneName;

    private readonly List<Collider2D> unpackedItems = new List<Collider2D>();

    private Collider2D draggedItem;
    private Vector3 startingPosition;
    private Vector3 grabOffset;
    private Plane dragPlane;
    private bool finished;

    // Collect the scene items that need to be packed.
    private void Awake()
    {
        if (gameCamera == null)
            gameCamera = Camera.main;

        if (backpackDropZone == null)
            backpackDropZone = GetComponent<Collider2D>();

        if (itemColliders != null)
        {
            foreach (Collider2D item in itemColliders)
            {
                if (item != null && item != backpackDropZone &&
                    !unpackedItems.Contains(item))
                {
                    unpackedItems.Add(item);
                }
            }
        }

        if (gameCamera == null || backpackDropZone == null ||
            unpackedItems.Count == 0)
        {
            Debug.LogError(
                "Assign a camera, backpack drop zone, and items to pack.", this);
            enabled = false;
        }
    }

    // Handle picking up, moving, and releasing an item.
    private void Update()
    {
        if (finished)
            return;

        Mouse mouse = Mouse.current;

        if (mouse == null)
        {
            ReturnDraggedItem();
            return;
        }

        Vector2 screenPosition = mouse.position.ReadValue();

        if (draggedItem == null && mouse.leftButton.wasPressedThisFrame)
            TryPickUp(screenPosition);

        if (draggedItem == null)
            return;

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            ReleaseItem(screenPosition);
        }
        else if (mouse.leftButton.isPressed)
        {
            if (TryGetWorldPoint(screenPosition, dragPlane, out Vector3 point))
                draggedItem.transform.position = point + grabOffset;
        }
        else
        {
            ReturnDraggedItem();
        }
    }

    private void TryPickUp(Vector2 screenPosition)
    {
        foreach (Collider2D item in unpackedItems)
        {
            Plane itemPlane = new Plane(Vector3.forward, item.transform.position);

            if (!TryGetWorldPoint(screenPosition, itemPlane, out Vector3 point) ||
                !item.OverlapPoint(point))
            {
                continue;
            }

            draggedItem = item;
            startingPosition = item.transform.position;
            grabOffset = startingPosition - point;
            dragPlane = itemPlane;
            return;
        }
    }

    // Check the mouse position against the backpack when the button is released.
    private void ReleaseItem(Vector2 screenPosition)
    {
        Plane backpackPlane =
            new Plane(Vector3.forward, backpackDropZone.transform.position);

        if (!TryGetWorldPoint(screenPosition, backpackPlane, out Vector3 point) ||
            !backpackDropZone.OverlapPoint(point))
        {
            ReturnDraggedItem();
            return;
        }

        Collider2D packedItem = draggedItem;
        draggedItem = null;
        unpackedItems.Remove(packedItem);
        packedItem.gameObject.SetActive(false);

        if (unpackedItems.Count == 0)
            FinishGame();
    }

    private bool TryGetWorldPoint(
        Vector2 screenPosition, Plane plane, out Vector3 point)
    {
        Ray ray = gameCamera.ScreenPointToRay(screenPosition);

        if (plane.Raycast(ray, out float distance))
        {
            point = ray.GetPoint(distance);
            return true;
        }

        point = default;
        return false;
    }

    private void ReturnDraggedItem()
    {
        if (draggedItem == null)
            return;

        draggedItem.transform.position = startingPosition;
        draggedItem = null;
    }

    private void OnDisable()
    {
        ReturnDraggedItem();
    }

    // Return through the story system or load a scene for standalone testing.
    private void FinishGame()
    {
        finished = true;

        // The story scene is still loaded while the backpack scene is open.
        StoryMinigame story = FindFirstObjectByType<StoryMinigame>();

        if (story == null)
        {
            Debug.LogError("Launch the backpack minigame from Yarn with play_minigame.", this);
            return;
        }

        story.FinishMinigame(true);
    }
}