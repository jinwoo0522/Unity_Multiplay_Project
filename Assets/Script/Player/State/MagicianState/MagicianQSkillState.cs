using UnityEngine;

// 마법사 Q스킬 — 제자리 전신 내려찍기, 지팡이가 땅에 닿는 시점에 IceExplosion을 플레이어 중심에 스폰(스폰 즉시 폭발)
public class MagicianQSkillState : EntityState
{
    readonly private Magician_Player _player;
    readonly private EntityAnimator _aniController;
    readonly private IEntityMovement _move;
    readonly private IEntityRotate _rotate;
    readonly private StateMachine _upperStateMachine;
    readonly private IEffector _effector;

    const float fSlamTime = 1.27f;        // 내려찍는 시점(초) — TODO: 애니메이션에 맞게 조정
    const float fTrailStopTime = 1.5f;    // 양손 트레일 종료 시점(초)
    static readonly Vector3 vSpawnOffset = new Vector3(0f, 0.5f, 0f);

    public MagicianQSkillState(Magician_Player player)
    {
        _player = player;
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _upperStateMachine = player._upperStateMachine;
        _effector = player._effector;
    }

    public override void Create()
    {
        TransitionList.Add(new StateToIdle_Player(_aniController));
        StateEvents.Add((fSlamTime, FireIceExplosion));
        StateEvents.Add((fTrailStopTime, () => _effector.StopTrail((int)MAGICIAN.MagicianTrail.Right_Hand)));
        StateEvents.Add((fTrailStopTime, () => _effector.StopTrail((int)MAGICIAN.MagicianTrail.Left_Hand)));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)MAGICIAN.StateType.Q_SKILL;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
        _effector.PlayTrail((int)MAGICIAN.MagicianTrail.Right_Hand);
        _effector.PlayTrail((int)MAGICIAN.MagicianTrail.Left_Hand);
    }

    public override void Exit()
    {
        _effector.StopTrail((int)MAGICIAN.MagicianTrail.Right_Hand);
        _effector.StopTrail((int)MAGICIAN.MagicianTrail.Left_Hand);

        // 피격 중이면 HIT이 스스로 IDLE로 돌아가도록 둔다
        if(_upperStateMachine.CurrentState == (uint)ENTITY.UpperStateType.EMPTY)
            _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
        _rotate.Rotate();
    }

    // 서버 권위 — 상태머신은 서버에서만 돌아가므로 여기서 스킬 스폰
    void FireIceExplosion()
    {
        _player._skillCaster.TryCast(
            NetworkObjectType.ICE_EXPLOSION, _player.transform.position + vSpawnOffset, Vector2.zero);
    }
}
