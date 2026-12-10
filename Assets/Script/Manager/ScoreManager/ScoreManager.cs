using System;
using System.Collections.Generic;

// 서버 권위 점수 집계 — 모든 호출부에서 IsServer 가드 필요
// GameManager.scoreManager를 통해 접근
public class ScoreManager
{
    // 항목 변경 시 해당 clientId 발행 — Scoreboard가 구독해 NetworkList upsert
    public event Action<ulong> Changed;

    // 플레이어가 플레이어를 처치할 때만 발행 (자해 제외) — KillFeed가 구독
    public event Action<ulong, ulong> Killed;

    private readonly Dictionary<ulong, ScoreData> _scores = new();

    // 스폰 시 1회 호출 — 이름은 내부에서 생성하므로 호출부는 이름 불필요
    public void AddPlayer(ulong clientId)
    {
        if (_scores.ContainsKey(clientId)) return;
        _scores[clientId] = new ScoreData
        {
            clientId = clientId,
            name     = $"client : {clientId}"
        };
        Changed?.Invoke(clientId);
    }

    public void AddDamage(ulong attackerId, float amount)
    {
        if (!_scores.TryGetValue(attackerId, out ScoreData data)) return;
        data.damageDealt += amount;
        Changed?.Invoke(attackerId);
    }

    // killerId == victimId(자해) 시 킬 미집계, 데스는 정상 집계
    public void RegisterKill(ulong killerId, ulong victimId)
    {
        if (_scores.TryGetValue(killerId, out ScoreData killer) && killerId != victimId)
        {
            killer.kills++;
            Changed?.Invoke(killerId);
            Killed?.Invoke(killerId, victimId);
        }

        RegisterDeath(victimId);
    }

    // 플레이어가 아닌 원인(몬스터·낙사)으로 죽었을 때 — 데스만 집계
    public void RegisterDeath(ulong victimId)
    {
        if (_scores.TryGetValue(victimId, out ScoreData victim))
        {
            victim.deaths++;
            Changed?.Invoke(victimId);
        }
    }

    public ScoreData GetScore(ulong clientId)
    {
        _scores.TryGetValue(clientId, out ScoreData data);
        return data;
    }

    public IReadOnlyDictionary<ulong, ScoreData> GetAllScores() => _scores;

    public void Reset()
    {
        _scores.Clear();
    }
}
