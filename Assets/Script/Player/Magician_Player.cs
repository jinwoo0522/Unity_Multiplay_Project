using Unity.VisualScripting;
using UnityEngine;


public class Magician_Player : Player
{
    private const float fKnockdownDustTime = 0.45f;   // 넘어지는 모션에서 몸이 바닥에 닿는 시점(초)

    [SerializeField] Transform _rightHand;
    [SerializeField] Transform _LeftHand;
    [SerializeField] private Transform _staffHead;    // 라이트닝 발사 위치

    // 기본공격 1·2·3타 발사 시점(초) — 왼손 속도 최고점 기준(2타는 손이 우측에 있을 때), TODO: 애니메이션에 맞게 조정
    private const float fAttack1FireTime = 0.6f;
    private const float fAttack2FireTime = 0.21f;
    private const float fAttack3FireTime = 0.25f;

    // 기 모으기 시작 시점(초) — 이펙트 길이(기본 0.5초, 빠른 버전 0.2초)만큼 발사보다 먼저 시작한다 (0초 이벤트는 호출되지 않음)
    private const float fAttack1ChargeTime = 0.1f;
    private const float fAttack2ChargeTime = 0.01f;
    private const float fAttack3ChargeTime = 0.05f;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        CreateState();
        CreateUpperState();

        if (IsServer == false) return;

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
        _stateMachine.CreateState((uint)ENTITY.StateType.LAND,     new PlayerLandState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.AIRBORNE, new EntityAirborneState(this));
        _stateMachine.CreateState((uint)MAGICIAN.StateType.MOUSE_SKILL, new MagicianMouseSkillState(this, _staffHead));
        _stateMachine.CreateState((uint)MAGICIAN.StateType.Q_SKILL, new MagicianQSkillState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.FROZEN, new EntityFrozenState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.STUN, new EntityStunState(this, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.KNOCKDOWN, new EntityKnockdownState(this, fKnockdownDustTime, _upperStateMachine));
        _stateMachine.CreateState((uint)ENTITY.StateType.LAY, new EntityLayState(this));
        _stateMachine.CreateState((uint)ENTITY.StateType.GETUP, new EntityGetupState(this, _upperStateMachine));

        // 기본공격 1 → 2 → 3 → Idle (발사 이후 좌클릭 시 다음 타)
        _stateMachine.CreateState((uint)MAGICIAN.StateType.ATTACK_1, new MagicianAttackState(this, MAGICIAN.StateType.ATTACK_1, MAGICIAN.StateType.ATTACK_2,
            _LeftHand, MAGICIAN.MagicianTrail.Left_Hand, fAttack1FireTime, MAGICIAN.MagicianEffect.FIREBALL_CHARGE, fAttack1ChargeTime));
        _stateMachine.CreateState((uint)MAGICIAN.StateType.ATTACK_2, new MagicianAttackState(this, MAGICIAN.StateType.ATTACK_2, MAGICIAN.StateType.ATTACK_3,
            _LeftHand, MAGICIAN.MagicianTrail.Left_Hand, fAttack2FireTime, MAGICIAN.MagicianEffect.FIREBALL_CHARGE_FAST, fAttack2ChargeTime));
        _stateMachine.CreateState((uint)MAGICIAN.StateType.ATTACK_3, new MagicianAttackState(this, MAGICIAN.StateType.ATTACK_3, 0,
            _LeftHand, MAGICIAN.MagicianTrail.Left_Hand, fAttack3FireTime, MAGICIAN.MagicianEffect.FIREBALL_CHARGE_FAST, fAttack3ChargeTime));
        _stateMachine.CreateState((uint)ENTITY.StateType.DIE, new PlayerDieState(this));

        // 등록 순서가 곧 우선순위 — 사망이 최우선이다
        _stateMachine.CreateAnyTransition(new AnyToDie_Player(_stat, _damagable));
        _stateMachine.CreateAnyTransition(new AnyToKnockdown_Entity(_crowdController, _stateMachine));
        _stateMachine.CreateAnyTransition(new AnyToJump_Player(_input, _aniController, _jump, _crowdController));
        _stateMachine.CreateAnyTransition(new AnyToAirborne_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToFrozen_Entity(_crowdController));
        _stateMachine.CreateAnyTransition(new AnyToStun_Entity(_crowdController));

        foreach(ENTITY.StateType state in new[] { ENTITY.StateType.IDLE, ENTITY.StateType.WALK, ENTITY.StateType.RUN })
        {
            _stateMachine.AddTransition((uint)state, new StateToSkill_Magician(this, MAGICIAN.StateType.MOUSE_SKILL, ENTITY.InputFlagType.MOUSE_RIGHT, NetworkObjectType.LIGHTNING));
            _stateMachine.AddTransition((uint)state, new StateToSkill_Magician(this, MAGICIAN.StateType.ATTACK_1, ENTITY.InputFlagType.MOUSE_LEFT, NetworkObjectType.ELECTRONIC_SKILL));
            _stateMachine.AddTransition((uint)state, new StateToSkill_Magician(this, MAGICIAN.StateType.Q_SKILL,  ENTITY.InputFlagType.Q,          NetworkObjectType.ICE_EXPLOSION));
        }
    }

    void CreateUpperState()
    {
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.IDLE, new PlayerUpperIdleState(this));
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.HIT,  new PlayerHitState(this));
        _upperStateMachine.CreateState((uint)ENTITY.UpperStateType.EMPTY, new PlayerUpperEmptyState(this));

        // 피격 반응 — 서버에서 데미지 판정 후 IDamagable(Stat)을 통해 HIT 전환 트리거
        _upperStateMachine.CreateAnyTransition(new AnyToHit_Player(_upperAniController, _damagable));
    }
}
