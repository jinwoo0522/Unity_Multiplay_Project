using UnityEngine;

// 넘어짐 CC가 풀리면 일어난다
public class KnockdownToGetup_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.GETUP;

    private CrowdController _crowdController;

    public KnockdownToGetup_Entity(CrowdController crowdController)
    {
        _crowdController = crowdController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        return _crowdController.IsApply(CrowdController.CC_TAG.KNOCKDOWN) == false;
    }

    public void OnTransition()
    {
    }
}
