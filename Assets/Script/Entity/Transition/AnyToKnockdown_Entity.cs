using UnityEngine;

// 넘어짐 CC가 걸리면 어떤 상태에서든 넘어진다
public class AnyToKnockdown_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.KNOCKDOWN;

    private CrowdController _crowdController;

    public AnyToKnockdown_Entity(CrowdController crowdController)
    {
        _crowdController = crowdController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        return _crowdController.IsApply(CrowdController.CC_TAG.KNOCKDOWN);
    }

    public void OnTransition()
    {
    }
}
