using UnityEngine;

// 몬스터 피격 반응 — 상·하체 분리가 없어 경직이 전신을 멈춘다
public class MonsterDamage : EntityDamage
{
    [SerializeField] private float _fHealthGift = 50f;
    [SerializeField] private float _fManaGift = 50f;
    [SerializeField] private float _fGiftIconDuration = 2f;   // 즉시 회복이라 지속시간이 없어 아이콘만 잠시 보여주는 시간(초)
    protected override void OnDeath()
    {
        if(_damageInfo.Attacker == null) return;

        Gift();

    }

    protected override void OnHit(IDamagable.DamageInfo damageInfo)
    {
        LookAtAttacker(damageInfo.Attacker);
    }

    // 공격자 쪽으로 yaw만 즉시 스냅한다
    // 타격 지점이 아니라 공격자를 기준으로 잡는 이유 — 발밑 장판은 타격 지점이 몸 안이라 방향이 사라진다
    private void LookAtAttacker(Transform attacker)
    {
        Vector3 vFlat = attacker.position - transform.position;
        vFlat.y = 0f;

        if(vFlat.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.LookRotation(vFlat);
    }

    private void Gift()
    {
        Player player = _damageInfo.Attacker.GetComponent<Player>();
        if(player == null || player._damagable._isDead == true) return;

        player._level.GainExp(GameManager.Instance.GameData.LevelExpTable.GoblinKillExp, BodyCenter);

        Stat playerStat = player._stat;
        if(playerStat.Heal(_fHealthGift) > 0f)
            player._statusEffects.Show(StatusEffectType.HEAL, _fGiftIconDuration);
        if(playerStat.RecoverMana(_fManaGift) > 0f)
            player._statusEffects.Show(StatusEffectType.MANA_RECOVERY, _fGiftIconDuration);
        player._effector.PlayPoolEffect(PoolObjectType.HEAL_EFFECT);
    }
}
