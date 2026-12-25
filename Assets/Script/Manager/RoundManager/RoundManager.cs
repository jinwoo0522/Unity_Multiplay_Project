using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class RoundManager : NetworkBehaviour
{
    public enum RoundPhase : byte
    {
        WAITING,
        PREPARING,
        PLAYING,
        RESULT,
        GAME_OVER
    }

    public static RoundManager Instance { get; private set; }
    public RoundPhase Phase => _phase.Value;
    public int RoundNumber => _roundNumber.Value;
    public int PlayerCount => _playerCount.Value;
    public int SurvivorCount => _survivorCount.Value;
    public double PhaseEndTime => _phaseEndTime.Value;
    public string Announcement => _announcement.Value.ToString();
    public bool IsCombatActive => IsSpawned && _phase.Value == RoundPhase.PLAYING;
    public int LeaderPoints => _leaderPoints.Value;
    public int WinningPoints => _roundData.WinningPoints;

    internal bool CanStartRound => _isInitialLoadComplete &&
        _readyClients.Count >= GameManager.Instance.GameData.MinimumMatchPlayers;

    [SerializeField] private PlayerSpawner _playerSpawner;
    [SerializeField] private MonsterSpawner _monsterSpawner;
    [SerializeField] private RoundData _roundData;

    private readonly NetworkVariable<RoundPhase> _phase = new();
    private readonly NetworkVariable<int> _roundNumber = new(1);
    private readonly NetworkVariable<int> _playerCount = new();
    private readonly NetworkVariable<int> _survivorCount = new();
    private readonly NetworkVariable<double> _phaseEndTime = new();
    private readonly NetworkVariable<FixedString512Bytes> _announcement = new();
    private readonly NetworkVariable<int> _leaderPoints = new();   // 선두 플레이어 승점 — 점수판 "우승까지 N승" 표시용
    private readonly Dictionary<ulong, int> _roundPoints = new();
    private readonly HashSet<ulong> _readyClients = new();
    private readonly HashSet<ulong> _deadPlayers = new();
    private readonly List<ulong> _deathsThisFrame = new();
    private RoundFSM _fsm;
    private double _initialWaitingEndTime;
    private bool _hasStartedWithMultiplePlayers;
    private bool _isInitialLoadComplete;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        NetworkManager.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
        NetworkManager.SceneManager.OnLoadComplete += OnLoadComplete;
        NetworkManager.SceneManager.OnLoadEventCompleted += OnLoadEventCompleted;
        NetworkManager.SceneManager.OnSynchronizeComplete += OnSynchronizeComplete;

        _playerCount.Value = NetworkManager.ConnectedClientsList.Count;
        _hasStartedWithMultiplePlayers = _playerCount.Value >= GameManager.Instance.GameData.MinimumMatchPlayers;
        _fsm = new RoundFSM(this);
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.SceneManager.OnLoadComplete -= OnLoadComplete;
            NetworkManager.SceneManager.OnLoadEventCompleted -= OnLoadEventCompleted;
            NetworkManager.SceneManager.OnSynchronizeComplete -= OnSynchronizeComplete;
        }

        if (Instance == this)
            Instance = null;
    }

    public void NotifyDeath(ulong clientId)
    {
        if (!IsServer || _phase.Value != RoundPhase.PLAYING || !_deadPlayers.Add(clientId)) return;
        _deathsThisFrame.Add(clientId);
        RefreshSurvivorCount();
    }

    public void ReturnToSpawn(Player player)
    {
        // 넉백·에어본이 남아 있으면 스폰 지점에서 다시 밀려난다
        player._crowdController.RestoreAll();
        player.GetComponent<PlayerMovement>().Teleport(_playerSpawner.GetSpawnPosition(player.OwnerClientId));
    }

    internal void SetPhase(RoundPhase phase)
    {
        _phase.Value = phase;
    }

    internal void BeginWaiting()
    {
        _initialWaitingEndTime = NetworkManager.ServerTime.Time + _roundData.WaitingSeconds;
        _phaseEndTime.Value = _initialWaitingEndTime;
    }

    internal void StartRound(bool isRespawn)
    {
        if (isRespawn)
            _roundNumber.Value++;
        else
            GameManager.Instance.sessionManager.LockCurrentSession();
    }

    internal void PrepareRound()
    {
        foreach (Skill skill in FindObjectsByType<Skill>(FindObjectsSortMode.None))
        {
            if (skill.NetworkObject.IsSpawned)
                skill.NetworkObject.Despawn();
        }
        _playerSpawner.DespawnPlayers();
        _playerSpawner.SpawnPlayers(_readyClients.ToList());
        foreach (BreakableProp prop in FindObjectsByType<BreakableProp>(FindObjectsSortMode.None))
            prop.Restore();
        _monsterSpawner.RespawnGoblins();

        _deadPlayers.Clear();
        _deathsThisFrame.Clear();
        RefreshSurvivorCount();
        _announcement.Value = default;
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.PreparationSeconds;
    }

    internal void BeginCombat()
    {
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.RoundSeconds;
    }

    internal void ReturnToMainMenu()
    {
        GameManager.Instance.sessionManager.ReturnToMainMenu();
    }

    internal List<ulong> GetSurvivors()
    {
        return NetworkManager.ConnectedClientsIds
            .Where(clientId => !_deadPlayers.Contains(clientId)).ToList();
    }

    private void RefreshSurvivorCount()
    {
        _survivorCount.Value = GetSurvivors().Count;
    }

    internal bool TryGetRoundWinners(double dServerTime, out List<ulong> winners)
    {
        if (_deathsThisFrame.Count > 0)
        {
            List<ulong> survivors = GetSurvivors();
            if (survivors.Count <= 1)
            {
                winners = survivors.Count == 1 ? survivors : _deathsThisFrame;
                return true;
            }
        }

        if (dServerTime >= _phaseEndTime.Value)
        {
            winners = new List<ulong>();
            return true;
        }

        winners = default;
        return false;
    }

    internal void ClearDeathsThisFrame()
    {
        _deathsThisFrame.Clear();
    }

    private void Update()
    {
        if (!IsServer || !IsSpawned) return;

        _fsm.Update(NetworkManager.ServerTime.Time);
    }

    private void LateUpdate()
    {
        if (!IsServer || !IsSpawned) return;

        _fsm.LateUpdate(NetworkManager.ServerTime.Time);
    }

    private void OnClientConnected(ulong clientId)
    {
        if (_phase.Value != RoundPhase.WAITING)
        {
            NetworkManager.DisconnectClient(clientId);
            return;
        }

        _playerCount.Value = NetworkManager.ConnectedClientsList.Count;
        _hasStartedWithMultiplePlayers |= _playerCount.Value >= GameManager.Instance.GameData.MinimumMatchPlayers;
    }

    private void OnLoadComplete(ulong clientId, string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode)
    {
        if (sceneName == GameManager.Instance.GameData.GameSceneName)
            MarkClientReady(clientId);
    }

    private void OnLoadEventCompleted(string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (sceneName != GameManager.Instance.GameData.GameSceneName) return;

        _isInitialLoadComplete = true;
        foreach (ulong clientId in clientsCompleted)
            MarkClientReady(clientId);

        _playerSpawner.SpawnPlayers(_readyClients.ToList());
        AccelerateIfFull();
    }

    private void OnSynchronizeComplete(ulong clientId)
    {
        MarkClientReady(clientId);
    }

    private void MarkClientReady(ulong clientId)
    {
        if (_phase.Value != RoundPhase.WAITING)
        {
            NetworkManager.DisconnectClient(clientId);
            return;
        }

        if (!NetworkManager.ConnectedClients.ContainsKey(clientId) || !_readyClients.Add(clientId)) return;

        if (_isInitialLoadComplete)
        {
            _playerSpawner.SpawnPlayers(new[] { clientId });
            AccelerateIfFull();
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        _playerSpawner.ForgetPlayer(clientId);
        _readyClients.Remove(clientId);
        _deadPlayers.Remove(clientId);
        _deathsThisFrame.Remove(clientId);
        _playerCount.Value = NetworkManager.ConnectedClientsList.Count;
        RefreshSurvivorCount();

        if (_playerCount.Value == 1 && _hasStartedWithMultiplePlayers)
        {
            EndGame(NetworkManager.ConnectedClientsIds.First());
            return;
        }

        if (_phase.Value == RoundPhase.WAITING && _playerCount.Value < GameManager.Instance.GameData.MaxPlayers)
            _phaseEndTime.Value = _initialWaitingEndTime;

        _fsm.OnClientDisconnected();
    }

    private void AccelerateIfFull()
    {
        if (_readyClients.Count == GameManager.Instance.GameData.MaxPlayers)
            _phaseEndTime.Value = System.Math.Min(_initialWaitingEndTime,
                NetworkManager.ServerTime.Time + _roundData.FullRoomStartSeconds);
    }

    internal void EndRound(List<ulong> winners)
    {
        if (winners.Count == 0)
        {
            _announcement.Value = $"{_roundNumber.Value} 라운드가 시간 초과로 종료되었습니다.";
        }
        else
        {
            foreach (ulong clientId in winners)
            {
                _roundPoints.TryGetValue(clientId, out int iPoints);
                _roundPoints[clientId] = iPoints + 1;
                GameManager.Instance.scoreManager.AddRoundWin(clientId);
            }
            _leaderPoints.Value = _roundPoints.Values.Max();

            List<ulong> gameWinners = winners
                .Where(clientId => _roundPoints[clientId] >= _roundData.WinningPoints).ToList();
            if (gameWinners.Count > 0)
            {
                EndGame(gameWinners);
                return;
            }

            _announcement.Value = $"{PlayerNames(winners)} 플레이어가 {_roundNumber.Value} 라운드에서 승리했습니다.";
        }

        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.ResultSeconds;
    }

    private void EndGame(ulong winner)
    {
        EndGame(new List<ulong> { winner });
    }

    private void EndGame(List<ulong> winners)
    {
        _announcement.Value = $"{PlayerNames(winners)} 플레이어가 게임에서 승리했습니다.";
        _fsm.RequestGameOver();
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.ResultSeconds;
    }

    private static string PlayerNames(List<ulong> clientIds)
    {
        return string.Join(", ", clientIds.Select(clientId => GameManager.Instance.scoreManager.GetScore(clientId).name));
    }
}
