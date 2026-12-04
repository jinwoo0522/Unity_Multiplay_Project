using Drakkar;
using UnityEngine;

// Drakkar Trail 구동에 필요한 DrakkarUpdater를 씬과 무관하게 하나만 생성한다
public static class DrakkarUpdaterBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        GameObject updater = new GameObject(nameof(DrakkarUpdater));
        updater.AddComponent<DrakkarUpdater>();
        Object.DontDestroyOnLoad(updater);
    }
}
