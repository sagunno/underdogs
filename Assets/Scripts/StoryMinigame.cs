using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public class StoryMinigame : MonoBehaviour
{
    public DialogueRunner dialogueRunner;
    public GameObject[] hideDuringGame = new GameObject[0];

    private bool running;
    private bool finished;
    private bool goodResult;
    private bool changingScenes;

    // The pause menu checks this
    public static bool IsChangingScenes { get; private set; }

    [YarnCommand("play_minigame")]
    public IEnumerator PlayMinigame(string sceneName)
    {
        if (running || dialogueRunner == null)
            yield break;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
            yield break;

        if (SceneManager.GetSceneByName(sceneName).isLoaded)
            yield break;

        // Hiding a parent of this object or the runner would stop the story flow
        foreach (GameObject obj in hideDuringGame)
        {
            if (obj != null && (transform.IsChildOf(obj.transform) || dialogueRunner.transform.IsChildOf(obj.transform)))
                yield break;
        }

        running = true;
        finished = false;
        goodResult = false;
        dialogueRunner.VariableStorage.SetValue("$catchPracticeGood", false);

        Scene storyScene = SceneManager.GetActiveScene();

        bool[] previousVisibility = new bool[hideDuringGame.Length];

        for (int i = 0; i < hideDuringGame.Length; i++)
        {
            GameObject obj = hideDuringGame[i];

            if (obj == null)
                continue;

            previousVisibility[i] = obj.activeSelf;
            obj.SetActive(false);
        }

        // Add the minigame scene while keeping the story scene loaded
        SetChangingScenes(true);
        yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

        Scene minigameScene = SceneManager.GetSceneByName(sceneName);
        SceneManager.SetActiveScene(minigameScene);
        SetChangingScenes(false);

        // Wait for the result. R still skips the minigame with a false result just for testing (remember to get rid of this!!!!!!!!!
        while (!finished || PauseMenu.IsOpen)
        {
            Keyboard keyboard = Keyboard.current;

            if (!PauseMenu.IsOpen && keyboard != null && keyboard.rKey.wasPressedThisFrame)
                FinishMinigame(false);

            yield return null;
        }

        // Get outcome before Yarn next command (outcome might get lost or resumed)
        dialogueRunner.VariableStorage.SetValue("$catchPracticeGood", goodResult);

        SetChangingScenes(true);
        SceneManager.SetActiveScene(storyScene);
        yield return SceneManager.UnloadSceneAsync(minigameScene);

        for (int i = 0; i < hideDuringGame.Length; i++)
        {
            if (hideDuringGame[i] != null)
                hideDuringGame[i].SetActive(previousVisibility[i]);
        }

        SetChangingScenes(false);
        running = false;
    }

    // The minigame manager calls this
    public void FinishMinigame(bool good)
    {
        if (!running || finished)
            return;

        goodResult = good;
        finished = true;
    }

    private void SetChangingScenes(bool value)
    {
        changingScenes = value;
        IsChangingScenes = value;
    }

    private void OnDestroy()
    {
        if (changingScenes)
            SetChangingScenes(false);
    }
}