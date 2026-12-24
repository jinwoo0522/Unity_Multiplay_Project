using UnityEngine;

public class PlayerLandState : EntityState
{
    // 착지 시간(초) — 모든 플레이어 공통, 각 Animator의 Land 재생 속도도 이 길이에 맞춰져 있다
    private const float fLandDuration = 0.6f;

    EntityAnimator _aniController;

    IEntityMovement _playerMove;

    IEntityRotate _rotate;

    private EntityEffector _effector;
    private PoolObjectType _dustEffect;

    private LandToIdle_Player _landToIdle;

    public PlayerLandState(Player player, PoolObjectType dustEffect = PoolObjectType.LAND_DUST_EFFECT)
    {
        _aniController = player._aniController;
        _playerMove = player._move;
        _rotate = player._rotate;
        _effector = player._effector;
        _dustEffect = dustEffect;
        _landToIdle = new LandToIdle_Player(fLandDuration);
    }

    public override void Create()
    {
        TransitionList.Add(_landToIdle);
    }

    public override void Enter()
    {
        // 이전 착지가 도중에 끊겼어도 항상 0초부터 센다
        _landToIdle.Reset();
        _aniController._state.Value = (uint)ENTITY.StateType.LAND;    
        _effector.PlayPoolEffect(_dustEffect);
    }

    public override void Exit()
    {
        
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _playerMove.Gravity();
        _rotate.Rotate();
    }
}
