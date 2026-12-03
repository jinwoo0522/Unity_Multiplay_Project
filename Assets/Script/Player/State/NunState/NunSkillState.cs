using UnityEngine;

// Nun 전신 스킬(Q / 우클릭) — 현재는 애니메이션 재생 테스트용, 클립이 끝나면 Idle
// Q_SKILL / MOUSE_SKILL 둘 다 이 클래스를 쓰고 생성자로 자신의 상태값을 받는다
public class NunSkillState : EntityState
{
    protected EntityAnimator _aniController;
    protected IEntityMovement _move;
    IEntityRotate _rotate;
    StateMachine _upperStateMachine;

    readonly uint _skillState;

    public NunSkillState(Nun_Player player, NUN.StateType skillState)
    {
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _upperStateMachine = player._upperStateMachine;
        _skillState = (uint)skillState;
    }

    public override void Create()
    {
        TransitionList.Add(new StateToIdle_Player(_aniController));
    }

    public override void Enter()
    {
        _aniController._state.Value = _skillState;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
    }

    public override void Exit()
    {
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
        _rotate.Rotate();
    }
}
