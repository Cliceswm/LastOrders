using UnityEngine;

namespace LastOrders
{
    /// <summary>
    /// Safety net: if you press Play in a scene that has no GameRoot, one is created automatically,
    /// so the game always starts.
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureGame()
        {
#if UNITY_2023_1_OR_NEWER
            bool exists = Object.FindAnyObjectByType<GameRoot>() != null;
#else
            bool exists = Object.FindObjectOfType<GameRoot>() != null;
#endif
            if (!exists) new GameObject("Game").AddComponent<GameRoot>();
        }
    }
}
