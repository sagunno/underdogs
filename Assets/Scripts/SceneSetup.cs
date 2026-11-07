using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

public class SceneSetup : MonoBehaviour
{
    public DialogueRunner dialogueRunner;

    public string startNode = "scene1";

    private void Start()
    {
        dialogueRunner.VariableStorage = StoryState.Storage;
        dialogueRunner.StartDialogue(startNode);
    }

    // <<load_story_scene SceneController "">>
    [YarnCommand("load_story_scene")]
    public void LoadStoryScene(string sceneName)
    {
        StartCoroutine(LoadAfterFrame(sceneName));
    }

    private IEnumerator LoadAfterFrame(string sceneName)
    {
        yield return null;

        SceneManager.LoadScene(sceneName);
    }
}
