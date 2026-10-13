using System;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.InputSystem;

public class NetworkBtn : MonoBehaviour
{
    [SerializeField] private IntroView _view;
    [SerializeField] private InputActionAsset _inputActions;

    private SessionManager _sessionManager;
    private InputActionAsset _exitActions;
    private InputAction _exitAction;
    private bool _isConnecting;
    private bool _isExiting;

    private void Awake()
    {
        _sessionManager = GameManager.Instance.sessionManager;
        _exitActions = Instantiate(_inputActions);
        _exitAction = _exitActions.FindAction("UI/ExitSession", true);
    }

    private void OnEnable()
    {
        _view.MatchmakingRequested += StartMatchmaking;
        _view.RoomCreationRequested += CreateRoom;
        _view.RoomJoinRequested += JoinRoom;
        _view.ExitRequested += ExitSession;
        _exitAction.performed += OnExitPerformed;
        _exitAction.Enable();
    }

    private void OnDisable()
    {
        _view.MatchmakingRequested -= StartMatchmaking;
        _view.RoomCreationRequested -= CreateRoom;
        _view.RoomJoinRequested -= JoinRoom;
        _view.ExitRequested -= ExitSession;
        _exitAction.performed -= OnExitPerformed;
        _exitAction.Disable();
    }

    private void OnDestroy()
    {
        Destroy(_exitActions);
    }

    private void StartMatchmaking()
    {
        _ = ConnectAsync(_sessionManager.StartMatchmakingAsync, "자동 매칭 중...", false);
    }

    private void CreateRoom()
    {
        _ = ConnectAsync(_sessionManager.CreateRoomAsync, "방 생성 중...", true);
    }

    private void JoinRoom()
    {
        string joinCode = _view.JoinCode;
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            _view.ShowInputRequired();
            return;
        }

        _ = ConnectAsync(() => _sessionManager.JoinRoomAsync(joinCode), "방 입장 중...", false);
    }

    private void OnExitPerformed(InputAction.CallbackContext context)
    {
        ExitSession();
    }

    private void ExitSession()
    {
        if (_isExiting || (!_isConnecting && _sessionManager.CurrentSession == null)) return;

        _isExiting = true;
        _view.SetConnecting(true, "종료 중...");
        _sessionManager.RequestMainMenuExit();
        if (!_isConnecting)
            _ = ExitSessionAsync();
    }

    private async Task ExitSessionAsync()
    {
        try
        {
            await _sessionManager.ExitMainMenuSessionAsync();
        }
        finally
        {
            if (_view != null)
                _view.ResetToInitial();
            _isExiting = false;
        }
    }

    private async Task ConnectAsync(Func<Task<ISession>> connect, string message, bool isCreatedRoom)
    {
        if (_isConnecting) return;
        _isConnecting = true;
        _view.SetConnecting(true, message);

        try
        {
            ISession session = await connect();
            if (_isExiting)
            {
                await _sessionManager.ExitMainMenuSessionAsync();
                if (_view != null)
                    _view.ResetToInitial();
            }
            else if (_view != null)
                _view.ShowJoinedSession(session.Code, isCreatedRoom, _sessionManager.IsAutomaticMatch);
        }
        catch (OperationCanceledException) when (_isExiting)
        {
            if (_view != null)
                _view.ResetToInitial();
        }
        catch (Exception exception)
        {
            if (_isExiting)
            {
                await _sessionManager.ExitMainMenuSessionAsync();
                if (_view != null)
                    _view.ResetToInitial();
            }
            else
            {
                Debug.LogException(exception);
                if (_view != null)
                    _view.SetConnecting(false, "연결에 실패했습니다. 다시 시도해 주세요.");
            }
        }
        finally
        {
            _isConnecting = false;
            _isExiting = false;
        }
    }
}
