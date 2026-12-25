using TMPro;
using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Events;

// 디버그 씬에서 로컬 호스트를 띄우고 캐릭터 교체와 카메라 추적/고정 전환을 담당한다
// 무적 토글(플레이어·고블린)·고블린 재소환·더미 플레이어 소환·넘어뜨리기 버튼은 씬 수정 없이 기존 버튼을 복제해 런타임에 패널에 추가한다
public class DebugSceneController : MonoBehaviour
{
    [SerializeField] private GameObject[] _playerPrefabs;
    [SerializeField] private Transform _spawnPoint;
    [SerializeField] private CinemachineCamera _playerCamera;
    [SerializeField] private CinemachineInputAxisController _cameraInput;
    [SerializeField] private GameObject _panel;
    [SerializeField] private TMP_Text _cameraModeText;
    [SerializeField] private TMP_Text _freezeText;
    [SerializeField] private TMP_Text _aimLockText;
    [SerializeField] private Key _panelToggleKey = Key.F2;
    [SerializeField] private float _fFreeLookSensitivity = 0.1f;
    [SerializeField] private float _fFreeMoveSpeed = 10f;

    [Header("고블린")]
    [SerializeField] private Transform _goblinSpawnPoint;          // 비우면 씬에 배치된 고블린의 처음 위치, 그것도 없으면 플레이어 스폰 지점 앞
    [SerializeField] private float _fGoblinFallbackDistance = 5f;   // 위 둘 다 없을 때 플레이어 스폰 지점에서 떨어뜨릴 거리

    [Header("더미 플레이어")]
    [SerializeField] private float _fDummySpawnDistance = 4f;       // 내 플레이어 앞 몇 m에 소환할지

    private const float MaxFreeLookPitch = 89f;
    private bool _isCameraFixed;
    private bool _isPlayerFrozen;
    private bool _isAimLocked;
    private int _iPlayerIndex;
    private float _fYaw;
    private float _fPitch;

    private TMP_Text _playerInvincibleText;
    private TMP_Text _goblinInvincibleText;
    private Vector3 _vGoblinSpawnPosition;
    private Quaternion _qGoblinSpawnRotation;

    public void SpawnPlayer(int iIndex)
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        NetworkObject current = networkManager.LocalClient.PlayerObject;
        if(current != null)
            current.Despawn(true);

        _iPlayerIndex = iIndex;
        GameObject player = Instantiate(_playerPrefabs[iIndex], _spawnPoint.position, _spawnPoint.rotation);
        // 이름 ServerRpc가 스폰 도중 바로 실행될 수 있어 점수 항목을 먼저 만든다
        GameManager.Instance.scoreManager.AddPlayer(networkManager.LocalClientId);
        player.GetComponent<NetworkObject>().SpawnAsPlayerObject(networkManager.LocalClientId);

