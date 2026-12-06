using UnityEngine;
using UnityEngine.SceneManagement;

public static class MapAssetCleanup2D
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void SubscribeToSceneUnloads()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private static void OnSceneUnloaded(Scene scene)
    {
        Resources.UnloadUnusedAssets();
    }
}
