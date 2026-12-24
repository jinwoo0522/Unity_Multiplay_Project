using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 로딩 씬에서 다음 씬을 열고 진행률을 표시한다.
// 네트워크가 연결되어 있으면 게임 씬, 끊겨 있으면 Open으로 지정한 씬이나 메인 메뉴로 간다.
public class LoadingScreen : MonoBehaviour
{
    // allowSceneActivation 이전까지 AsyncOperation.progress가 도달하는 최댓값
    private const float LOAD_COMPLETE_PROGRESS = 0.9f;
    private const int WARM_UP_VARIANTS_PER_FRAME = 1;

    private static string _nextSceneName;

    [SerializeField] private Slider _progressBar;
    [SerializeField] private TextMeshProUGUI _progressText;
    [SerializeField] private float _fFillSpeed = 2f;

    private NetworkSceneManager _networkSceneManager;
    private AsyncOperation _loadOperation;
    private ShaderVariantCollection _shaderVariants;

    // 네트워크 없이 로딩 화면을 거쳐 씬을 연다
    public static void Open(string sceneName)
    {
        _nextSceneName = sceneName;
        SceneManager.LoadScene(GameManager.Instance.GameData.LoadingSceneName);
    }

    // 호스트 혼자면 씬 활성화 직후 로드 완료 이벤트가 오므로 Start보다 먼저 구독한다
    private void Awake()
    {
        SetProgress(0f);
        _shaderVariants = GameManager.Instance.GameData.ShaderVariants;

        NetworkManager networkManager = NetworkManager.Singleton;
        if (networkManager.IsListening == false) return;

        _networkSceneManager = networkManager.SceneManager;
        _networkSceneManager.OnSceneEvent += OnSceneEvent;
        if (networkManager.IsServer)
            _networkSceneManager.OnLoadEventCompleted += OnLoadEventCompleted;
    }

    private IEnumerator Start()
    {
        string sceneName = _nextSceneName ?? GameManager.Instance.GameData.MainMenuSceneName;
        _nextSceneName = null;

        yield return WarmUpShaders();

        if (_networkSceneManager == null)
            _loadOperation = SceneManager.LoadSceneAsync(sceneName);
    }

    private void Update()
    {
        // 앞 절반은 셰이더 컴파일, 뒤 절반은 씬 로드 진행률이다
        float fWarmUp = _shaderVariants.isWarmedUp ? 1f : (float)_shaderVariants.warmedUpVariantCount / _shaderVariants.variantCount;
        float fLoad = _loadOperation == null ? 0f : Mathf.Clamp01(_loadOperation.progress / LOAD_COMPLETE_PROGRESS);
        float fTarget = (fWarmUp + fLoad) * 0.5f;
        SetProgress(Mathf.MoveTowards(_progressBar.value, fTarget, _fFillSpeed * Time.unscaledDeltaTime));
    }

    private void OnDestroy()
    {
        if (_networkSceneManager == null) return;

        _networkSceneManager.OnSceneEvent -= OnSceneEvent;
        _networkSceneManager.OnLoadEventCompleted -= OnLoadEventCompleted;
    }

    private void OnSceneEvent(SceneEvent sceneEvent)
    {
        if (sceneEvent.SceneEventType == SceneEventType.Load)
            _loadOperation = sceneEvent.AsyncOperation;
    }

    private void OnLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        StartCoroutine(LoadGameScene());
    }

    private IEnumerator LoadGameScene()
    {
        // 완료 콜백이 끝나야 다음 네트워크 씬 이벤트를 안전하게 시작할 수 있다
        yield return null;
        yield return new WaitUntil(() => _shaderVariants.isWarmedUp);

        SceneEventProgressStatus status = _networkSceneManager.LoadScene(
            GameManager.Instance.GameData.GameSceneName, LoadSceneMode.Single);

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"게임 씬을 열지 못했습니다: {status}");
            GameManager.Instance.sessionManager.ReturnToMainMenu();
        }
    }

    // 게임 중 처음 그리는 순간 끊기지 않도록 미리 컴파일한다. 한 번 끝나면 다음 로딩부터는 바로 넘어간다
    private IEnumerator WarmUpShaders()
    {
        while (_shaderVariants.isWarmedUp == false && _shaderVariants.WarmUpProgressively(WARM_UP_VARIANTS_PER_FRAME) == false)
            yield return null;
    }

    private void SetProgress(float fProgress)
    {
        _progressBar.value = fProgress;
        _progressText.text = $"{Mathf.RoundToInt(fProgress * 100f)}%";
    }
}
