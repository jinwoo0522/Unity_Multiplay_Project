using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class UserScrollbar : NetworkBehaviour
{
    [SerializeField]
    private Button StartBtn;
    [SerializeField]
    private GameObject UserCountText;
    [SerializeField]
    private LobbyPlayerEntry _entryPrefab;
    private TextMeshProUGUI UserCountUI;
    private ScrollRect scrollRect;

    private readonly NetworkList<LobbyPlayer> _players = new();

    private void Awake()
    {
       scrollRect = gameObject.GetComponent<ScrollRect>();

       if(scrollRect == null)
            Debug.Log("scrollRect Null 발생!");

       UserCountUI = UserCountText. GetComponent<TextMeshProUGUI>();

       if(UserCountUI == null)
            Debug.Log("UserCountText TextMeshProUGUI Null 발생!");

    }

    public override void OnNetworkSpawn()
    {
        if (NetworkManager.Singleton == null)
            Debug.Log("네트워크 매니저 NULL , UserScrollbar.cs");

        NetworkManager.Singleton.OnConnectionEvent += AddUser;

        StartBtn.onClick.AddListener(()
            =>
        {
            NetworkManager.Singleton.SceneManager.LoadScene(GameManager.Instance.GameData.LoadingSceneName,
            UnityEngine.SceneManagement.LoadSceneMode.Single);
            
            NetworkManager.Singleton.OnConnectionEvent -= AddUser;
        });

        if(IsServer)
            _players.Clear();   // 방을 나갔다가 다시 만들면 이전 참가자가 남아 있다

        _players.OnListChanged += OnPlayersChanged;
        RefreshPlayers();

        SubmitName_Rpc(PlayerNameStorage.Name);
    }
    public override void OnNetworkDespawn()
    {
        _players.OnListChanged -= OnPlayersChanged;
        NetworkManager.Singleton.OnConnectionEvent -= AddUser;
    }

    public void AddUser(NetworkManager nm, ConnectionEventData data)
    {
        if(IsHost == true && !GameManager.Instance.sessionManager.IsAutomaticMatch && _players.Count >= 1)
        {
            StartBtn.gameObject.SetActive(true);
        }

        if(IsServer == true && data.EventType == ConnectionEvent.ClientDisconnected)
            RemovePlayer(data.ClientId);
    }

    // 클라이언트가 보낸 이름은 신뢰하지 않고 서버가 같은 규칙으로 다시 검증한다
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void SubmitName_Rpc(FixedString32Bytes rawName, RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;
        string strName = PlayerNameStorage.TryNormalize(rawName.ToString(), out string strValid)
            ? strValid
            : PlayerNameStorage.Fallback(clientId);

        RemovePlayer(clientId);
        _players.Add(new LobbyPlayer { clientId = clientId, name = strName });
    }

    private void RemovePlayer(ulong clientId)
    {
        for (int i = _players.Count - 1; i >= 0; i--)
        {
            if (_players[i].clientId == clientId)
                _players.RemoveAt(i);
        }
    }

    private void OnPlayersChanged(NetworkListEvent<LobbyPlayer> changeEvent)
    {
        RefreshPlayers();
    }

    private void RefreshPlayers()
    {
        foreach (Transform child in scrollRect.content)
            Destroy(child.gameObject);

        foreach (LobbyPlayer player in _players)
            Instantiate(_entryPrefab, scrollRect.content, false).SetName(player.name.ToString());

        UserCountUI.text = $"{_players.Count} / {GameManager.Instance.GameData.MaxPlayers}";
    }

}
