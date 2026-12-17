using UnityEngine;

// 공격 후딜(Rec) — Rec 애니 재생 중 공격 입력이 들어오면 다음 공격, 끝까지 입력이 없으면 Idle
// A_REC / B_REC 둘 다 이 클래스를 쓰고 생성자로 자신의 상태값과 다음 공격을 받는다
// 이동·점프 캔슬 불가 (전환을 등록하지 않음), 스킬(Q / 우클릭)로는 캔슬 가능
public class NunAttackRecState : EntityState
{
    Nun_Player _player;
    EntityAnimator _aniController;
    IEntityInputState _input;
    IEntityMovement _move;
    IEntityRotate _rotate;
    StateMachine _upperStateMachine;

    readonly uint _recState;
    readonly uint _nextAttack;

    public NunAttackRecState(Nun_Player player, NUN.StateType recState, NUN.StateType nextAttack)
    {
        _player = player;
        _aniController = player._aniController;
        _input = player._input;
        _move = player._move;
        _rotate = player._rotate;
        _upperStateMachine = player._upperStateMachine;
        _recState = (uint)recState;
        _nextAttack = (uint)nextAttack;
    }

    public override void Create()
    {
        // 등록 순서가 우선순위 — 입력이 있으면 Idle보다 다음 공격·스킬이 먼저
        TransitionList.Add(new RecToNext_Nun(_nextAttack, _input));
        TransitionList.Add(new StateToSkill_Nun(_player, NUN.StateType.Q_SKILL,     ENTITY.InputFlagType.Q));
        TransitionList.Add(new StateToSkill_Nun(_player, NUN.StateType.MOUSE_SKILL, ENTITY.InputFlagType.MOUSE_RIGHT));
        TransitionList.Add(new StateToIdle_Player(_aniController));
    }

    public override void Enter()
    {
        _aniController._state.Value = _recState;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
    }

    public override void Exit()
    {
        // 피격 중이면 HIT이 스스로 IDLE로 돌아가도록 둔다 (같은 프레임 IDLE→HIT 재진입으로 HIT이 끝나지 않는 문제 방지)
        if(_upperStateMachine.CurrentState == (uint)ENTITY.UpperStateType.EMPTY)
            _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
        _rotate.Rotate();
    }
}
