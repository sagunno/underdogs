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

    // Open the minigame and pause the dialogue
    [YarnCommand("play_minigame")]
    public IEnumerator PlayMinigame(string sceneName)
    {
        if (running || dialogueRunner == null)
            yield break;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
            yield break;

        if (SceneManager.GetSceneByName(sceneName).isLoaded)
            yield break;

        foreach (GameObject obj in hideDuringGame)
        {
            if (obj != null && (transform.IsChildOf(obj.transform) || dialogueRunner.transform.IsChildOf(obj.transform)))
                yield break;
        }

        running = true;
        finished = false;
        goodResult = false;

        dialogueRunner.VariableStorage.SetValue("$catchPracticeGood", false);

        Scene previousScene = SceneManager.GetActiveScene();

        // Hide the story visuals and remember
        bool[] previousVisibility = new bool[hideDuringGame.Length];

        for (int i = 0; i < hideDuringGame.Length; i++)
        {
            if (hideDuringGame[i] == null)
                continue;

            previousVisibility[i] = hideDuringGame[i].activeSelf;
            hideDuringGame[i].SetActive(false);
        }

        // Load the minigame while keeping the story scene
        yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

        Scene minigameScene = SceneManager.GetSceneByName(sceneName);
        SceneManager.SetActiveScene(minigameScene);

        // Press R to skip
        while (!finished)
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                FinishMinigame(false);

            yield return null;
        }

        dialogueRunner.VariableStorage.SetValue("$catchPracticeGood", goodResult);

        // Close the minigame and return to the dialogue
        SceneManager.SetActiveScene(previousScene);

        yield return SceneManager.UnloadSceneAsync(minigameScene);

        for (int i = 0; i < hideDuringGame.Length; i++)
        {
            if (hideDuringGame[i] != null)
                hideDuringGame[i].SetActive(previousVisibility[i]);
        }

        running = false;
    }

    public void FinishMinigame(bool good)
    {
        if (!running || finished)
            return;

        goodResult = good;
        finished = true;
    }
}