using System.Collections;
using System.Linq;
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

        //imm too lazy to go add this dialogue click shit to EVERY SINGE DIALLGUE SYSTME inside our game so yeah, also pretty sure
        DialogueClickSound click = dialogueRunner.GetComponent<DialogueClickSound>();
        if (click == null)
            click = dialogueRunner.gameObject.AddComponent<DialogueClickSound>();

        if (!dialogueRunner.DialoguePresenters.Contains(click))
            dialogueRunner.DialoguePresenters = dialogueRunner.DialoguePresenters.Append(click);

        // Swaps the textbox/nametag art to match the speaker
        DialogueSpeakerBox speakerBox = dialogueRunner.GetComponent<DialogueSpeakerBox>();
        if (speakerBox == null)
            speakerBox = dialogueRunner.gameObject.AddComponent<DialogueSpeakerBox>();

        if (!dialogueRunner.DialoguePresenters.Contains(speakerBox))
            dialogueRunner.DialoguePresenters = dialogueRunner.DialoguePresenters.Append(speakerBox);

        // these lines bypass the esq keycode clashing with our FUCKAHHH pause bruh
        foreach (Yarn.Unity.LineAdvancerInput.KeyCodes keys in dialogueRunner.GetComponentsInChildren<Yarn.Unity.LineAdvancerInput.KeyCodes>(true))
            keys.nextLineKeyCode = KeyCode.None;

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