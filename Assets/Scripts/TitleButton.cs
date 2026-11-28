using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleButton : MonoBehaviour
{
    [SerializeField] private string firstStoryScene;
    [SerializeField] private Button continueButton;

    private void OnEnable()
    {
        // Grey out Continue when so save
        if (continueButton != null)
            continueButton.interactable = StorySave.HasSave;
    }

    public void NewGame()
    {
        LoadNextScene(firstStoryScene);
    }

    public void LoadNextScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Add the first story scene to the build. Scene: {sceneName}");
            return;
        }

        StorySave.BeginNewGame();
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void ContinueGame()
    {
        // Get the saved scene and hold its checkpoint for (SceneSetup)
        if (!StorySave.PrepareContinue(out string scene))
        {
            if (continueButton != null)
                continueButton.interactable = false;

            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}