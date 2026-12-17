using System;
using UnityEngine;

// 기본공격 중 발사가 끝난 뒤 좌클릭이 들어오면 다음 타로
public class AttackToNext_Magician : ITransition
{
    public uint NextState => _nextState;

    readonly uint _nextState;
    IEntityInputState _inputState;
    Func<bool> _canCombo;

    public AttackToNext_Magician(uint nextState, IEntityInputState input, Func<bool> canCombo)
    {
        _nextState = nextState;
        _inputState = input;
        _canCombo = canCombo;
    }

    public bool CheckRule(float fTimeDelta)
    {
        if((_inputState.inputState & (ushort)ENTITY.InputFlagType.MOUSE_LEFT) == 0)
            return false;

        return _canCombo();
    }

    public void OnTransition() { }
}
