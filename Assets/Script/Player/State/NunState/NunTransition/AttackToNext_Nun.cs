using UnityEngine;

// 공격 애니메이션이 끝난 시점에 공격 버튼을 누르고 있으면 Rec를 건너뛰고 다음 공격으로 (엘프와 동일)
public class AttackToNext_Nun : ITransition
{
    public uint NextState => _nextState;

    readonly uint _nextState;
    IEntityInputState _inputState;
    EntityAnimator _aniController;

    public AttackToNext_Nun(uint nextState, IEntityInputState input, EntityAnimator aniController)
    {
        _nextState = nextState;
        _inputState = input;
        _aniController = aniController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        if(_aniController.IsCurrentStateFinished() == false)
            return false;

        if((_inputState.inputState & (ushort)ENTITY.InputFlagType.MOUSE_LEFT) == 0)
            return false;

        return true;
    }

    public void OnTransition()
    {
    }
}
