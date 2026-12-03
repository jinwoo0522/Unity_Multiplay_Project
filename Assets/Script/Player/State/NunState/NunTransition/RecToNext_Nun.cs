using UnityEngine;

// Rec 상태에서 공격 입력이 들어오면 다음 공격으로
public class RecToNext_Nun : ITransition
{
    public uint NextState => _nextState;

    readonly uint _nextState;
    IEntityInputState _inputState;

    public RecToNext_Nun(uint nextState, IEntityInputState input)
    {
        _nextState = nextState;
        _inputState = input;
    }

    public bool CheckRule(float fTimeDelta)
    {
        return (_inputState.inputState & (ushort)ENTITY.InputFlagType.MOUSE_LEFT) != 0;
    }

    public void OnTransition()
    {
    }
}
