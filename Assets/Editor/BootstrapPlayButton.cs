using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;

// 열려 있는 씬과 무관하게 부트스트랩 씬(빌드 목록 첫 번째)부터 플레이하는 상단 툴바 버튼
public static class BootstrapPlayButton
{
    private const string ELEMENT_PATH = "Golem VS Magician/Play Bootstrap";

    [MainToolbarElement(ELEMENT_PATH, defaultDockPosition = MainToolbarDockPosition.Middle)]
    public static MainToolbarElement CreateButton()
    {
        MainToolbarContent content = new("▶ Bootstrap", "부트스트랩 씬부터 플레이합니다");
        return new MainToolbarButton(content, PlayFromBootstrap);
    }

    [InitializeOnLoadMethod]
    private static void RegisterPlayModeCallback()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void PlayFromBootstrap()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        string scenePath = EditorBuildSettings.scenes[0].path;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        EditorApplication.EnterPlaymode();
    }

    // 기본 플레이 버튼은 계속 현재 씬에서 시작하도록 되돌린다
    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
            EditorSceneManager.playModeStartScene = null;
    }
}
