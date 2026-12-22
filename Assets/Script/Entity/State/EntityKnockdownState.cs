using UnityEngine;
using UnityEngine.AI;

// 넘어짐 상태 — 이동·회전·공격을 모두 막고 중력만 처리한다
// 상체는 비운 뒤 잠그고, 해제는 이어지는 일어남 상태(EntityGetupState)의 Exit가 담당한다
public class EntityKnockdownState : EntityState
{
    private EntityAnimator _aniController;
    private IEntityMovement _move;
    private CrowdController _crowdController;
    private StateMachine _upperStateMachine;
    private NavMeshAgent _agent;

    // 상체가 없는 몬스터는 upperStateMachine을, 길찾기가 없는 플레이어는 agent를 넘기지 않는다
    public EntityKnockdownState(Entity entity, StateMachine upperStateMachine = null, NavMeshAgent agent = null)
    {
        _aniController = entity._aniController;
        _move = entity._move;
        _crowdController = entity._crowdController;
        _upperStateMachine = upperStateMachine;
        _agent = agent;
    }

    public override void Create()
    {
        TransitionList.Add(new KnockdownToGetup_Entity(_crowdController));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)ENTITY.StateType.KNOCKDOWN;

        // 경로가 남아 있으면 NavMeshAgent가 누운 몸을 계속 회전시킨다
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
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
    }
}
