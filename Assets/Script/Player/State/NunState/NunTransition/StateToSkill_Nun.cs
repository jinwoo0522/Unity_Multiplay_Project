using System;
using UnityEngine;

// Idle / Walk / Run / 평타 Rec / 평타 C(일정 시간 후) 에서 지정한 입력(Q / 우클릭)이 들어오면 해당 스킬 상태로
public class StateToSkill_Nun : ITransition
{
    public uint NextState => _skillState;

    readonly uint _skillState;
    readonly ushort _inputFlag;
    IEntityInputState _inputState;
    StateMachine _upperStateMachine;
    Func<bool> _isReady;    // 상태별 추가 진입 조건 (평타 C의 캔슬 가능 시점 등)

    public StateToSkill_Nun(Nun_Player player, NUN.StateType skillState, ENTITY.InputFlagType inputFlag)
        : this(player, skillState, inputFlag, () => true) { }

    public StateToSkill_Nun(Nun_Player player, NUN.StateType skillState, ENTITY.InputFlagType inputFlag, Func<bool> isReady)
    {
        _skillState = (uint)skillState;
        _inputFlag = (ushort)inputFlag;
        _inputState = player._input;
        _upperStateMachine = player._upperStateMachine;
        _isReady = isReady;
    }

    public bool CheckRule(float fTimeDelta)
    {
        // 상체가 피격 중이면 스킬로 넘어가지 않는다 (평타 중에는 상체가 EMPTY라 IDLE 비교가 아닌 HIT 비교)
        if(_upperStateMachine.CurrentState == (uint)ENTITY.UpperStateType.HIT)
            return false;

        if((_inputState.inputState & _inputFlag) == 0)
            return false;

        return _isReady();
    }

    public void OnTransition()
    {
    }
}
