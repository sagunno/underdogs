using UnityEngine;
using Yarn.Unity;

// Shared Yarn memory used by every scene.
public static class StoryState
{
    private static InMemoryVariableStorage storage;
    public static InMemoryVariableStorage Storage
    {
        get
        {
            if (storage == null)
            {
                GameObject memoryObject =
                    new GameObject("StoryState");

                storage =
                    memoryObject.AddComponent<InMemoryVariableStorage>();

                Object.DontDestroyOnLoad(memoryObject);
            }

            return storage;
        }
    }

    // Reset the reference
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetReference()
    {
        storage = null;
    }
}
