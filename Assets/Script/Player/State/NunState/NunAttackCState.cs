using UnityEngine;

// 기본공격 3타(마지막) — 애니메이션 종료 즉시 Idle, 진입 후 일정 시간이 지나면 스킬로 캔슬 가능
public class NunAttackCState : NunAttackBaseState
{
    protected override uint StateType => (uint)NUN.StateType.ATTACK_C;
    protected override float fAnimSpeed => 1.0f;   // 마무리 타격은 1·2타보다 느리게 — NunAnimator의 Armature_Sword_Regular_C Speed와 같아야 한다
    // 판정은 내려베기 이펙트가 나오는 시점(fSlashTime)부터 검이 정면을 지나는 구간(약 0.66초)을 덮도록
    protected override float fHitTime => fSlashTime;
    protected override float fHitDuration => 0.25f;
    protected override Vector3 vCenter => new Vector3(0f, 1f, 1f);
    protected override Vector3 vHalfExtents => new Vector3(0.75f, 0.25f, 0.75f);
    protected override SfxType AttackVoice => SfxType.NUN_ATTACK_C_VOICE;
    protected override float fVoiceTime => fSlashTime;   // 내려베기 이펙트와 함께

    // 판정 직전 전진 (1배속 기준 약 0.24초 동안 3.3m)
    protected override float fDashTime => 0.15f;
    protected override float fDashSpeed => 14f;
    protected override float fDashDistance => 3.3f;

    protected override float fKnockbackPower => 18f;   // 마무리 타격이라 1·2타보다 강하게

    // 마무리 내려베기 — 검이 정면을 지나는 시점(약 0.66초)에 이펙트의 베기 진행이 겹치도록 먼저 재생
    protected override float fSlashTime => 0.55f;
    protected override Vector3 vSlashPosition => new Vector3(0.28f, 1.41f, 0.68f);
    protected override Vector3 vSlashRotation => new Vector3(327.4f, 313.7f, 122.9f);   // 오른쪽 위 → 왼쪽 아래 내려베기

    readonly Vector3 vDashEffectPosition = new Vector3(0f, 0.99f, 0.2f);   // 캐릭터 기준 로컬 위치
    readonly Vector3 vDashEffectRotation = new Vector3(0f, -90f, 0f);      // 캐릭터 기준 로컬 회전(Euler)
    readonly Vector3 vFlareEffectPosition = new Vector3(0f, 1.4f, -0.15f);  // 3타 시작 플레어 — 캐릭터 뒤쪽(카메라 쪽)에서 보이도록

    const float fStunTime = 1f;   // 마무리 타격에 맞은 대상의 스턴 시간(초)
    const float fSkillCancelTime = 0.8f;   // 상태 진입 후 스킬 캔슬 가능 시점(초, 1배속 기준)
    bool _isSkillCancelable;

    public NunAttackCState(Nun_Player player) : base(player) { }

    public override void Create()
    {
        base.Create();
        // 전진 시작과 함께 대쉬 이펙트 — 진행 방향이 로컬 +X인 이펙트라 Y -90°로 캐릭터 정면에 맞춘다
        StateEvents.Add((ToRealTime(fDashTime), () => _effector.PlayAttachedPoolEffect(
            PoolObjectType.NUN_DASH_EFFECT, vDashEffectPosition, Quaternion.Euler(vDashEffectRotation))));
        StateEvents.Add((ToRealTime(fSkillCancelTime), () => _isSkillCancelable = true));
    }

    protected override void CreateTransition()
    {
        TransitionList.Add(new StateToSkill_Nun(_player, NUN.StateType.Q_SKILL,     ENTITY.InputFlagType.Q,           () => _isSkillCancelable));
        TransitionList.Add(new StateToSkill_Nun(_player, NUN.StateType.MOUSE_SKILL, ENTITY.InputFlagType.MOUSE_RIGHT, () => _isSkillCancelable));
        TransitionList.Add(new StateToIdle_Player(_aniController));
    }

    public override void Enter()
    {
        base.Enter();
        _isSkillCancelable = false;
        // 0초 시점은 StateEvents로 발생하지 않으므로 진입 시 바로 재생
        _effector.PlayAttachedPoolEffect(PoolObjectType.NUN_FLARE_EFFECT, vFlareEffectPosition, Quaternion.identity);
    }

    protected override void HitHandler(IHitter.HitInfo hitInfo)
    {
        base.HitHandler(hitInfo);

        if(hitInfo.Collider.TryGetComponent(out CrowdController crowdController) == true)
            crowdController.Apply(CrowdController.CC_TAG.STUN, new ICrowdControl.CCData(fStunTime), _stat.transform);
    }
}
