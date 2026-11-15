using UnityEngine;

public class CatchGameManager : MonoBehaviour
{
    public CatchGamePlayer player;
    public CatchGameSpawner spawner;

    [Header("Popup Images")]
    public Texture2D catchImage;
    public Texture2D missImage;
    public Vector2 imageSize = new Vector2(160f, 80f);
    public float popupDuration = 0.8f;

    public int Score { get; private set; }
    public bool IsPlaying { get; private set; }

    private Camera gameCamera;
    private Texture2D currentImage;
    private float messageTimer;
    private Vector2 messageOffset;

    void Start()
    {
        // Automatically find the game objects if needed.
        if (player == null)
            player = FindFirstObjectByType<CatchGamePlayer>();

        if (spawner == null)
            spawner = FindFirstObjectByType<CatchGameSpawner>();

        gameCamera = Camera.main;

        if (player == null || spawner == null || gameCamera == null)
        {
            Debug.LogError("Player, Spawner, or Main Camera is missing.");
            return;
        }

        player.gameManager = this;
        spawner.gameManager = this;
        spawner.player = player;

        player.ResetPlayer();
        spawner.ResetSpawner();

        IsPlaying = true;
    }

    void Update()
    {
        if (messageTimer > 0f)
            messageTimer -= Time.deltaTime;
    }

    public void RecordCatch()
    {
        if (!IsPlaying)
            return;

        Score++;
        ShowImage(catchImage);
    }

    public void RecordMiss()
    {
        if (!IsPlaying)
            return;

        ShowImage(missImage);
    }

    void ShowImage(Texture2D image)
    {
        currentImage = image;
        messageTimer = popupDuration;

        // Pick a position in the upper half of a circle.
        float angle = Random.Range(0f, 180f) * Mathf.Deg2Rad;
        float distance = Random.Range(60f, 100f);

        messageOffset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
    }

    void OnGUI()
    {
        if (messageTimer <= 0f || currentImage == null || player == null || gameCamera == null)
            return;

        Vector3 screenPosition = gameCamera.WorldToScreenPoint(player.transform.position + Vector3.up);

        if (screenPosition.z <= 0f)
            return;

        float x = screenPosition.x + messageOffset.x;

        // GUI coordinates start at the top of the screen.
        float y = Screen.height - screenPosition.y - messageOffset.y;

        Rect imageRect = new Rect(x - imageSize.x / 2f, y - imageSize.y / 2f, imageSize.x, imageSize.y);

        GUI.DrawTexture(imageRect, currentImage, ScaleMode.ScaleToFit, true);
    }
}