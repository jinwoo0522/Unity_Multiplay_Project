using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 디버그 환경(에디터, 개발 빌드)의 메인 메뉴에서 키 입력으로 디버그 씬에 진입한다
public class DebugSceneEntry : MonoBehaviour
{
    [SerializeField] private Key _enterKey = Key.F1;

    private void Update()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if(Keyboard.current[_enterKey].wasPressedThisFrame)
            SceneManager.LoadScene(GameManager.Instance.GameData.DebugSceneName);
#endif
    }
}
