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
    public double PhaseEndTime => _phaseEndTime.Value;
    public string Announcement => _announcement.Value.ToString();
    public bool IsCombatActive => IsSpawned && _phase.Value == RoundPhase.PLAYING;

    [SerializeField] private PlayerSpawner _playerSpawner;
    [SerializeField] private MonsterSpawner _monsterSpawner;
    [SerializeField] private RoundData _roundData;

    private readonly NetworkVariable<RoundPhase> _phase = new();
    private readonly NetworkVariable<int> _roundNumber = new(1);
    private readonly NetworkVariable<int> _playerCount = new();
    private readonly NetworkVariable<double> _phaseEndTime = new();
    private readonly NetworkVariable<FixedString512Bytes> _announcement = new();
    private readonly Dictionary<ulong, int> _roundPoints = new();
    private readonly HashSet<ulong> _readyClients = new();
    private readonly HashSet<ulong> _deadPlayers = new();
    private readonly List<ulong> _deathsThisFrame = new();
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
        _initialWaitingEndTime = NetworkManager.ServerTime.Time + _roundData.WaitingSeconds;
        _phaseEndTime.Value = _initialWaitingEndTime;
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
    }

    private void Update()
    {
        if (!IsServer) return;

        double dNow = NetworkManager.ServerTime.Time;
        if (_phase.Value == RoundPhase.WAITING && dNow >= _phaseEndTime.Value)
            StartRound(false);
        else if (_phase.Value == RoundPhase.RESULT && dNow >= _phaseEndTime.Value)
            StartRound(true);
        else if (_phase.Value == RoundPhase.PREPARING && dNow >= _phaseEndTime.Value)
        {
            _phaseEndTime.Value = dNow + _roundData.RoundSeconds;
            _phase.Value = RoundPhase.PLAYING;
        }
        else if (_phase.Value == RoundPhase.GAME_OVER && dNow >= _phaseEndTime.Value)
            GameManager.Instance.sessionManager.ReturnToMainMenu();
    }

    private void LateUpdate()
    {
        if (!IsServer || _phase.Value != RoundPhase.PLAYING) return;

        if (_deathsThisFrame.Count > 0)
        {
            List<ulong> survivors = NetworkManager.ConnectedClientsIds
                .Where(clientId => !_deadPlayers.Contains(clientId)).ToList();

            if (survivors.Count == 1)
                EndRound(survivors);
            else if (survivors.Count == 0)
                EndRound(_deathsThisFrame);
        }

        if (_phase.Value == RoundPhase.PLAYING && NetworkManager.ServerTime.Time >= _phaseEndTime.Value)
            EndRound(new List<ulong>());

        _deathsThisFrame.Clear();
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

        if (_playerCount.Value == 1 && _hasStartedWithMultiplePlayers)
        {
            EndGame(NetworkManager.ConnectedClientsIds.First());
            return;
        }

        if (_phase.Value == RoundPhase.WAITING && _playerCount.Value < GameManager.Instance.GameData.MaxPlayers)
            _phaseEndTime.Value = _initialWaitingEndTime;

        if (_phase.Value == RoundPhase.PLAYING)
        {
            List<ulong> survivors = NetworkManager.ConnectedClientsIds
                .Where(connectedId => !_deadPlayers.Contains(connectedId)).ToList();
            if (survivors.Count == 1)
                EndRound(survivors);
        }
    }

    private void AccelerateIfFull()
    {
        if (_readyClients.Count == GameManager.Instance.GameData.MaxPlayers)
            _phaseEndTime.Value = System.Math.Min(_initialWaitingEndTime,
                NetworkManager.ServerTime.Time + _roundData.FullRoomStartSeconds);
    }

    private void StartRound(bool isRespawn)
    {
        if (!_isInitialLoadComplete || _readyClients.Count < GameManager.Instance.GameData.MinimumMatchPlayers) return;

        if (isRespawn)
            _roundNumber.Value++;
        else
            GameManager.Instance.sessionManager.LockCurrentSession();

        _phase.Value = RoundPhase.PREPARING;
        foreach (Skill skill in FindObjectsByType<Skill>(FindObjectsSortMode.None))
        {
            if (skill.NetworkObject.IsSpawned)
                skill.NetworkObject.Despawn();
        }
        _playerSpawner.DespawnPlayers();
        _playerSpawner.SpawnPlayers(_readyClients.ToList());
        _monsterSpawner.RespawnGoblins();

        _deadPlayers.Clear();
        _deathsThisFrame.Clear();
        _announcement.Value = default;
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.PreparationSeconds;
    }

    private void EndRound(List<ulong> winners)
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
            }

            List<ulong> gameWinners = winners
                .Where(clientId => _roundPoints[clientId] >= _roundData.WinningPoints).ToList();
            if (gameWinners.Count > 0)
            {
                EndGame(gameWinners);
                return;
            }

            _announcement.Value = $"{PlayerNames(winners)} 플레이어가 {_roundNumber.Value} 라운드에서 승리했습니다.";
        }

        _phase.Value = RoundPhase.RESULT;
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.ResultSeconds;
    }

    private void EndGame(ulong winner)
    {
        EndGame(new List<ulong> { winner });
    }

    private void EndGame(List<ulong> winners)
    {
        _announcement.Value = $"{PlayerNames(winners)} 플레이어가 게임에서 승리했습니다.";
        _phase.Value = RoundPhase.GAME_OVER;
        _phaseEndTime.Value = NetworkManager.ServerTime.Time + _roundData.ResultSeconds;
    }

    private static string PlayerNames(List<ulong> clientIds)
    {
        return string.Join(", ", clientIds.Select(clientId => $"client : {clientId}"));
    }
}
