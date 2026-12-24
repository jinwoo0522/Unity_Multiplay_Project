using UnityEngine;

// 에어본이 끝난 뒤 착지 경직 — 착지 모션이 끝날 때까지 이동을 막는다 (회전은 유지)
public class GoblinLandState : EntityState
{
    private IEntityMovement _move;
    private EntityAnimator _aniController;
    private EntityEffector _effector;

    public GoblinLandState(Goblin goblin)
    {
        _move = goblin._move;
        _aniController = goblin._aniController;
        _effector = goblin._effector;
    }

    public override void Create()
    {
        TransitionList.Add(new LandToIdle_Goblin(_aniController));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)ENTITY.StateType.LAND;
        _effector.PlayPoolEffect(PoolObjectType.LAND_DUST_EFFECT);
    }

    public override void Exit()
    {
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        // 착지 중에는 이동만 막고 회전은 유지한다
        _move.Gravity();
    }
}
