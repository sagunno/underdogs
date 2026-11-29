using UnityEngine;
using Yarn.Unity;

#nullable enable

//deadass plays a click everytime new dialogue is shown
public class DialogueClickSound : DialoguePresenterBase
{
    [SerializeField] private string soundId = "textboxclick";

    [Tooltip("Skip the click for the very first line of a scene")]
    [SerializeField] private bool skipFirstLine = true;

    [Tooltip("Also click when a set of choices appears")]
    [SerializeField] private bool clickOnOptions = true;

    private bool firstLinePending;

    public override YarnTask OnDialogueStartedAsync()
    {
        firstLinePending = skipFirstLine;
        return YarnTask.CompletedTask;
    }

    public override YarnTask OnDialogueCompleteAsync()
    {
        return YarnTask.CompletedTask;
    }

    public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        if (firstLinePending)
            firstLinePending = false;
        else
            Click();

        // Finish right away so we never hold up the line
        return YarnTask.CompletedTask;
    }

    public override YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
    {
        if (clickOnOptions)
            Click();

        // null = "I'm not choosing", so the normal options presenter decides
        return YarnTask<DialogueOption?>.FromResult(null);
    }

    private void Click()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(soundId);
    }
}
