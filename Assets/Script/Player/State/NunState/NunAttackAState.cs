using UnityEngine;

// 기본공격 1타 — 종료 시 공격 유지 중이면 B, 아니면 A_REC
public class NunAttackAState : NunAttackBaseState
{
    protected override uint StateType => (uint)NUN.StateType.ATTACK_A;
    protected override float fHitTime => 0.25f;      // TODO: 애니메이션에 맞게 조정
    protected override float fHitDuration => 0.2f;
    protected override Vector3 vCenter => new Vector3(0f, 1f, 0.9f);
    protected override Vector3 vHalfExtents => new Vector3(0.5f, 0.25f, 0.5f);

    // 판정 직전 전진 (약 0.13초 동안 1.8m)
    protected override float fDashTime => 0.1f;
    protected override float fDashSpeed => 14f;
    protected override float fDashDistance => 1.8f;

    public NunAttackAState(Nun_Player player) : base(player) { }

    protected override void CreateTransition()
    {
        TransitionList.Add(new AttackToNext_Nun((uint)NUN.StateType.ATTACK_B, _input, _aniController));
        TransitionList.Add(new AttackToRec_Nun((uint)NUN.StateType.ATTACK_A_REC, _aniController));
    }
}