        // 스폰 시 PlayerMovement가 커서를 잠그므로 카메라 모드 적용과 함께 커서 상태도 다시 맞춘다
        _isCameraFixed = false;
        ApplyCameraMode();
        ApplyPlayerFreeze();
        ApplyAimLock();
    }

    public void ToggleCameraMode()
    {
        _isCameraFixed = !_isCameraFixed;
        ApplyCameraMode();
    }

    public void TogglePlayerFreeze()
    {
        _isPlayerFrozen = !_isPlayerFrozen;
        ApplyPlayerFreeze();
    }

    public void ToggleAimLock()
    {
        _isAimLocked = !_isAimLocked;
        ApplyAimLock();
    }

    public void TogglePlayerInvincible()
    {
        DebugCheats.IsPlayerInvincible = !DebugCheats.IsPlayerInvincible;
        ApplyCheatTexts();
    }

    public void ToggleGoblinInvincible()
    {
        DebugCheats.IsMonsterInvincible = !DebugCheats.IsMonsterInvincible;
        ApplyCheatTexts();
    }

    // 살아 있든 죽어서 쓰러져 있든 기존 고블린을 모두 정리하고 처음 위치에 새로 소환한다
    public void RespawnGoblin()
    {
        if(NetworkManager.Singleton == null || NetworkManager.Singleton.IsServer == false) return;

        foreach(Goblin goblin in FindObjectsByType<Goblin>(FindObjectsSortMode.None))
        {
            if(goblin.NetworkObject.IsSpawned)
                goblin.NetworkObject.Despawn();
        }

        Goblin newGoblin = GameManager.Instance.objectPoolManager.Get<Goblin>(
            NetworkObjectType.GOBLIN, _vGoblinSpawnPosition, _qGoblinSpawnRotation);
        newGoblin.GetComponent<NetworkObject>().Spawn();
    }

    // 현재 캐릭터와 같은 종류의 조작 없는 더미를 내 플레이어 앞에 나를 바라보게 소환한다
    // 점수판·킬로그에는 가짜 ID로 별도 플레이어처럼 집계된다
    public void SpawnDummy()
    {
        Transform player = NetworkManager.Singleton.LocalClient.PlayerObject.transform;
        Vector3 vPosition = player.position + player.forward * _fDummySpawnDistance;
        GameObject dummy = Instantiate(_playerPrefabs[_iPlayerIndex], vPosition, Quaternion.LookRotation(-player.forward));

        // 호스트의 키보드·마우스를 같이 잡지 않게 입력 컴포넌트를 끈다
        dummy.GetComponent<PlayerInput>().enabled = false;

        NetworkObject networkObject = dummy.GetComponent<NetworkObject>();
        ulong scoreId = DebugDummies.Register(networkObject);
        // 스폰할 때 저장된 레벨을 읽으므로 점수 항목을 먼저 만든다
        GameManager.Instance.scoreManager.AddPlayer(scoreId, DebugDummies.GetDisplayName(networkObject));
        networkObject.Spawn();

        // 스폰 시 PlayerMovement가 커서를 잠그므로 패널 상태에 맞춰 되돌린다
        ApplyPanelState();
    }

    // 내 플레이어·더미·고블린을 모두 넘어뜨린다
    public void KnockdownAll()
    {
        foreach(CrowdController crowdController in FindObjectsByType<CrowdController>(FindObjectsSortMode.None))
            crowdController.Apply(CrowdController.CC_TAG.KNOCKDOWN, default);
    }

    private void Start()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugCheats.Reset();
        DebugDummies.Clear();
        GameManager.Instance.scoreManager.Reset();
        CacheGoblinSpawnPose();
        CreateCheatButtons();

        NetworkManager.Singleton.StartHost();
        SpawnPlayer(0);
#else
        SceneManager.LoadScene(GameManager.Instance.GameData.MainMenuSceneName);
