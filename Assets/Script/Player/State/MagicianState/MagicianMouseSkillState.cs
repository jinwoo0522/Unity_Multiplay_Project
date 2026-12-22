using UnityEngine;

// 마법사 우클릭 스킬 — 제자리에서 지팡이에 기를 모았다가 내지르는 순간 지팡이 머리에서 조준 방향으로 라이트닝 빔을 쏜다
public class MagicianMouseSkillState : EntityState
{
    readonly private Magician_Player _player;
    readonly private EntityAnimator _aniController;
    readonly private IEntityMovement _move;
    readonly private IEntityRotate _rotate;
    readonly private StateMachine _upperStateMachine;
    readonly private EntityEffector _effector;
    readonly private Transform _staffHead;

    // Skill01 기준 — 지팡이 머리가 정면으로 뻗는 시점에 발사하고, 기 모으기(1초)가 그때 끝나도록 먼저 시작한다
    private const float fFireTime = 1.15f;
    private const float fChargeTime = 0.15f;
    private const float fTrailStopTime = 1.4f;

    public MagicianMouseSkillState(Magician_Player player, Transform staffHead)
    {
        _player = player;
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _upperStateMachine = player._upperStateMachine;
        _effector = player._effector;
        _staffHead = staffHead;
    }

    public override void Create()
    {
        TransitionList.Add(new StateToIdle_Player(_aniController));
        StateEvents.Add((fChargeTime, () => _effector.PlayEffect((int)MAGICIAN.MagicianEffect.LIGHTNING_CHARGE)));
        StateEvents.Add((fChargeTime, () => _effector.PlayEffect((int)MAGICIAN.MagicianEffect.LIGHTNING_AURA)));
        StateEvents.Add((fFireTime, FireLightning));
        StateEvents.Add((fTrailStopTime, () => _effector.StopTrail((int)MAGICIAN.MagicianTrail.Staff_Head)));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)MAGICIAN.StateType.MOUSE_SKILL;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
        _effector.PlayTrail((int)MAGICIAN.MagicianTrail.Staff_Head);
    }

    public override void Exit()
    {
        _effector.ClearEffect((int)MAGICIAN.MagicianEffect.LIGHTNING_CHARGE);
        _effector.ClearEffect((int)MAGICIAN.MagicianEffect.LIGHTNING_AURA);
        _effector.StopTrail((int)MAGICIAN.MagicianTrail.Staff_Head);

        // 피격 중이면 HIT이 스스로 IDLE로 돌아가도록 둔다
        _upperStateMachine.TransitionFrom((uint)ENTITY.UpperStateType.EMPTY, (uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        // 이동 입력은 무시하고 중력·회전만 적용 (스킬 중 제자리 고정)
        _move.Gravity();
        _rotate.Rotate();
    }

    // 서버 권위 — 상태머신은 서버에서만 돌아가므로 여기서 스킬 스폰
    void FireLightning()
    {
        Vector3 vPos = _staffHead.position;
        _player._skillCaster.TryCast(
            NetworkObjectType.LIGHTNING, vPos, _player._input.GetAimDirFrom(vPos));
    }
}
