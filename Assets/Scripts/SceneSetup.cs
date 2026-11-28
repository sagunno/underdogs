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
        // Every story scene uses the same Yarn variable storage now
        dialogueRunner.VariableStorage = StoryState.Storage;

        string scene = gameObject.scene.name;
        string node = StorySave.RestoreIfRequested(scene, startNode);

        // Save scene entry, then start at the default or restored node
        StorySave.SaveCheckpoint(scene, node);
        dialogueRunner.StartDialogue(node);
    }

    //<<save_checkpoint SceneController "">>
    [YarnCommand("save_checkpoint")]
    public void SaveCheckpoint(string resumeNode)
    {
        if (!string.IsNullOrWhiteSpace(resumeNode))
            StorySave.SaveCheckpoint(gameObject.scene.name, resumeNode);
    }

    [YarnCommand("load_story_scene")]
    public void LoadStoryScene(string sceneName)
    {
        StartCoroutine(LoadAfterFrame(sceneName));
    }

    private IEnumerator LoadAfterFrame(string sceneName)
    {
        // his is just for the timing of the scene transition we could add a transition later polished 
        yield return null;
        SceneManager.LoadScene(sceneName);
    }
}