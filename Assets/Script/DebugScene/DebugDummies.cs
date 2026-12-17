using System.Collections.Generic;
using Unity.Netcode;

// 디버그 씬에서 소환한 더미 플레이어 목록 — 더미는 호스트 소유라 OwnerClientId가 호스트와 겹친다
// 점수판·킬로그가 별도 플레이어로 다루도록 가짜 점수 ID를 매기고, 호스트 입력·카메라가 더미에 붙지 않게 구분한다
// 실제 게임에서는 비어 있어 모든 조회가 OwnerClientId·ConnectedClients로 그대로 이어진다
public static class DebugDummies
{
    private const ulong FirstScoreId = 1000;   // 디버그 씬의 실제 클라이언트 ID(호스트 0)와 겹치지 않는 시작값

    private static readonly Dictionary<NetworkObject, ulong> _scoreIds = new();
    private static readonly Dictionary<ulong, NetworkObject> _dummies = new();

    // 스폰 전에 호출해야 OnNetworkSpawn에서 더미로 인식된다
    public static ulong Register(NetworkObject dummy)
    {
        ulong scoreId = FirstScoreId + (ulong)_dummies.Count;
        _scoreIds.Add(dummy, scoreId);
        _dummies.Add(scoreId, dummy);
        return scoreId;
    }

    public static void Clear()
    {
        _scoreIds.Clear();
        _dummies.Clear();
    }

    public static bool IsDummy(NetworkObject player) => _scoreIds.ContainsKey(player);

    // 이 기기에서 입력·카메라를 붙일 플레이어인지 — 더미는 호스트 소유여도 제외한다
    public static bool IsLocalControlled(NetworkObject player) => player.IsOwner && IsDummy(player) == false;

    public static ulong GetScoreId(NetworkObject player)
    {
        return _scoreIds.TryGetValue(player, out ulong scoreId) ? scoreId : player.OwnerClientId;
    }

    public static NetworkObject GetPlayerObject(ulong scoreId)
    {
        return _dummies.TryGetValue(scoreId, out NetworkObject dummy)
            ? dummy
            : NetworkManager.Singleton.ConnectedClients[scoreId].PlayerObject;
    }

    // 실제 플레이어는 기존 표기("client : ID")를 그대로 쓴다
    public static string GetDisplayName(NetworkObject player)
    {
        return _scoreIds.TryGetValue(player, out ulong scoreId)
            ? $"더미 {scoreId - FirstScoreId + 1}"
            : $"client : {player.OwnerClientId}";
    }
}
