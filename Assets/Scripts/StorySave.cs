using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class StorySave
{
    private const string SaveKey = "Underdogs.StorySave.v1";

    // JsonUtility can save arrays!!!
    [Serializable]
    private class SaveData
    {
        public int version;
        public string scene;
        public string node;
        public string[] floatNames;
        public float[] floatValues;
        public string[] stringNames;
        public string[] stringValues;
        public string[] boolNames;
        public bool[] boolValues;
    }

    // Continue holds the save here until the story scene finishes loading
    private static SaveData pendingResume;

    public static bool HasSave => ReadSave() != null;

    // Clear temporary data when entering Play Mode, even with domain reload off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        pendingResume = null;
    }

    public static void BeginNewGame()
    {
        pendingResume = null;
        StoryState.Storage.Clear();
    }

    public static bool PrepareContinue(out string scene)
    {
        pendingResume = ReadSave();
        scene = pendingResume?.scene;
        return pendingResume != null;
    }

    public static string RestoreIfRequested(string scene, string defaultNode)
    {
        if (pendingResume == null || pendingResume.scene != scene)
            return defaultNode;

        SaveData save = pendingResume;
        pendingResume = null;

        Dictionary<string, float> numbers = ReadVariables(save.floatNames, save.floatValues);
        Dictionary<string, string> words = ReadVariables(save.stringNames, save.stringValues);
        Dictionary<string, bool> flags = ReadVariables(save.boolNames, save.boolValues);

        // Clears the old Yarn values before restoring the save
        StoryState.Storage.SetAllVariables(numbers, words, flags, true);
        return save.node;
    }

    public static void SaveCheckpoint(string scene, string node)
    {
        var variables = StoryState.Storage.GetAllVariables();
        var numbers = variables.Item1;
        var words = variables.Item2;
        var flags = variables.Item3;

        SaveData save = new SaveData
        {
            version = 1,
            scene = scene,
            node = node,
            floatNames = numbers.Keys.ToArray(),
            floatValues = numbers.Values.ToArray(),
            stringNames = words.Keys.ToArray(),
            stringValues = words.Values.ToArray(),
            boolNames = flags.Keys.ToArray(),
            boolValues = flags.Values.ToArray()
        };

        // Save the checkpoint immediately so it survives closing the game.
        try
        {
            string json = JsonUtility.ToJson(save);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }
        catch (PlayerPrefsException error)
        {
            Debug.LogError($"Could not save the story checkpoint. {error.Message}");
        }
    }

    private static SaveData ReadSave()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json))
            return null;

        try
        {
            SaveData save = JsonUtility.FromJson<SaveData>(json);
            if (save == null || save.version != 1)
                return null;

            if (string.IsNullOrWhiteSpace(save.scene) || string.IsNullOrWhiteSpace(save.node))
                return null;

            if (!Application.CanStreamedLevelBeLoaded(save.scene))
                return null;

            // Each saved variable needs one name and one valu (IMPORTANT)
            bool numbersValid = AreVariablesValid(save.floatNames, save.floatValues);
            bool wordsValid = AreVariablesValid(save.stringNames, save.stringValues);
            bool flagsValid = AreVariablesValid(save.boolNames, save.boolValues);

            if (!numbersValid || !wordsValid || !flagsValid)
                return null;

            return save;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static bool AreVariablesValid<T>(string[] names, T[] values)
    {
        if (names == null || values == null || names.Length != values.Length)
            return false;

        return names.All(name => !string.IsNullOrEmpty(name)) && names.Distinct().Count() == names.Length;
    }

    private static Dictionary<string, T> ReadVariables<T>(string[] names, T[] values)
    {
        // Rebuild the dictionary
        Dictionary<string, T> variables = new Dictionary<string, T>();

        for (int i = 0; i < names.Length; i++)
        {
            variables.Add(names[i], values[i]);
        }

        return variables;
    }
}