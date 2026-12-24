using UnityEngine;

// 마법사 기본공격 1·2·3타 — 이동 불가 전신 동작이라 하체 상태머신에서 돌고, 그동안 상체 레이어는 EMPTY로 꺼둔다
// 발사 시점에 지정한 손 위치에서 조준 방향으로 Fireball 투사체를 발사하고, 발사 이후 좌클릭이 들어오면 다음 타로 넘어간다
public class MagicianAttackState : EntityState
{
    readonly private Magician_Player _player;
    readonly private EntityAnimator _aniController;
    readonly private IEntityMovement _move;
    readonly private IEntityRotate _rotate;
    readonly private StateMachine _upperStateMachine;
    readonly private EntityEffector _effector;
    readonly private Transform _shootPos;

    readonly private uint _stateType;
    readonly private uint _nextAttack;              // 0이면 마지막 타 — 애니메이션이 끝나면 IDLE
    readonly private float _fFireTime;              // 상태 진입 후 발사 시점(초)
    readonly private MAGICIAN.MagicianTrail _trail;  // 발사하는 손의 트레일
    readonly private int _iChargeEffect;            // 발사 전 손에 모이는 이펙트
    readonly private float _fChargeTime;            // 기 모으기 시작 시점(초)

    private const float fTrailStopDelay = 0.3f;     // 발사 후 트레일 종료까지(초)

    private bool _isFired;

    public MagicianAttackState(Magician_Player player, MAGICIAN.StateType stateType, MAGICIAN.StateType nextAttack,
        Transform shootPos, MAGICIAN.MagicianTrail trail, float fFireTime, MAGICIAN.MagicianEffect chargeEffect, float fChargeTime)
    {
        _player = player;
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _upperStateMachine = player._upperStateMachine;
        _effector = player._effector;
        _shootPos = shootPos;
        _stateType = (uint)stateType;
        _nextAttack = (uint)nextAttack;
        _trail = trail;
        _fFireTime = fFireTime;
        _iChargeEffect = (int)chargeEffect;
        _fChargeTime = fChargeTime;
    }

    public override void Create()
    {
        // 등록 순서가 우선순위 — 콤보 입력이 있으면 IDLE보다 다음 타가 먼저
        if(_nextAttack != 0)
            TransitionList.Add(new AttackToNext_Magician(_nextAttack, _player._input, () => _isFired));
        TransitionList.Add(new StateToIdle_Player(_aniController));

        StateEvents.Add((_fChargeTime, () => _effector.PlayEffect(_iChargeEffect)));
        StateEvents.Add((_fFireTime, FireFireball));
        StateEvents.Add((_fFireTime + fTrailStopDelay, () => _effector.StopTrail((int)_trail)));
    }

    public override void Enter()
    {
        _aniController._state.Value = _stateType;
        _isFired = false;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
        _effector.PlayTrail((int)_trail);
    }

    public override void Exit()
    {
        _effector.ClearEffect(_iChargeEffect);
        _effector.StopTrail((int)_trail);

        // 피격 중이면 HIT이 스스로 IDLE로 돌아가도록 둔다 (같은 프레임 IDLE→HIT 재진입으로 HIT이 끝나지 않는 문제 방지)
        _upperStateMachine.TransitionFrom((uint)ENTITY.UpperStateType.EMPTY, (uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        // 이동 입력은 무시하고 중력·회전만 적용 (제자리 공격)
        _move.Gravity();
        _rotate.Rotate();
    }

    // 서버 권위 — 조준점은 입력이 서버로 동기화되므로 발사 위치에서 조준점으로 향하게 해 숄더 카메라 시차를 보정한다
    void FireFireball()
    {
        _isFired = true;
        Vector3 vDir = _player._input.GetAimDirFrom(_shootPos.position);

        Skill skill = _player._skillCaster.TryCast(
            NetworkObjectType.ELECTRONIC_SKILL, _shootPos.position, vDir);
        if(skill == null) return;   // 마나 부족 등으로 시전 실패 — 발사 섬광도 없음

        _effector.PlayPoolEffect(PoolObjectType.FIREBALL_MUZZLE_EFFECT, _shootPos.position, Quaternion.LookRotation(vDir));
    }
}
