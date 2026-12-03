using UnityEngine;

// Idle / Walk / Run 에서 좌클릭 시 기본공격 1타로
public class StateToAttackA_Nun : ITransition
{
    public uint NextState => (uint)NUN.StateType.ATTACK_A;

    IEntityInputState _inputState;
    StateMachine _upperStateMachine;

    public StateToAttackA_Nun(Nun_Player player)
    {
        _inputState = player._input;
        _upperStateMachine = player._upperStateMachine;
    }

    public bool CheckRule(float fTimeDelta)
    {
        // 상체가 피격 중이면 공격으로 넘어가지 않는다
        if(_upperStateMachine.CurrentState != (uint)ENTITY.UpperStateType.IDLE)
            return false;

        if((_inputState.inputState & (ushort)ENTITY.InputFlagType.MOUSE_LEFT) == 0)
            return false;

        return true;
    }

    public void OnTransition()
    {
    }
}
