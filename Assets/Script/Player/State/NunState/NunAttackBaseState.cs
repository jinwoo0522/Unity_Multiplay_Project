using UnityEngine;

// Nun 기본공격 A·B·C의 공통 처리
// - 이동 불가 전신 동작이라 하체 상태머신에서 돌고, 그동안 상체 레이어는 EMPTY로 꺼둔다
// - 이동 전환을 등록하지 않으므로 이동 불가, 점프는 AnyToJump_Player가 IDLE/WALK/RUN에서만 허용하므로 자동 차단
// - 판정은 엘프와 같은 IHitter 박스 판정 (범위·타이밍은 파생 클래스가 지정)
public abstract class NunAttackBaseState : EntityState
{
    protected Nun_Player _player;
    protected EntityAnimator _aniController;
    protected IEntityInputState _input;
    protected IEntityMovement _move;
    protected IEntityRotate _rotate;
    protected IHitter _hitter;
    protected Stat _stat;
    protected StateMachine _upperStateMachine;
    protected EntityEffector _effector;

    // 공격 애니메이션 재생 배속 — NunAnimator의 해당 공격 상태(Armature_Sword_Regular_A·B·C) Speed와 반드시 같은 값이어야 한다
    // 아래의 시점·지속시간 값은 모두 1배속 애니메이션 기준(초)으로 적고, 이벤트 등록 시 이 배속으로 나눠 실제 시간으로 바꾼다
    protected virtual float fAnimSpeed => 1.35f;

    // 파생 클래스가 지정하는 공격별 값 (1배속 애니메이션 기준)
    protected abstract uint StateType { get; }
    protected abstract float fHitTime { get; }        // 상태 진입 후 판정 시작 시점(초)
    protected abstract float fHitDuration { get; }    // 판정 지속시간(초)
    protected abstract Vector3 vCenter { get; }
    protected abstract Vector3 vHalfExtents { get; }
    protected abstract SfxType AttackVoice { get; }   // 공격 기합 소리
    protected virtual float fVoiceTime => 0f;         // 상태 진입 후 기합 재생 시점(초) — 0이면 진입 즉시

    // 공격 중 짧은 전진 — 거리가 0이면 전진하지 않는다 (바라보는 방향으로 이동)
    protected virtual float fDashTime => 0f;        // 상태 진입 후 전진 시작 시점(초)
    protected virtual float fDashSpeed => 0f;
    protected virtual float fDashDistance => 0f;

    // 피격 대상 넉백 — 기본공격은 작은 넉백
    protected virtual float fKnockbackPower => 8f;
    protected const float fKnockbackDecay = 12f;

    // 검기 이펙트 — 공용 풀의 같은 이펙트를 공격마다 위치·회전만 달리해 재생 (재생 시점이 음수면 재생하지 않는다)
    protected virtual float fSlashTime => -1f;              // 상태 진입 후 이펙트 재생 시점(초)
    protected virtual Vector3 vSlashPosition => Vector3.zero;   // 캐릭터 기준 로컬 위치
    protected virtual Vector3 vSlashRotation => Vector3.zero;   // 캐릭터 기준 로컬 회전(Euler) — 검 궤적 평면에 맞춘 값

    protected NunAttackBaseState(Nun_Player player)
    {
        _player = player;
        _aniController = player._aniController;
        _input = player._input;
        _move = player._move;
        _rotate = player._rotate;
        _hitter = player._hitter;
        _stat = player._stat;
        _upperStateMachine = player._upperStateMachine;
        _effector = player._effector;
    }

    // 1배속 애니메이션 기준 시간(초) → 실제 재생 시간(초)
    protected float ToRealTime(float fAnimTime) => fAnimTime / fAnimSpeed;

    public override void Create()
    {
        CreateTransition();
        StateEvents.Add((ToRealTime(fHitTime), HitCheck));

        // 애니메이션이 빨라진 만큼 전진도 같은 거리를 더 빠르게 이동
        if(fDashDistance > 0f)
            StateEvents.Add((ToRealTime(fDashTime), () => _move.Dash(fDashSpeed * fAnimSpeed, fDashDistance)));

        if(fSlashTime >= 0f)
            StateEvents.Add((ToRealTime(fSlashTime), () => _effector.PlayAttachedPoolEffect(
                PoolObjectType.NUN_SLASH_EFFECT, vSlashPosition, Quaternion.Euler(vSlashRotation))));

        // 0초 시점은 StateEvents로 발생하지 않으므로 Enter에서 재생한다
        if(fVoiceTime > 0f)
            StateEvents.Add((ToRealTime(fVoiceTime), PlayVoice));
    }

    // 다음 상태로의 전환은 공격마다 다르므로 파생 클래스가 등록
    protected abstract void CreateTransition();

    public override void Enter()
    {
        _aniController._state.Value = StateType;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
        if(fVoiceTime <= 0f)
            PlayVoice();
    }

    public override void Exit()
    {
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
        _rotate.Rotate();
    }

    void PlayVoice()
    {
        _soundNetwork.PlaySfx3D(AttackVoice, _player.transform.position);
    }

    void HitCheck()
    {
        if(_hitter == null) return;
        _hitter.DoHitCheck(vCenter, vHalfExtents, ToRealTime(fHitDuration), HitHandler);
    }

    protected virtual void HitHandler(IHitter.HitInfo hitInfo)
    {
        hitInfo.Target.Hit(new IDamagable.DamageInfo{
            Damage = _stat.Get_Stat(Stat.STAT_TAG.DAMAGE), Attacker = _stat.transform, Point = hitInfo.Point});
        _effector.PlayPoolEffect(PoolObjectType.NUN_HIT_EFFECT, hitInfo.Point);

        if(hitInfo.Collider.TryGetComponent(out CrowdController crowdController) == true)
        {
            Vector3 vKnockbackDir = Vector3.Normalize(hitInfo.Point - _stat.transform.position);
            crowdController.Apply(CrowdController.CC_TAG.KNOCKBACK, new ICrowdControl.CCData(fKnockbackPower, fKnockbackDecay, vKnockbackDir));
        }
    }
}
