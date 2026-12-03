using UnityEngine;

// Nun 우클릭 스킬 — 엘프 우클릭처럼 일정 시점에 바라보는 방향으로 전진
public class NunDashSkillState : NunSkillState
{
    const float fDashTime = 0.25f;      // 상태 진입 후 전진 시작 시점(초) TODO: 애니메이션에 맞게 조정
    const float fDashSpeed = 30f;
    const float fDashDistance = 6f;

    public NunDashSkillState(Nun_Player player) : base(player, NUN.StateType.MOUSE_SKILL) { }

    public override void Create()
    {
        base.Create();
        StateEvents.Add((fDashTime, () => _move.Dash(fDashSpeed, fDashDistance)));
    }
}
