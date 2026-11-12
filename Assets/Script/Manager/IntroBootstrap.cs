using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(100)]
public class IntroBootstrap : MonoBehaviour
{
    private void Start()
    {
        SceneManager.LoadScene(GameManager.Instance.GameData.MainMenuSceneName);
    }
}
