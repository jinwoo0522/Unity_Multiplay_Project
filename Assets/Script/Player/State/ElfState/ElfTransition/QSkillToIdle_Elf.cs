using UnityEngine;

public class QSkillToIdle_Elf : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.IDLE;

    IEntityInputState _inputState;
    public QSkillToIdle_Elf(IEntityInputState input)
    {
        _inputState = input;
    }
    public bool CheckRule(float fTimeDelta)
    {
        return (_inputState.inputState & (ushort)ENTITY.InputFlagType.Q) == 0;
    }

    public void OnTransition()
    {
    }
}
