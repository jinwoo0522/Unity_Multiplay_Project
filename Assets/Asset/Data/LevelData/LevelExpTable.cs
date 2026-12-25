using UnityEngine;

// 모든 캐릭터가 공유하는 레벨별 요구 경험치와 획득 경험치
[CreateAssetMenu(fileName = "LevelExpTable", menuName = "Scriptable Objects/LevelExpTable")]
public class LevelExpTable : ScriptableObject
{
    // 요구 경험치 칸 수가 곧 최대 레벨을 정한다 (19칸 = 20레벨)
    public int MaxLevel => _requiredExps.Length + 1;
    public int PlayerKillExp => _iPlayerKillExp;
    public int GoblinKillExp => _iGoblinKillExp;
    public int PropBreakExp => _iPropBreakExp;
    public float OrbHomeSeconds => _fOrbHomeSeconds;

    [SerializeField] private int[] _requiredExps;   // 0번 칸 = 1레벨에서 2레벨로 오를 때 필요한 경험치

    [Header("획득 경험치")]
    [SerializeField] private int _iPlayerKillExp = 100;
    [SerializeField] private int _iGoblinKillExp = 50;
    [SerializeField] private int _iPropBreakExp = 2;   // 상자·항아리 하나

    // 서버의 지급 시각과 클라이언트의 구슬 연출이 함께 쓰는 값
    [Header("경험치 구슬")]
    [SerializeField, Min(1)] private int _iExpPerOrb = 5;         // 구슬 하나에 담기는 양 — 획득량이 아니라 구슬 개수를 정한다
    [SerializeField, Min(1)] private int _iMaxOrbCount = 12;
    [SerializeField] private float _fOrbFloatSeconds = 0.6f;      // 떠 있는 시간
    [SerializeField] private float _fOrbHomeSeconds = 0.5f;       // 몸으로 빨려 들어가는 시간
    [SerializeField] private float _fOrbIntervalSeconds = 0.06f;  // 구슬마다 출발이 늦어지는 간격

    // 다음 레벨까지 필요한 경험치 — 최대 레벨이면 0
    public int GetRequiredExp(int iLevel)
    {
        return iLevel < MaxLevel ? _requiredExps[iLevel - 1] : 0;
    }

    public int GetOrbCount(int iExp)
    {
        return Mathf.Clamp(Mathf.CeilToInt((float)iExp / _iExpPerOrb), 1, _iMaxOrbCount);
    }

    // 뒤 순번일수록 오래 떠 있다가 차례로 들어온다
    public float GetOrbFloatSeconds(int iOrbIndex)
    {
        return _fOrbFloatSeconds + _fOrbIntervalSeconds * iOrbIndex;
    }
}