#endif
    }

    // 다른 씬으로 나갈 때 치트가 남지 않게 기본값으로 되돌린다
    private void OnDestroy()
    {
        DebugCheats.Reset();
        DebugDummies.Clear();
    }

    private void Update()
    {
        if(Keyboard.current[_panelToggleKey].wasPressedThisFrame)
        {
            _panel.SetActive(!_panel.activeSelf);
            ApplyPanelState();
        }

        if(_isCameraFixed && _panel.activeSelf == false)
            UpdateFreeCamera();
    }

    private void CacheGoblinSpawnPose()
    {
        if(_goblinSpawnPoint != null)
        {
            _vGoblinSpawnPosition = _goblinSpawnPoint.position;
            _qGoblinSpawnRotation = _goblinSpawnPoint.rotation;
            return;
        }

        Goblin sceneGoblin = FindFirstObjectByType<Goblin>();
        if(sceneGoblin != null)
        {
            _vGoblinSpawnPosition = sceneGoblin.transform.position;
            _qGoblinSpawnRotation = sceneGoblin.transform.rotation;
            return;
        }

        // 플레이어 스폰 지점 앞에 플레이어를 바라보도록
        _vGoblinSpawnPosition = _spawnPoint.position + _spawnPoint.forward * _fGoblinFallbackDistance;
        _qGoblinSpawnRotation = Quaternion.LookRotation(-_spawnPoint.forward);
    }

    // 기존 "플레이어 정지" 버튼을 복제해 같은 모양의 버튼을 패널 아래에 추가한다
    private void CreateCheatButtons()
    {
        Button template = _freezeText.GetComponentInParent<Button>(true);
        if(template == null)
        {
            Debug.LogWarning("DebugSceneController: 복제할 버튼을 찾지 못해 치트 버튼을 만들지 않았습니다.", this);
            return;
        }

        _playerInvincibleText = CreateButton(template, "PlayerInvincibleButton", TogglePlayerInvincible);
        _goblinInvincibleText = CreateButton(template, "GoblinInvincibleButton", ToggleGoblinInvincible);
        CreateButton(template, "GoblinRespawnButton", RespawnGoblin).text = "고블린 재소환";
        CreateButton(template, "DummySpawnButton", SpawnDummy).text = "더미 플레이어 소환";
        CreateButton(template, "KnockdownButton", KnockdownAll).text = "모두 넘어뜨리기";

        ApplyCheatTexts();
    }

    private TMP_Text CreateButton(Button template, string objectName, UnityAction onClick)
    {
        GameObject buttonObject = Instantiate(template.gameObject, template.transform.parent);
        buttonObject.name = objectName;

        // 복제본은 원본의 인스펙터 OnClick까지 들고 오므로 이벤트를 통째로 교체한다
        Button button = buttonObject.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(onClick);

        // 패널 높이가 고정이라 버튼 하나만큼(높이 + 간격) 늘려 기존 버튼이 눌리지 않게 한다
        RectTransform panelRect = (RectTransform)template.transform.parent;
        LayoutElement layout = template.GetComponent<LayoutElement>();
        float fHeight = layout != null && layout.preferredHeight > 0f ? layout.preferredHeight : ((RectTransform)template.transform).rect.height;
        VerticalLayoutGroup layoutGroup = panelRect.GetComponent<VerticalLayoutGroup>();
        float fSpacing = layoutGroup != null ? layoutGroup.spacing : 0f;
        panelRect.sizeDelta += new Vector2(0f, fHeight + fSpacing);

        return buttonObject.GetComponentInChildren<TMP_Text>(true);
    }

    private void ApplyCheatTexts()
    {
        if(_playerInvincibleText != null)
            _playerInvincibleText.text = DebugCheats.IsPlayerInvincible ? "플레이어 무적: ON" : "플레이어 무적: OFF";

        if(_goblinInvincibleText != null)
            _goblinInvincibleText.text = DebugCheats.IsMonsterInvincible ? "고블린 무적: ON" : "고블린 무적: OFF";
    }

    // 자유시점은 추적 대상을 비워 위치를 고정하고, 회전만 마우스로 직접 제어한다
    private void ApplyCameraMode()
    {
        _playerCamera.Target.TrackingTarget = _isCameraFixed
            ? null
            : NetworkManager.Singleton.LocalClient.PlayerObject.transform;

        if(_isCameraFixed)
        {
            Vector3 vEuler = _playerCamera.transform.eulerAngles;
            _fYaw = vEuler.y;
            _fPitch = Mathf.DeltaAngle(0f, vEuler.x);
        }

        _cameraModeText.text = _isCameraFixed ? "카메라: 자유시점" : "카메라: 추적";
        ApplyPanelState();
    }

    // 캐릭터를 교체해도 정지 상태가 유지되도록 현재 플레이어에 다시 적용한다
    private void ApplyPlayerFreeze()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<Player_Input>().IsDebugFrozen = _isPlayerFrozen;
#endif
        _freezeText.text = _isPlayerFrozen ? "플레이어: 정지" : "플레이어: 이동";
    }

    // 회전을 고정하면 카메라를 돌려도 몸통이 따라오지 않아 캐릭터 정면을 볼 수 있다
    private void ApplyAimLock()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<Player_Input>().IsDebugAimLocked = _isAimLocked;
#endif
        _aimLockText.text = _isAimLocked ? "회전: 고정" : "회전: 카메라";
    }

    // 마우스로 회전하고, WASD로 바라보는 방향 기준 이동한다
    private void UpdateFreeCamera()
    {
        Transform cameraTransform = _playerCamera.transform;

        Vector2 vDelta = Mouse.current.delta.ReadValue() * _fFreeLookSensitivity;
        _fYaw += vDelta.x;
        _fPitch = Mathf.Clamp(_fPitch - vDelta.y, -MaxFreeLookPitch, MaxFreeLookPitch);
        cameraTransform.rotation = Quaternion.Euler(_fPitch, _fYaw, 0f);

        Keyboard keyboard = Keyboard.current;
        Vector3 vMove = Vector3.zero;
        if(keyboard.wKey.isPressed) vMove += cameraTransform.forward;
        if(keyboard.sKey.isPressed) vMove -= cameraTransform.forward;
        if(keyboard.dKey.isPressed) vMove += cameraTransform.right;
        if(keyboard.aKey.isPressed) vMove -= cameraTransform.right;
        cameraTransform.position += vMove.normalized * _fFreeMoveSpeed * Time.deltaTime;
    }

    // 패널이 열려 있으면 커서를 풀고 마우스로 카메라가 돌지 않게 한다
    private void ApplyPanelState()
    {
        bool isPanelOpen = _panel.activeSelf;
        Cursor.lockState = isPanelOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isPanelOpen;
        _cameraInput.enabled = !_isCameraFixed && !isPanelOpen;
    }
}
