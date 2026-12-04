using TMPro;
using Unity.Cinemachine;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 디버그 씬에서 로컬 호스트를 띄우고 캐릭터 교체와 카메라 추적/고정 전환을 담당한다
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

    private const float MaxFreeLookPitch = 89f;
    private bool _isCameraFixed;
    private bool _isPlayerFrozen;
    private bool _isAimLocked;
    private float _fYaw;
    private float _fPitch;

    public void SpawnPlayer(int iIndex)
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        NetworkObject current = networkManager.LocalClient.PlayerObject;
        if(current != null)
            current.Despawn(true);

        GameObject player = Instantiate(_playerPrefabs[iIndex], _spawnPoint.position, _spawnPoint.rotation);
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

    private void Start()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        NetworkManager.Singleton.StartHost();
        SpawnPlayer(0);
#else
        SceneManager.LoadScene(GameManager.Instance.GameData.MainMenuSceneName);
#endif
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
