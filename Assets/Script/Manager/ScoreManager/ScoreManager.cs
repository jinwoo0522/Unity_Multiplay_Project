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
    public void AddPlayer(ulong clientId) => AddPlayer(clientId, PlayerNameStorage.Fallback(clientId));

    // 디버그 씬 더미처럼 접속 클라이언트가 아닌 항목은 이름을 직접 넘긴다
    public void AddPlayer(ulong clientId, string name)
    {
        if (_scores.ContainsKey(clientId)) return;
        _scores[clientId] = new ScoreData
        {
            clientId = clientId,
            name     = name
        };
        Changed?.Invoke(clientId);
    }

    // 오너가 보낸 이름을 서버가 검증한 뒤 반영 — 점수판·킬로그가 이 이름을 쓴다
    public void SetName(ulong clientId, string name)
    {
        if (!_scores.TryGetValue(clientId, out ScoreData data)) return;
        data.name = name;
        Changed?.Invoke(clientId);
    }

    // 레벨은 PlayerLevel이 ScoreData에 직접 기록하므로 점수판 갱신만 알린다
    public void NotifyLevelChanged(ulong clientId)
    {
        // 세션 종료로 점수가 먼저 지워진 뒤 플레이어가 디스폰될 수 있다
        if (!_scores.ContainsKey(clientId)) return;
        Changed?.Invoke(clientId);
    }

    public void AddRoundWin(ulong clientId)
    {
        if (!_scores.TryGetValue(clientId, out ScoreData data)) return;
        data.roundWins++;
        Changed?.Invoke(clientId);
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
