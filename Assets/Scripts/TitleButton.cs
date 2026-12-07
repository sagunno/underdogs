using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleButton : MonoBehaviour
{
    [SerializeField] private string firstStoryScene;
    [SerializeField] private Button continueButton;

    [Header("Settings menu")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Credits menu")]
    [SerializeField] private GameObject creditsPanel;

    [Header("Fade out when a button is clicked")]
    [SerializeField] private GameObject blackFade;
    [SerializeField] private float fadeSeconds = 1.5f;
    [SerializeField] private string clickSoundId = "textboxclick";

    private bool leaving;

    private void OnEnable()
    {
        // Grey out Continue when so save
        if (continueButton != null)
            continueButton.interactable = StorySave.HasSave;

        // Settings always starts closed
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        // Credits too
        if (creditsPanel != null)
            creditsPanel.SetActive(false);
    }

    public void NewGame()
    {
        if (leaving)
            return;

        LoadNextScene(firstStoryScene);
    }

    public void LoadNextScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Add the first story scene to the build. Scene: {sceneName}");
            return;
        }

        if (leaving)
            return;

        StorySave.BeginNewGame();
        Time.timeScale = 1f;
        StartCoroutine(FadeAndLoad(sceneName));
    }

    public void ContinueGame()
    {
        if (leaving)
            return;

        // Get the saved scene and hold its checkpoint for (SceneSetup)
        if (!StorySave.PrepareContinue(out string scene))
        {
            if (continueButton != null)
                continueButton.interactable = false;

            return;
        }

        Time.timeScale = 1f;
        StartCoroutine(FadeAndLoad(scene));
    }

    // close close close
    public void QuitGame()
    {
        if (leaving)
            return;

        Application.Quit();
    }

    //for the gear button (settings)
    public void OpenSettings()
    {
        if (leaving || settingsPanel == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clickSoundId);

        settingsPanel.SetActive(true);
    }

    // the x on the gear button closes ts)
    public void CloseSettings()
    {
        if (settingsPanel == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clickSoundId);

        settingsPanel.SetActive(false);
    }

    // same shi but credits yo
    public void OpenCredits()
    {
        if (leaving || creditsPanel == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clickSoundId);

        creditsPanel.SetActive(true);
    }

    // blah blah blah
    public void CloseCredits()
    {
        if (creditsPanel == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clickSoundId);

        creditsPanel.SetActive(false);
    }

    // Fades the screen to black and the music out together, then loads the scene
    private IEnumerator FadeAndLoad(string sceneName)
    {
        leaving = true;

        // Button click sound
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(clickSoundId);

        // Stop the title music (fades out over the same time as the screen)
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopMusic(fadeSeconds);

        if (blackFade != null)
        {
            CanvasGroup group = blackFade.GetComponent<CanvasGroup>();
            if (group == null)
                group = blackFade.AddComponent<CanvasGroup>();

            blackFade.SetActive(true);
            blackFade.transform.SetAsLastSibling();
            group.blocksRaycasts = true;
            group.alpha = 0f;

            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(elapsed / fadeSeconds);
                yield return null;
            }

            group.alpha = 1f;
        }
        else
        {
            yield return new WaitForSecondsRealtime(fadeSeconds);
        }

        SceneManager.LoadScene(sceneName);
    }
}