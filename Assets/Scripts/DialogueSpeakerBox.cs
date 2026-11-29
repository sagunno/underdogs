using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

#nullable enable

// swaps the dialogue box art + name color to match whoever is speaking!!!
// this is a silent presenter which scene set up adds to the dialogue system automatically!!!
// the actual boxes and colors live on the DialogueBoxManager prefab (Assets/Resources)
// this is build very similiarly just like the audio manager
public class DialogueSpeakerBox : DialoguePresenterBase
{
    private Image? lineBackground;
    private Image? optionsBackground;
    private TMP_Text? nameText;
    private TMP_Text? optionsNameText;
    private GameObject? optionsNameContainer;

    private void Awake()
    {
        lineBackground = FindBackground("Line Presenter");
        optionsBackground = FindBackground("Options Presenter");
        nameText = FindNameText();
        FindOptionsNameText();

        if (lineBackground == null)
            Debug.LogWarning("DialogueSpeakerBox: couldn't find \"Line Presenter/Background\". Name tags won't change.");
    }

    // finds the background image under the named presenter object
    private Image? FindBackground(string presenterName)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name != presenterName)
                continue;

            foreach (Transform child in t)
            {
                if (child.name == "Background")
                    return child.GetComponent<Image>();
            }
        }

        return null;
    }

    // finds the "Character Name" text under the line presenter
    private TMP_Text? FindNameText()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Line Presenter")
                continue;

            foreach (Transform child in t)
            {
                if (child.name == "Character Name")
                    return child.GetComponent<TMP_Text>();
            }
        }

        return null;
    }

    // the options presenter keeps its own copy of the last speaker's name. those fields are private in yarn, so we read them with reflection
    private void FindOptionsNameText()
    {
        OptionsPresenter? options = GetComponentInChildren<OptionsPresenter>(true);
        if (options == null)
            return;

        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        optionsNameText = typeof(OptionsPresenter).GetField("lastLineCharacterNameText", flags)?.GetValue(options) as TMP_Text;
        optionsNameContainer = typeof(OptionsPresenter).GetField("lastLineCharacterNameContainer", flags)?.GetValue(options) as GameObject;

        if (optionsNameText == null)
            Debug.LogWarning("DialogueSpeakerBox: the Options Presenter has no last line name text, so choices can't show Spot's name.");
    }

    public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;

    public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        DialogueBoxManager? boxes = DialogueBoxManager.Instance;
        if (boxes == null)
            return YarnTask.CompletedTask;

        string? speaker = line.CharacterName;

        Apply(lineBackground, boxes.BoxFor(speaker));

        if (nameText != null)
            nameText.color = boxes.NameColorFor(speaker);

        return YarnTask.CompletedTask;
    }

    public override YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
    {
        DialogueBoxManager? boxes = DialogueBoxManager.Instance;
        if (boxes != null)
        {
            //choices are always gonna be spots tag because they are made thru him narratively!!!
            Apply(optionsBackground, boxes.BoxFor(boxes.choicesSpeaker));

            if (optionsNameText != null)
            {
                if (optionsNameContainer != null)
                    optionsNameContainer.SetActive(true);

                optionsNameText.text = boxes.choicesSpeaker;
                optionsNameText.color = boxes.NameColorFor(boxes.choicesSpeaker);
            }
        }

        return YarnTask<DialogueOption?>.FromResult(null);
    }

    private static void Apply(Image? image, Sprite? sprite)
    {
        if (image != null && sprite != null)
            image.sprite = sprite;
    }
}
