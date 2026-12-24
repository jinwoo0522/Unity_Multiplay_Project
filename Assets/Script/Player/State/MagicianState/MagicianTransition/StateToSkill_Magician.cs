using UnityEngine;

// Idle / Walk / Run 에서 지정한 입력(좌클릭 / 우클릭 / Q)이 들어오고 시전 가능하면 해당 전신 상태로
public class StateToSkill_Magician : ITransition
{
    public uint NextState => _nextState;

    readonly uint _nextState;
    readonly ushort _inputFlag;
    readonly NetworkObjectType _skillKey;   // 마나·쿨타임을 확인할 스킬 키
    IEntityInputState _inputState;
    StateMachine _upperStateMachine;
    SkillCaster _skillCaster;

    public StateToSkill_Magician(Magician_Player player, MAGICIAN.StateType nextState, ENTITY.InputFlagType inputFlag, NetworkObjectType skillKey)
    {
        _nextState = (uint)nextState;
        _inputFlag = (ushort)inputFlag;
        _skillKey = skillKey;
        _inputState = player._input;
        _upperStateMachine = player._upperStateMachine;
        _skillCaster = player._skillCaster;
    }

    public bool CheckRule(float fTimeDelta)
    {
        // 상체가 피격 중이면 넘어가지 않는다
        if(_upperStateMachine.CurrentState != (uint)ENTITY.UpperStateType.IDLE)
            return false;

        if((_inputState.inputState & _inputFlag) == 0)
            return false;

        return _skillCaster.CanCast(_skillKey);
    }

    public void OnTransition() { }
}
