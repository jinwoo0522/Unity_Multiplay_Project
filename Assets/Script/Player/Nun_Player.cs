using UnityEngine;

// 수녀 플레이어 — 기본공격 3단 콤보(A → B → C)는 이동 불가 전신 동작이라 하체 상태머신에 등록
public class Nun_Player : Player
{
    private const float fKnockdownDustTime = 0.25f;   // 넘어지는 모션에서 몸이 바닥에 닿는 시점(초)

    [SerializeField] private Transform _rightHand;   // Q 스킬 투사체 발사 위치

    public IHitter _hitter { get; private set; }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        _hitter = GetComponent<IHitter>();

        CreateState();
        CreateUpperState();

        if (IsServer == false) return;

        _stateMachine.TransitionTo((uint)ENTITY.StateType.IDLE);
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);
    }

    private void CreateState()
    {
        _stateMachine.CreateState((uint)ENTITY.StateType.IDLE,     new PlayerIdleState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.WALK,     new PlayerWalkState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.RUN,      new PlayerRunState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.JUMP,     new PlayerJumpState(this, 0.1f));
        _stateMachine.CreateState((uint)ENTITY.StateType.LAND,     new PlayerLandState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.AIRBORNE, new EntityAirborneState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.FROZEN,   new EntityFrozenState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.STUN, new EntityStunState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.KNOCKDOWN, new EntityKnockdownState(this, fKnockdownDustTime, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.LAY, new EntityLayState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.GETUP, new EntityGetupState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.DIE,      new PlayerDieState(this));

        // 기본공격 A → (A_REC) → B → (B_REC) → C → Idle
        _stateMachine.CreateState((uint)NUN.StateType.ATTACK_A,     new NunAttackAState(this));
        _stateMachine.CreateState((uint)NUN.StateType.ATTACK_A_REC, new NunAttackRecState(this, NUN.StateType.ATTACK_A_REC, NUN.StateType.ATTACK_B));
        _stateMachine.CreateState((uint)NUN.StateType.ATTACK_B,     new NunAttackBState(this));
        _stateMachine.CreateState((uint)NUN.StateType.ATTACK_B_REC, new NunAttackRecState(this, NUN.StateType.ATTACK_B_REC, NUN.StateType.ATTACK_C));
        _stateMachine.CreateState((uint)NUN.StateType.ATTACK_C,     new NunAttackCState(this));

        // 스킬 — Q: Sword_Attack(투사체 발사), 우클릭: Sword_Dash
        _stateMachine.CreateState((uint)NUN.StateType.Q_SKILL,     new NunQSkillState(this, _rightHand));
        _stateMachine.CreateState((uint)NUN.StateType.MOUSE_SKILL, new NunDashSkillState(this));

        // 등록 순서가 곧 우선순위 — 사망이 최우선이다
        _stateMachine.CreateAnyTransition(new AnyToDie_Player(_stat, _damagable));
        _stateMachine.CreateAnyTransition(new AnyToKnockdown_Entity(_crowdController, _stateMachine));
        _stateMachine.CreateAnyTransition(new AnyToJump_Player(_input, _aniController, _jump, _crowdController));
        _stateMachine.CreateAnyTransition(new AnyToAirborne_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToFrozen_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToStun_Entity(_crowdController));

        // 공통 상태에서 Nun 기본공격 진입 전환을 외부 주입
        _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToAttackA_Nun(this));
        _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToAttackA_Nun(this));
        _stateMachine.AddTransition((uint)ENTITY.StateType.RUN,  new StateToAttackA_Nun(this));

        // 공통 상태에서 Nun 스킬 진입 전환을 외부 주입
        _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToSkill_Nun(this, NUN.StateType.Q_SKILL,     ENTITY.InputFlagType.Q));
        _stateMachine.AddTransition((uint)ENTITY.StateType.IDLE, new StateToSkill_Nun(this, NUN.StateType.MOUSE_SKILL, ENTITY.InputFlagType.MOUSE_RIGHT));
        _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToSkill_Nun(this, NUN.StateType.Q_SKILL,     ENTITY.InputFlagType.Q));
        _stateMachine.AddTransition((uint)ENTITY.StateType.WALK, new StateToSkill_Nun(this, NUN.StateType.MOUSE_SKILL, ENTITY.InputFlagType.MOUSE_RIGHT));
        _stateMachine.AddTransition((uint)ENTITY.StateType.RUN,  new StateToSkill_Nun(this, NUN.StateType.Q_SKILL,     ENTITY.InputFlagType.Q));
        _stateMachine.AddTransition((uint)ENTITY.StateType.RUN,  new StateToSkill_Nun(this, NUN.StateType.MOUSE_SKILL, ENTITY.InputFlagType.MOUSE_RIGHT));
    }

    private void CreateUpperState()
    {
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.IDLE,  new PlayerUpperIdleState(this));
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.HIT,   new PlayerHitState(this));
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.EMPTY, new PlayerUpperEmptyState(this));

        _upperStateMachine.CreateAnyTransition(new AnyToHit_Player(_upperAniController, _damagable));
    }
}
