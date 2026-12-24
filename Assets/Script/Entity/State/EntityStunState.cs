using UnityEngine;
using UnityEngine.AI;

// 스턴 상태 — 휘청이며 이동·회전·공격을 모두 막고 중력만 처리한다
public class EntityStunState : EntityState
{
    private EntityAnimator _aniController;
    private IEntityMovement _move;
    private CrowdController _crowdController;
    private StateMachine _upperStateMachine;
    private NavMeshAgent _agent;

    // 상체가 없는 몬스터는 upperStateMachine을, 길찾기가 없는 플레이어는 agent를 넘기지 않는다
    public EntityStunState(Entity entity, StateMachine upperStateMachine = null, NavMeshAgent agent = null)
    {
        _aniController = entity._aniController;
        _move = entity._move;
        _crowdController = entity._crowdController;
        _upperStateMachine = upperStateMachine;
        _agent = agent;
    }

    public override void Create()
    {
        TransitionList.Add(new StunToIdle_Entity(_crowdController));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)ENTITY.StateType.STUN;

        // 경로가 남아 있으면 NavMeshAgent가 스턴 중에도 몸을 회전시킨다
        if(_agent != null)
        {
            _agent.ResetPath();
            _agent.velocity = Vector3.zero;
        }

        if(_upperStateMachine == null) return;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);
        _upperStateMachine.Lock();
    }

    public override void Exit()
    {
        if(_upperStateMachine == null) return;
        _upperStateMachine.Unlock();
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
    }
}
