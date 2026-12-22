using UnityEngine;

// 일어남 상태 — 모션이 끝날 때까지 행동 불가이며, 그동안 무적이고 흰색 림라이트로 표시한다
public class EntityGetupState : EntityState
{
    private EntityAnimator _aniController;
    private IEntityMovement _move;
    private IDamagable _damagable;
    private MaterialChanger _matChanger;
    private StateMachine _upperStateMachine;

    public EntityGetupState(Entity entity, StateMachine upperStateMachine = null)
    {
        _aniController = entity._aniController;
        _move = entity._move;
        _damagable = entity._damagable;
        _matChanger = entity.GetComponent<MaterialChanger>();
        _upperStateMachine = upperStateMachine;
    }

    public override void Create()
    {
        TransitionList.Add(new GetupToIdle_Entity(_aniController));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)ENTITY.StateType.GETUP;
        _damagable._isInvincible = true;
        _matChanger.Change(MaterialChanger.MAT_TAG.INVINCIBLE);
    }

    public override void Exit()
    {
        _damagable._isInvincible = false;
        _matChanger.Restore();

        if(_upperStateMachine == null) return;
        _upperStateMachine.Unlock();
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
    }
}
