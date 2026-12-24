using UnityEngine;

public class GolemMouseSkillState : EntityState
{

    Golem_Player _player;
    EntityAnimator _aniController;
    IEntityRotate _rotate;
    IEffector _effector;
    private IEntityMovement _move;
    private PlayerCamera _playerCamera;

    const float _fFireCastTime = 1.8f;   // Fire_Explosion 스폰 타이밍(초)
    const float _fFireDistance = 3f;     // 플레이어 정면 방향 스폰 거리

    // 도약 전진 — 모션의 루트 이동에 더해 앞으로 더 나아간다
    const float fDashTime = 0.85f;       // 발이 땅에서 떨어지는 시점(초)
    const float fDashSpeed = 7f;
    const float fDashDistance = 3.5f;

    public GolemMouseSkillState(Golem_Player player)
    {
        _player = player;
        _aniController = player._aniController;
        _rotate = player._rotate;
        _effector = player._effector;
        _move = player._move;
        _playerCamera = player.GetComponent<PlayerCamera>();
    }
    public override void Create()
    {
        TransitionList.Add(new StateToIdle_Player(_aniController));
        StateEvents.Add((fDashTime, StartDash));
        StateEvents.Add((1.7f , () => _effector.StopEffect((int)GOLEM.GolemEffect.DASH_TRAIL)));
        StateEvents.Add((_fFireCastTime, FireExplosion));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)GOLEM.StateType.MOUSE_SKILL;
        _effector.PlayEffect((int)GOLEM.GolemEffect.DASH_TRAIL);
        _aniController._animator.applyRootMotion = true;
        _player._upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
    }

    public override void Exit()
    {
        _aniController._animator.applyRootMotion = false;
        _effector.StopEffect((int)ELF.ElfEffect.MOUSE_SKILL);
        _effector.StopEffect((int)GOLEM.GolemEffect.DASH_TRAIL);   // 도중에 끊겨도 등 뒤 불꽃이 남지 않게 한다
        _player._upperStateMachine.TransitionFrom((uint)ENTITY.UpperStateType.EMPTY, (uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _rotate.Rotate();
    }

    void StartDash()
    {
        _move.Dash(fDashSpeed, fDashDistance);
        _playerCamera.PlayDashEffect();
    }

    // 서버 권위 — 플레이어 정면 방향 +3 위치에 Fire_Explosion 스폰
    void FireExplosion()
    {
        Vector3 vPos = _player.transform.position + _player.transform.forward * _fFireDistance;

        _player._skillCaster.TryCast(
            NetworkObjectType.FIRE_EXPLOSION, vPos, Vector2.zero);
    }

}
