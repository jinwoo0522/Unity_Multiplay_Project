using Unity.VisualScripting;
using UnityEngine;

// Golem 플레이어 — Elf와 동일한 공통 상태를 재사용하되 스킬 전환은 등록하지 않음
public class Golem_Player : Player
{
    private const float fKnockdownDustTime = 0.65f;   // 넘어지는 모션에서 몸이 바닥에 닿는 시점(초)

    [SerializeField] private Transform _bodyPosition;
    [SerializeField] private MotionTrailer _motionTrailer;   // 인스펙터로 주입 — 상태에서 잔상 재생에 사용

    public IHitter _hitter {get; private set;}
    public MotionTrailer _MotionTrailer => _motionTrailer;
    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        _hitter = GetComponent<IHitter>();

        CreateState();
        CreateUpperState();

        if(IsServer == false) return;

        _stateMachine.TransitionTo((uint)ENTITY.StateType.IDLE);
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);
    }

    protected override void Update()
    {
        base.Update();
    }

    void CreateState()
    {
        _stateMachine.CreateState((uint)ENTITY.StateType.IDLE,     new PlayerIdleState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.WALK,     new PlayerWalkState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.RUN,      new PlayerRunState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.JUMP,     new PlayerJumpState(this, 0.1f));
        _stateMachine.CreateState((uint)ENTITY.StateType.LAND,     new PlayerLandState(this, PoolObjectType.GOLEM_LAND_DUST_EFFECT));
        _stateMachine.CreateState((uint)ENTITY.StateType.AIRBORNE, new EntityAirborneState(this));
        _stateMachine.CreateState((uint)GOLEM.StateType.Q_SKILL, new GolemQSkillState(this, _bodyPosition));
        _stateMachine.CreateState((uint)GOLEM.StateType.MOUSE_SKILL, new GolemMouseSkillState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.FROZEN, new EntityFrozenState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.STUN, new EntityStunState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.KNOCKDOWN, new EntityKnockdownState(this, fKnockdownDustTime, _upperStateMachine,
            dustEffect: PoolObjectType.GOLEM_LAND_DUST_EFFECT));
        _stateMachine.CreateState((uint)ENTITY.StateType.LAY, new EntityLayState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.GETUP, new EntityGetupState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.DIE, new PlayerDieState(this));


        // 등록 순서가 곧 우선순위 — 사망이 최우선이다
        _stateMachine.CreateAnyTransition(new AnyToDie_Player(_stat, _damagable));
        _stateMachine.CreateAnyTransition(new AnyToKnockdown_Entity(_crowdController, _stateMachine));
        _stateMachine.CreateAnyTransition(new AnyToJump_Player(_input, _aniController, _jump, _crowdController));
        _stateMachine.CreateAnyTransition(new AnyToAirborne_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToFrozen_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToStun_Entity(_crowdController));


        _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToMouseAttack_Golem(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToQSkill_Golem(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToMouseAttack_Golem(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToQSkill_Golem(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.RUN, new StateToMouseAttack_Golem(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.RUN, new StateToQSkill_Golem(this));
    }

    void CreateUpperState()
    {
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.IDLE, new PlayerUpperIdleState(this));
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.HIT,  new PlayerHitState(this));
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.EMPTY, new PlayerUpperEmptyState(this));
        _upperStateMachine.CreateState((uint)GOLEM.UpperStateType.ATTACK_START,  new GolemUpperAttackStartState(this));
        _upperStateMachine.CreateState((uint)GOLEM.UpperStateType.ATTACK_LAST,  new GolemUpperAttackLastState(this));

        _upperStateMachine.CreateAnyTransition(new AnyToHit_Player(_upperAniController, _damagable));

        _upperStateMachine.AddTransition((uint)GOLEM.UpperStateType.IDLE, new IdleToAttackStart_Golem(_input));
    }
}
