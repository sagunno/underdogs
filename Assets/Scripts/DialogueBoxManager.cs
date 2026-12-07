using System;
using System.Collections.Generic;
using UnityEngine;

// Holds every speaker's textbox art + name color.
// - spawns itself from Assets/Resources/DialogueBoxManager.prefab (no scene needs a copy)
// - survives scene loads
// - DialogueSpeakerBox asks it who looks like what


//NOTE TO SELF!!! 
//ouuu this may all seem REALLLy arbitrary bceause we can just sub out the dialogue manager shi ourself but i realized that way to far into development so honestly i would rather have everything agnostically append itself to our dialogue runner
// instead of JUST going back now to make  anice custom prefab copy of our dialogue runner and use that instead and then i have to replace this shit across like 12+ scenes. im lazy... 
//WE WERE TOO DEEP IN AND I WAS LAZY BRUH + more practice with referecing things with code rather then just plugging and chugging things manually in unity's inpector
public class DialogueBoxManager : MonoBehaviour
{
    [Serializable]
    public class SpeakerBox
    {
        [Tooltip("The name used in yarn, like Spot or Coach Gus")]
        public string speaker;
        [Tooltip("Other yarn names that should use this same box (like Announcement for PA System)")]
        public string[] aliases;
        [Tooltip("The textbox / nametag art")]
        public Sprite box;
        [Tooltip("Color of the name text on the tag")]
        public Color nameColor = Color.white;
    }

    public static DialogueBoxManager Instance { get; private set; }

    [Header("Used for narration (lines with no speaker) and unknown speakers")]
    public Sprite defaultBox;
    public Color defaultNameColor = Color.white;

    [Header("Choices always use this speaker's box")]
    public string choicesSpeaker = "Spot";

    [Header("Next button (replaces the little triangle on the dialogue box)")]
    public Sprite nextButtonSprite;
    public Vector2 nextButtonSize = new Vector2(60f, 60f);
    [Tooltip("PIVOTED from the bottom right corner son Negative x moves it left, positive y moves it up!!!")]
    public Vector2 nextButtonOffset = new Vector2(-45f, 40f);

    [Header("One entry per character")]
    public SpeakerBox[] boxes;

    private readonly Dictionary<string, SpeakerBox> lookup = new Dictionary<string, SpeakerBox>();

    // Unity runs this before the first scene loads, in a build and in the editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Spawn()
    {
        if (Instance != null)
            return;

        DialogueBoxManager prefab = Resources.Load<DialogueBoxManager>("DialogueBoxManager");
        if (prefab == null)
        {
            Debug.LogError("DialogueBoxManager prefab not found. Save it as Assets/Resources/DialogueBoxManager.prefab");
            return;
        }

        Instantiate(prefab);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        gameObject.name = "DialogueBoxManager";
        DontDestroyOnLoad(gameObject);

        if (boxes == null)
            return;

        foreach (SpeakerBox entry in boxes)
        {
            if (entry == null)
                continue;

            Add(entry.speaker, entry);

            if (entry.aliases != null)
            {
                foreach (string alias in entry.aliases)
                    Add(alias, entry);
            }
        }
    }

    private void Add(string name, SpeakerBox entry)
    {
        string key = Key(name);
        if (key.Length > 0)
            lookup[key] = entry;
    }

    // "Coach Gus" and "coachgus" and "COACH GUS" all count as the same speaker
    private static string Key(string name)
    {
        return string.IsNullOrWhiteSpace(name) ? "" : name.Replace(" ", "").ToLowerInvariant();
    }

    private SpeakerBox Find(string speaker)
    {
        lookup.TryGetValue(Key(speaker), out SpeakerBox entry);
        return entry;
    }

    public Sprite BoxFor(string speaker)
    {
        SpeakerBox entry = Find(speaker);
        return entry != null && entry.box != null ? entry.box : defaultBox;
    }

    public Color NameColorFor(string speaker)
    {
        SpeakerBox entry = Find(speaker);
        return entry != null ? entry.nameColor : defaultNameColor;
    }
}
