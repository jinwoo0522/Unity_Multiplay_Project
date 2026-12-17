using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerSpawner : NetworkBehaviour
{
    [SerializeField] private GameObject[] _playerPrefabs;
    [SerializeField] private Transform[] _spawnPoints;
    [SerializeField] private int _iForcedCharacterIndex = -1;   // 테스트용 — 0 이상이면 해당 캐릭터만 스폰, -1이면 무작위
    private readonly Dictionary<ulong, int> _occupiedPoints = new();

    public void SpawnPlayers(IReadOnlyList<ulong> clientIds)
    {
        if (!IsServer) return;

        List<int> availablePoints = new();
        for (int i = 0; i < _spawnPoints.Length; i++)
        {
            if (!_occupiedPoints.ContainsValue(i))
                availablePoints.Add(i);
        }

        foreach (ulong clientId in clientIds)
        {
            if (_occupiedPoints.ContainsKey(clientId)) continue;

            int iPoint = Random.Range(0, availablePoints.Count);
            int iSpawnPoint = availablePoints[iPoint];
            Transform spawnPoint = _spawnPoints[iSpawnPoint];
            availablePoints.RemoveAt(iPoint);

            int iCharacter = _iForcedCharacterIndex >= 0 ? _iForcedCharacterIndex : Random.Range(0, _playerPrefabs.Length);
            GameObject player = Instantiate(_playerPrefabs[iCharacter], spawnPoint.position, spawnPoint.rotation);
            // 호스트 자신의 이름 ServerRpc는 스폰 도중 바로 실행될 수 있어 점수 항목을 먼저 만든다
            GameManager.Instance.scoreManager.AddPlayer(clientId);
            player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId);
            _occupiedPoints.Add(clientId, iSpawnPoint);
        }
    }

    public void DespawnPlayers()
    {
        if (!IsServer) return;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            NetworkObject player = client.PlayerObject;
            if (player != null)
                player.Despawn(true);
        }

        _occupiedPoints.Clear();
    }

    public Vector3 GetSpawnPosition(ulong clientId) => _spawnPoints[_occupiedPoints[clientId]].position;

    public void ForgetPlayer(ulong clientId) => _occupiedPoints.Remove(clientId);
}
