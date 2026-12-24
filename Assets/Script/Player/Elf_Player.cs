using Unity.VisualScripting;
using UnityEngine;

public class Elf_Player : Player
{
    private const float fKnockdownDustTime = 0.25f;   // 넘어지는 모션에서 몸이 바닥에 닿는 시점(초)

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
       // 시작 시 IDLE 시작
       _stateMachine.TransitionTo((uint)ENTITY.StateType.IDLE);
       _upperStateMachine.TransitionTo((uint)ENTITY.StateType.IDLE);
    }

    protected override void Update()
    {
        base.Update();
    }

    void CreateState()
    {
       _stateMachine.CreateState((uint)ENTITY.StateType.IDLE, new PlayerIdleState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.WALK, new PlayerWalkState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.RUN, new PlayerRunState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.JUMP, new ElfJumpState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.LAND, new PlayerLandState(this));
       _stateMachine.CreateState((uint)ELF.StateType.MOUSE_SKILL, new ElfMouseSkillState(this));
       _stateMachine.CreateState((uint)ELF.StateType.Q_SKILL, new ElfQSkillState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.AIRBORNE, new EntityAirborneState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.FROZEN, new EntityFrozenState(this, _upperStateMachine));
       _stateMachine.CreateState((uint)ENTITY.StateType.STUN, new EntityStunState(this, _upperStateMachine));
       _stateMachine.CreateState((uint)ENTITY.StateType.KNOCKDOWN, new EntityKnockdownState(this, fKnockdownDustTime, _upperStateMachine));
       _stateMachine.CreateState((uint)ENTITY.StateType.LAY, new EntityLayState(this));
       _stateMachine.CreateState((uint)ENTITY.StateType.GETUP, new EntityGetupState(this, _upperStateMachine));
       _stateMachine.CreateState((uint)ENTITY.StateType.DIE, new PlayerDieState(this));

       // 등록 순서가 곧 우선순위 — 사망이 최우선이다
       _stateMachine.CreateAnyTransition(new AnyToDie_Player(_stat, _damagable));
       _stateMachine.CreateAnyTransition(new AnyToKnockdown_Entity(_crowdController, _stateMachine));
       _stateMachine.CreateAnyTransition(new AnyToJump_Player(_input ,_aniController, _jump, _crowdController));
       _stateMachine.CreateAnyTransition(new AnyToAirborne_Entity(_crowdController));
       _stateMachine.CreateAnyTransition(new AnyToFrozen_Entity(_crowdController));
       _stateMachine.CreateAnyTransition(new AnyToStun_Entity(_crowdController));

       // 공통 상태에서 분리된 Elf 전용 스킬 전환을 외부 주입 (Golem은 등록하지 않음)
       _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToMouseAttack_Elf(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToQSkill_Elf(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToMouseAttack_Elf(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToQSkill_Elf(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.RUN, new StateToMouseAttack_Elf(this));
       _stateMachine.AddTransition((uint)ENTITY.StateType.RUN, new StateToQSkill_Elf(this));
    }

    void CreateUpperState()
    {
       _upperStateMachine.CreateState((uint)ELF.UpperStateType.IDLE, new PlayerUpperIdleState(this));
       _upperStateMachine.CreateState((uint)ELF.UpperStateType.HIT, new PlayerHitState(this));
       _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.EMPTY, new PlayerUpperEmptyState(this));
       _upperStateMachine.CreateState((uint)ELF.UpperStateType.ATTACK_START, new ElfUpperAttackStartState(this));
       _upperStateMachine.CreateState((uint)ELF.UpperStateType.ATTACK_MIDDLE, new ElfUpperAttackMiddleState(this));
       _upperStateMachine.CreateState((uint)ELF.UpperStateType.ATTACK_LAST, new ElfUpperAttackLastState(this));

       _upperStateMachine.CreateAnyTransition(new AnyToHit_Player(_upperAniController , _damagable));

       // 공통 상체 Idle 상태에서 분리된 Elf 전용 공격 전환을 외부 주입
       _upperStateMachine.AddTransition((uint)ELF.UpperStateType.IDLE, new IdleToAttackStart_Elf(_input));
    }

}
