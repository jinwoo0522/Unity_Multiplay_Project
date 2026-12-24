using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class SessionManager
{
    public ISession CurrentSession { get; private set; }
    public bool IsAutomaticMatch { get; private set; }

    private const string SessionType = "GolemVsMagician";
    private const string MatchTypeProperty = "matchType";
    private const string PublicMatch = "public";
    private readonly GameData _gameData;
    private bool _isGameStarting;
    private bool _isReturningToMainMenu;
    private bool _isMainMenuExitRequested;

    public SessionManager(GameData gameData)
    {
        _gameData = gameData;
    }

    public void LockCurrentSession() // 현재 세션에 더이상 사람이 들어오지 못하도록
    {
        if (CurrentSession?.IsHost == true)
            _ = LockCurrentSessionAsync();
    }

    public void ReturnToMainMenu()
    {
        if (_isReturningToMainMenu || _isMainMenuExitRequested) return;

        _isReturningToMainMenu = true;
        _ = ReturnToMainMenuAsync();
    }

    public void RequestMainMenuExit()
    {
        _isMainMenuExitRequested = true;
    }

    public async Task ExitMainMenuSessionAsync()
    {
        _isMainMenuExitRequested = true;
        
        if (_isReturningToMainMenu) return;

        _isReturningToMainMenu = true;
        await ReturnToMainMenuAsync(false);
    }

    public async Task<ISession> StartMatchmakingAsync()
    {
        IsAutomaticMatch = true;
        _isGameStarting = false;

        await SignInAsync();
        await ExitIfRequestedAsync();

        var quickJoinOptions = new QuickJoinOptions
        {
            CreateSession = true,
            Filters = new List<FilterOption>
            {
                new FilterOption(FilterField.AvailableSlots, "1", FilterOperation.GreaterOrEqual),
                new FilterOption(FilterField.StringIndex1, PublicMatch, FilterOperation.Equal)
            }
        };

        CurrentSession = await MultiplayerService.Instance.MatchmakeSessionAsync(
            quickJoinOptions, CreateSessionOptions(false));

        await ExitIfRequestedAsync();
        WatchConnection();

        if (CurrentSession.IsHost)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnectedToHost;
            await Task.Yield();
            await ExitIfRequestedAsync();
            TryStartGame();
        }

        return CurrentSession;
    }

    public async Task<ISession> CreateRoomAsync()
    {
        IsAutomaticMatch = false;

        await SignInAsync();
        await ExitIfRequestedAsync();

        CurrentSession = await MultiplayerService.Instance.CreateSessionAsync(CreateSessionOptions(true));

        await ExitIfRequestedAsync();

        WatchConnection();

        return CurrentSession;
    }

    public async Task<ISession> JoinRoomAsync(string joinCode)
    {
        IsAutomaticMatch = false;
        await SignInAsync();
        await ExitIfRequestedAsync();

        CurrentSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(
            joinCode.Trim().ToUpperInvariant(), new JoinSessionOptions { Type = SessionType });

        await ExitIfRequestedAsync();
        WatchConnection();

        return CurrentSession;
    }

    private async Task LockCurrentSessionAsync()
    {
        try
        {
            IHostSession hostSession = CurrentSession.AsHost();
            hostSession.IsLocked = true;
            await hostSession.SavePropertiesAsync();
        }
        catch (Exception exception)
        {
            Debug.LogError($"게임 세션 잠금에 실패했습니다: {exception.Message}");
        }
    }

    private async Task ExitIfRequestedAsync()
    {
        if (!_isMainMenuExitRequested) return; // 사용자가 매칭 종료버튼을 누르지 않았다면 종료안함

        await ExitMainMenuSessionAsync(); // 종료 상황 시 종료
        throw new OperationCanceledException(); // 작업이 예상치 않게 종료되엇다는 걸 던지며 catch 구문을 실행하게 만듬 
    }

    private void WatchConnection()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        networkManager.OnTransportFailure += OnTransportFailure;
        networkManager.OnClientDisconnectCallback += OnClientDisconnected;
        MultiplayerService.Instance.SessionRemoved += OnSessionRemoved;
    }

    //네트워크 통신 계층 장애
    private void OnTransportFailure()
    {
        ReturnToMainMenu();
    }

    // 클라이언트 접속 종료
    private void OnClientDisconnected(ulong clientId)
    {
        if (clientId == NetworkManager.Singleton.LocalClientId) // 연결이 끊긴 사람이 나인지 확인 -> 호스트일 때 다른 클라이언트가 끊겨도 OnClientDisconnected가 들어옴
            ReturnToMainMenu();
    }

    // 세션 삭제
    private void OnSessionRemoved(ISession session)
    {
        if (session == CurrentSession) // 내가 속한 세션이 종료되면 종료
            ReturnToMainMenu();
    }

    private async Task ReturnToMainMenuAsync(bool reloadScene = true)
    {
        NetworkManager networkManager = NetworkManager.Singleton;
        ISession session = CurrentSession;

        try
        {
            MultiplayerService.Instance.SessionRemoved -= OnSessionRemoved;

            await ShutdownNetworkAsync(networkManager); // 네트워크 매니저 정리
            await CleanupSessionAsync(session); // 세션 클리어
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"세션 정리 중 오류가 발생했습니다: {exception.Message}");
        }

        CurrentSession = null;
        IsAutomaticMatch = false;
        _isGameStarting = false;
        _isMainMenuExitRequested = false;

        if (reloadScene == true) // 씬 전환 시 정리하는 것
        {
            GameManager.Instance.scoreManager.Reset();
            GameManager.Instance.objectPoolManager.Clear();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            SceneManager.LoadScene(_gameData.LoadingSceneName);
        }

        _isReturningToMainMenu = false;
    }

    private async Task ShutdownNetworkAsync(NetworkManager networkManager)
    {
        if (networkManager != null)
        {
            networkManager.OnTransportFailure -= OnTransportFailure;
            networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            networkManager.OnClientConnectedCallback -= OnClientConnectedToHost;
        }

        await Task.Yield(); // 현재 콜백의 실행을 마칠 수 있도록 양보한다.

        if (networkManager != null && networkManager.IsListening && !networkManager.ShutdownInProgress)
            networkManager.Shutdown();

        while (networkManager != null && (networkManager.IsListening || networkManager.ShutdownInProgress))
            await Task.Yield(); // 네트워크가 종료될 때까지 기다린다.
    }

    private async Task CleanupSessionAsync(ISession session)
    {
        if (session != null && session.State == SessionState.Connected)
            await (session.IsHost ? session.AsHost().DeleteAsync() : session.LeaveAsync());
    }

    private async void OnClientConnectedToHost(ulong clientId)    
    {
        // 연결 콜백이 끝나야 진행 중인 씬 동기화 이벤트도 종료된다.
        await Task.Yield();
        TryStartGame();
    }

    private void TryStartGame()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        if (_isReturningToMainMenu || _isMainMenuExitRequested || !IsAutomaticMatch || !CurrentSession.IsHost || _isGameStarting ||
            networkManager.ConnectedClientsList.Count < _gameData.MinimumMatchPlayers)
            return;

        SceneEventProgressStatus status = networkManager.SceneManager.LoadScene(
            _gameData.LoadingSceneName, LoadSceneMode.Single);

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"자동 매칭 로딩 씬을 열지 못했습니다: {status}");
            return;
        }

        _isGameStarting = true;
        networkManager.OnClientConnectedCallback -= OnClientConnectedToHost;
    }

    private SessionOptions CreateSessionOptions(bool isPrivate)
    {
        var options = new SessionOptions
        {
            MaxPlayers = _gameData.MaxPlayers,
            Type = SessionType,
            IsPrivate = isPrivate
        };

        if (!isPrivate)
        {
            options.SessionProperties = new Dictionary<string, SessionProperty>
            {
                { MatchTypeProperty, new SessionProperty(PublicMatch, VisibilityPropertyOptions.Public, PropertyIndex.String1) }
            };
        }

        return options.WithRelayNetwork();
    }

    private async Task SignInAsync()
    {
        await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }
}
