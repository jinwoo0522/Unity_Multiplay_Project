using UnityEngine;

// Nun 전신 스킬(Q / 우클릭) — 현재는 애니메이션 재생 테스트용, 클립이 끝나면 Idle
// Q_SKILL / MOUSE_SKILL 둘 다 이 클래스를 쓰고 생성자로 자신의 상태값을 받는다
public class NunSkillState : EntityState
{
    protected EntityAnimator _aniController;
    protected IEntityMovement _move;
    IEntityRotate _rotate;
    StateMachine _upperStateMachine;
    EntityEffector _trailEffector;

    readonly uint _skillState;

    protected bool _canRotate;   // 파생 스킬이 구간별로 회전을 막을 때 사용 (진입 시 허용으로 초기화)

    // 무기 트레일 — 휘두르기 구간에만 점을 추가하고, 끝나면 짧은 잔상으로 빠르게 사라진다 (시작 시점이 음수면 사용하지 않음)
    protected virtual float fTrailStartTime => -1f;
    protected virtual float fTrailEndTime => -1f;
    protected virtual NUN.NunTrail TrailType => NUN.NunTrail.DASH_TRAIL;   // 스킬마다 트레일(머티리얼)이 다르다
    private const float fTrailFadeDuration = 0.15f;   // 점 추가 중단 후 완전히 사라지기까지(초)

    public NunSkillState(Nun_Player player, NUN.StateType skillState)
    {
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _upperStateMachine = player._upperStateMachine;
        _trailEffector = player._effector;
        _skillState = (uint)skillState;
    }

    public override void Create()
    {
        TransitionList.Add(new StateToIdle_Player(_aniController));

        if(fTrailStartTime >= 0f)
        {
            StateEvents.Add((fTrailStartTime, () => _trailEffector.PlayTrail((int)TrailType)));
            StateEvents.Add((fTrailEndTime, () => _trailEffector.StopTrail((int)TrailType, fTrailFadeDuration)));
        }
    }

    public override void Enter()
    {
        _aniController._state.Value = _skillState;
        _canRotate = true;
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
    }

    public override void Exit()
    {
        _upperStateMachine.TransitionFrom((uint)ENTITY.UpperStateType.EMPTY, (uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀

        // 피격 등으로 휘두르기 도중 빠져나가면 기본 속도로 정리 (이미 사라지는 중이면 영향 없음)
        if(fTrailStartTime >= 0f)
            _trailEffector.StopTrail((int)TrailType);
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
        if(_canRotate) _rotate.Rotate();
    }
}
