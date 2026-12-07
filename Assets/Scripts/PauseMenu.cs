using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private string titleScene;
    [SerializeField] private DialogueRunner dialogueRunner;
    [SerializeField] private Behaviour[] disableWhilePaused = new Behaviour[0];

    private bool[] wasEnabled;
    private float previousTimeScale;
    private bool returningToTitle;

    // Shared so only one pause menu opens when two scenes are loaded.
    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        IsOpen = false;
    }

    private void Awake()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            TogglePause();
    }

    public void TogglePause()
    {
        if (returningToTitle)
            return;

        // Only the controller that opened the panel can close it
        if (wasEnabled != null)
        {
            Resume();
            return;
        }

        if (IsOpen || pausePanel == null || Time.timeScale <= 0f || StoryMinigame.IsChangingScenes)
            return;

        // A panel under a hidden story Canvas cannot appear in the minigame (minigame bug fix)
        Transform parent = pausePanel.transform.parent;
        if (parent != null && !parent.gameObject.activeInHierarchy)
            return;

        previousTimeScale = Time.timeScale;
        wasEnabled = new bool[disableWhilePaused.Length];

        IsOpen = true;
        Time.timeScale = 0f;

        for (int i = 0; i < disableWhilePaused.Length; i++)
        {
            Behaviour input = disableWhilePaused[i];

            if (input == null || input == this)
                continue;

            wasEnabled[i] = input.enabled;
            input.enabled = false;
        }

        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        if (returningToTitle || wasEnabled == null)
            return;

        AudioManager.Instance.PlaySfx("textboxclick");

        IsOpen = false;
        Time.timeScale = previousTimeScale;

        for (int i = 0; i < disableWhilePaused.Length; i++)
        {
            Behaviour input = disableWhilePaused[i];

            if (input != null && input != this)
                input.enabled = wasEnabled[i];
        }

        wasEnabled = null;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public async void ReturnToTitle()
    {
        if (wasEnabled == null || returningToTitle)
            return;

        if (string.IsNullOrWhiteSpace(titleScene) || !Application.CanStreamedLevelBeLoaded(titleScene))
        {
            Debug.LogError($"Set Title Scene on this PauseMenu and include it in the build. Current value: '{titleScene}'", this);
            return;
        }

        returningToTitle = true;

        // Yarn UI fades may need scaled time to finish (polish)
        Time.timeScale = 1f;

        try
        {
            DialogueRunner runner = FindStoryRunner();

            if (runner != null)
                await runner.Stop();

            SceneManager.LoadScene(titleScene, LoadSceneMode.Single);
        }
        catch (System.Exception error)
        {
            returningToTitle = false;
            Time.timeScale = 0f;
            Debug.LogException(error, this);
        }
    }

    private DialogueRunner FindStoryRunner()
    {
        if (dialogueRunner != null)
            return dialogueRunner;

        // Search all loaded scenes because the minigame can be the active scene (minigmae bug fix)
        SceneSetup[] storyScenes = FindObjectsByType<SceneSetup>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (SceneSetup setup in storyScenes)
        {
            if (setup.dialogueRunner != null)
                return setup.dialogueRunner;
        }

        // A minigame opened by itself has no story runner cant put one in so ignore 
        return null;
    }

    private void OnDisable()
    {
        if (returningToTitle)
        {
            IsOpen = false;
            return;
        }

        Resume();
    }
}