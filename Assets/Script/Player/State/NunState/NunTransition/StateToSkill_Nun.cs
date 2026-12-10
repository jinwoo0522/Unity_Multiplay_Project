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
    SkillCaster _skillCaster;
    readonly NetworkObjectType _manaKey;   // 마나·쿨타임을 확인할 스킬 키
    Func<bool> _isReady;    // 상태별 추가 진입 조건 (평타 C의 캔슬 가능 시점 등)

    public StateToSkill_Nun(Nun_Player player, NUN.StateType skillState, ENTITY.InputFlagType inputFlag)
        : this(player, skillState, inputFlag, () => true) { }

    public StateToSkill_Nun(Nun_Player player, NUN.StateType skillState, ENTITY.InputFlagType inputFlag, Func<bool> isReady)
    {
        _skillState = (uint)skillState;
        _inputFlag = (ushort)inputFlag;
        _inputState = player._input;
        _upperStateMachine = player._upperStateMachine;
        _skillCaster = player._skillCaster;
        _manaKey = ToSkillKey(skillState);
        _isReady = isReady;
    }

    // 스킬 상태 → SkillCaster에 등록된 스킬 키 (마나 소모량·쿨타임은 SkillData에서 관리)
    static NetworkObjectType ToSkillKey(NUN.StateType skillState)
    {
        return skillState == NUN.StateType.Q_SKILL
            ? NetworkObjectType.NUN_Q_SKILL
            : NetworkObjectType.NUN_MOUSE_SKILL;
    }

    public bool CheckRule(float fTimeDelta)
    {
        // 상체가 피격 중이면 스킬로 넘어가지 않는다 (평타 중에는 상체가 EMPTY라 IDLE 비교가 아닌 HIT 비교)
        if(_upperStateMachine.CurrentState == (uint)ENTITY.UpperStateType.HIT)
            return false;

        if((_inputState.inputState & _inputFlag) == 0)
            return false;

        // 마나가 부족하거나 쿨타임 중이면 모션 자체를 시작하지 않는다
        if(_skillCaster.CanCast(_manaKey) == false)
            return false;

        return _isReady();
    }

    public void OnTransition()
    {
    }
}
