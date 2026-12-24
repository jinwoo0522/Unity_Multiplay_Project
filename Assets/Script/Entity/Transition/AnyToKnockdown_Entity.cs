using UnityEngine;

// 넘어짐 CC가 걸리면 어떤 상태에서든 넘어진다 — 이미 누워 있으면 같은 CC가 유지 중인 것이므로 제외한다
public class AnyToKnockdown_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.KNOCKDOWN;

    private CrowdController _crowdController;
    private StateMachine _stateMachine;

    public AnyToKnockdown_Entity(CrowdController crowdController, StateMachine stateMachine)
    {
        _crowdController = crowdController;
        _stateMachine = stateMachine;
    }

    public bool CheckRule(float fTimeDelta)
    {
        if(_stateMachine.CurrentState == (uint)ENTITY.StateType.LAY) return false;

        return _crowdController.IsApply(CrowdController.CC_TAG.KNOCKDOWN);
    }

    public void OnTransition()
    {
    }
}
