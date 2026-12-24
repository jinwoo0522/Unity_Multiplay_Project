using UnityEngine;

// 우클릭 스킬 상태 — 시전이 끝날 때까지 무적이며, 흰색 림라이트로 표시한다
public class ElfMouseSkillState : EntityState
{
    Elf_Player _player;
    EntityAnimator _aniController;
    IEntityMovement _move;
    IEntityRotate _rotate;
    PlayerCamera _playerCamera;
    private IDamagable _damagable;
    private MaterialChanger _matChanger;
    private StateMachine _upperStateMachine;

    const float fDashSpeed = 10f;
    const float fDashDistance = 3f;

    public ElfMouseSkillState(Elf_Player player)
    {
        _player = player;
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _playerCamera = player.GetComponent<PlayerCamera>();
        _damagable = player._damagable;
        _matChanger = player.GetComponent<MaterialChanger>();
        _upperStateMachine = player._upperStateMachine;
    }
    public override void Create()
    {
        TransitionList.Add(new StateToIdle_Player(_aniController));
        StateEvents.Add((0.25f , EventFunc));
        StateEvents.Add((0.75f , CastSkill));
    }

    public override void Enter()
    {
        _aniController._state.Value = (uint)ELF.StateType.MOUSE_SKILL;
        _aniController._animator.applyRootMotion = true;
        _damagable._isInvincible = true;
        _matChanger.Change(MaterialChanger.MAT_TAG.INVINCIBLE);
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
    }

    public override void Exit()
    {
        _aniController._animator.applyRootMotion = false;
        _damagable._isInvincible = false;
        _matChanger.Restore();
        _upperStateMachine.TransitionFrom((uint)ENTITY.UpperStateType.EMPTY, (uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
        _rotate.Rotate();
    }
    void EventFunc()
    {
        _move.Dash(fDashSpeed , fDashDistance);
        _playerCamera.PlayDashEffect();
    }

    void CastSkill()
    {
        _player._skillCaster.TryCast(
            NetworkObjectType.ELF_MOUSE_SKILL, _player.transform.position, _player.transform.forward);
    }
}
