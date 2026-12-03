using UnityEngine;

// 기본공격 3타(마지막) — 애니메이션 종료 즉시 Idle, 진입 후 일정 시간이 지나면 스킬로 캔슬 가능
public class NunAttackCState : NunAttackBaseState
{
    protected override uint StateType => (uint)NUN.StateType.ATTACK_C;
    protected override float fHitTime => 0.3f;       // TODO: 애니메이션에 맞게 조정
    protected override float fHitDuration => 0.3f;
    protected override Vector3 vCenter => new Vector3(0f, 1f, 1f);
    protected override Vector3 vHalfExtents => new Vector3(0.75f, 0.25f, 0.75f);

    // 판정 직전 전진 — 1타의 3배 (약 0.13초 동안 54m)
    protected override float fDashTime => 0.15f;
    protected override float fDashSpeed => 14f;
    protected override float fDashDistance => 3.3f;

    const float fSkillCancelTime = 0.8f;   // 상태 진입 후 스킬 캔슬 가능 시점(초)
    bool _isSkillCancelable;

    public NunAttackCState(Nun_Player player) : base(player) { }

    public override void Create()
    {
        base.Create();
        StateEvents.Add((fSkillCancelTime, () => _isSkillCancelable = true));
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
    }
}
