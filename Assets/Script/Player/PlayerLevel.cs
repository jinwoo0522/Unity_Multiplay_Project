using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

// 플레이어 레벨·경험치 — 서버가 누적·레벨업을 처리하고 캐릭터별 성장 수치를 Stat에 더한다
// 라운드마다 플레이어를 새로 소환하므로 진행도는 ScoreData에 보관하고 스폰 때 다시 적용한다
public class PlayerLevel : NetworkBehaviour
{
    public int Level => _iLevel.Value;
    public int Exp => _iExp.Value;
    public int RequiredExp => ExpTable.GetRequiredExp(Level);   // 최대 레벨이면 0
    public event Action Changed;

    private static LevelExpTable ExpTable => GameManager.Instance.GameData.LevelExpTable;

    private readonly NetworkVariable<int> _iLevel = new(1);
    private readonly NetworkVariable<int> _iExp = new();
    private Stat _stat;
    private IDamagable _damagable;
    private EntityEffector _effector;
    private CharacterController _cct;
    private ScoreData _progress;   // 서버 전용
    private int _iPendingExp;      // 구슬이 아직 도착하지 않아 지급되지 않은 경험치 (서버 전용)

    public override void OnNetworkSpawn()
    {
        _iLevel.OnValueChanged += HandleValueChanged;
        _iExp.OnValueChanged += HandleValueChanged;
    }

    public override void OnNetworkDespawn()
    {
        _iLevel.OnValueChanged -= HandleValueChanged;
        _iExp.OnValueChanged -= HandleValueChanged;

        // 구슬이 날아오는 도중 라운드가 바뀌어도 이미 얻은 경험치는 잃지 않게 한다
        if (_iPendingExp <= 0) return;
        AddProgress(_iPendingExp);
        _iPendingExp = 0;
    }

    // 획득 지점에서 구슬을 내보내고, 구슬이 몸에 도착하는 시각에 맞춰 경험치를 나눠 지급한다
    public void GainExp(int iAmount, Vector3 vSource)
    {
        if (IsServer == false) return;
        // 디버그 씬에는 RoundManager가 없다
        if (RoundManager.Instance != null && RoundManager.Instance.IsCombatActive == false) return;
        if (Level >= ExpTable.MaxLevel) return;

        int iOrbCount = ExpTable.GetOrbCount(iAmount);
        _iPendingExp += iAmount;
        StartCoroutine(AbsorbOrbs(iAmount, iOrbCount));
        SpawnOrbs_ClientRpc(vSource, iOrbCount);
    }

    protected override void OnNetworkPostSpawn()
    {
        if (IsServer == false) return;

        // Stat이 OnNetworkSpawn에서 기본값을 채운 뒤에 더해야 하므로 PostSpawn에서 적용한다
        _progress = GameManager.Instance.scoreManager.GetScore(DebugDummies.GetScoreId(NetworkObject));
        ApplyGrowth(_progress.level - 1);
        SyncProgress();
    }

    private void Awake()
    {
        _stat = GetComponent<Stat>();
        _damagable = GetComponent<IDamagable>();
        _effector = GetComponent<EntityEffector>();
        _cct = GetComponent<CharacterController>();
    }

    private IEnumerator AbsorbOrbs(int iAmount, int iOrbCount)
    {
        float fStartTime = Time.time;

        for (int i = 0; i < iOrbCount; i++)
        {
            float fArriveTime = fStartTime + ExpTable.GetOrbFloatSeconds(i) + ExpTable.OrbHomeSeconds;
            while (Time.time < fArriveTime)
                yield return null;

            // 나누어떨어지지 않아도 합계가 정확히 iAmount가 되도록 누적값의 차이로 나눈다
            int iPart = iAmount * (i + 1) / iOrbCount - iAmount * i / iOrbCount;
            _iPendingExp -= iPart;
            AbsorbExp(iPart);
        }
    }

    [ClientRpc]
    private void SpawnOrbs_ClientRpc(Vector3 vSource, int iOrbCount)
    {
        for (int i = 0; i < iOrbCount; i++)
        {
            ExpOrb orb = GameManager.Instance.objectPoolManager.Get<ExpOrb>(PoolObjectType.EXP_ORB);
            orb.Play(vSource, _cct, ExpTable.GetOrbFloatSeconds(i), ExpTable.OrbHomeSeconds);
        }
    }

    private void AbsorbExp(int iAmount)
    {
        int iLevelCount = AddProgress(iAmount);
        ApplyGrowth(iLevelCount);
        SyncProgress();

        if (iLevelCount > 0 && _damagable._isDead == false)
            _effector.PlayAttachedPoolEffect(PoolObjectType.LEVEL_UP_EFFECT, Vector3.zero, Quaternion.identity);
    }

    // 보관 중인 진행도에 더하고 오른 레벨 수를 돌려준다
    private int AddProgress(int iAmount)
    {
        int iPrevLevel = _progress.level;
        _progress.exp += iAmount;

        while (_progress.level < ExpTable.MaxLevel && _progress.exp >= ExpTable.GetRequiredExp(_progress.level))
        {
            _progress.exp -= ExpTable.GetRequiredExp(_progress.level);
            _progress.level++;
        }

        if (_progress.level >= ExpTable.MaxLevel)
            _progress.exp = 0;

        if (_progress.level > iPrevLevel)
            GameManager.Instance.scoreManager.NotifyLevelChanged(_progress.clientId);

        return _progress.level - iPrevLevel;
    }

    private void ApplyGrowth(int iLevelCount)
    {
        if (iLevelCount <= 0) return;

        LevelGrowthData growth = ((Player_Data)_stat._data).LevelGrowth;
        // 최대치를 먼저 올려야 머리 위 체력바에 피해 잔상이 남지 않는다
        _stat.Add_Stat(Stat.STAT_TAG.MAX_HP, growth.MaxHp * iLevelCount);
        _stat.Add_Stat(Stat.STAT_TAG.MAX_MP, growth.MaxMana * iLevelCount);
        _stat.Add_Stat(Stat.STAT_TAG.SKILL_DAMAGE, growth.SkillDamage * iLevelCount);
        _stat.Add_Stat(Stat.STAT_TAG.WALK_SPEED, growth.MoveSpeed * iLevelCount);
        _stat.Add_Stat(Stat.STAT_TAG.RUN_SPEED, growth.MoveSpeed * iLevelCount);

        // 죽은 뒤 레벨이 올라도 시체가 되살아나지 않게 한다
        if (_damagable._isDead == true) return;

        _stat.Add_Stat(Stat.STAT_TAG.HP, growth.MaxHp * iLevelCount);
        _stat.Add_Stat(Stat.STAT_TAG.MP, growth.MaxMana * iLevelCount);
    }

    private void SyncProgress()
    {
        _iLevel.Value = _progress.level;
        _iExp.Value = _progress.exp;
    }

    private void HandleValueChanged(int iPrevious, int iCurrent) => Changed?.Invoke();
}
