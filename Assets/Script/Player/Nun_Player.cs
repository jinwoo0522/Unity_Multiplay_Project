using UnityEngine;

// 스킬 없이 공통 이동·피격 상태만 등록한 수녀 플레이어 (스킬은 추후 추가)
public class Nun_Player : Player
{
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        CreateState();
        CreateUpperState();

        if (IsServer == false) return;

        _stateMachine.TransitionTo((ushort)ENTITY.StateType.IDLE);
        _upperStateMachine.TransitionTo((ushort)ENTITY.UpperStateType.IDLE);
    }

    private void CreateState()
    {
        _stateMachine.CreateState((ushort)ENTITY.StateType.IDLE,     new PlayerIdleState(this));
        _stateMachine.CreateState((ushort)ENTITY.StateType.WALK,     new PlayerWalkState(this));
        _stateMachine.CreateState((ushort)ENTITY.StateType.RUN,      new PlayerRunState(this));
        _stateMachine.CreateState((ushort)ENTITY.StateType.JUMP,     new PlayerJumpState(this, 0.1f));
        _stateMachine.CreateState((ushort)ENTITY.StateType.LAND,     new PlayerLandState(this));
        _stateMachine.CreateState((ushort)ENTITY.StateType.AIRBORNE, new EntityAirborneState(this));
        _stateMachine.CreateState((ushort)ENTITY.StateType.FROZEN,   new EntityFrozenState(this, _upperStateMachine));
        _stateMachine.CreateState((ushort)ENTITY.StateType.DIE,      new PlayerDieState(this));

        // 등록 순서가 곧 우선순위 — 사망이 최우선이다
        _stateMachine.CreateAnyTransition(new AnyToDie_Player(_stat, _damagable));
        _stateMachine.CreateAnyTransition(new AnyToJump_Player(_input, _aniController, _jump, _crowdController));
        _stateMachine.CreateAnyTransition(new AnyToAirborne_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToFrozen_Entity(_crowdController));
    }

    private void CreateUpperState()
    {
        _upperStateMachine.CreateState((ushort)ENTITY.UpperStateType.IDLE,  new PlayerUpperIdleState(this));
        _upperStateMachine.CreateState((ushort)ENTITY.UpperStateType.HIT,   new PlayerHitState(this));
        _upperStateMachine.CreateState((ushort)ENTITY.UpperStateType.EMPTY, new PlayerUpperEmptyState(this));

        _upperStateMachine.CreateAnyTransition(new AnyToHit_Player(_upperAniController, _damagable));
    }
}
