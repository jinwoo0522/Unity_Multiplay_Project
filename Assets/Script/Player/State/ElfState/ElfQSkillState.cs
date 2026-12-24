using UnityEngine;

public class ElfQSkillState : EntityState
{
    private Elf_Player _player;
    private Skill _skill;
    EntityAnimator _aniController;
    IEntityMovement _move;
    IEntityRotate _rotate;
    IEntityInputState _input;
    private StateMachine _upperStateMachine;
    private bool _isManaDepleted;
    private readonly StatStepTimer _manaStepTimer = new();
    public ElfQSkillState(Elf_Player player)
    {
        _player = player;
        _aniController = player._aniController;
        _move = player._move;
        _rotate = player._rotate;
        _input = player._input;
        _upperStateMachine = player._upperStateMachine;
    }
    public override void Create()
    {
        TransitionList.Add(new QSkillToIdle_Elf(_input));
        TransitionList.Add(new QSkillManaToIdle_Elf(() => _isManaDepleted));
    }

    public override void Enter()
    {
        _isManaDepleted = false;
        _manaStepTimer.Reset();
        _aniController._state.Value = (uint)ELF.StateType.Q_SKILL;
        _skill = _player._skillCaster.TryCast(
            NetworkObjectType.ELF_Q_SKILL, _player.transform.position, _player.transform.forward);
        _upperStateMachine.TransitionTo((uint)ENTITY.UpperStateType.EMPTY);   // 상체 잠금
        _player._statusEffects.Show(StatusEffectType.HEAL);
    }

    public override void Exit()
    {
        if(_skill.NetworkObject.IsSpawned == true)
            _skill.NetworkObject.Despawn();

        _player._statusEffects.Remove(StatusEffectType.HEAL);

        _upperStateMachine.TransitionFrom((uint)ENTITY.UpperStateType.EMPTY, (uint)ENTITY.UpperStateType.IDLE);    // 상체 복귀
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        if (_manaStepTimer.Tick(fTimedelta, out float fStepTime) == true)
            _isManaDepleted = _player._skillCaster.ConsumeManaPerSecond(
                _skill.Data.fManaCostPerSecond, fStepTime);
        _move.Gravity();
        _rotate.Rotate();
    }

}
