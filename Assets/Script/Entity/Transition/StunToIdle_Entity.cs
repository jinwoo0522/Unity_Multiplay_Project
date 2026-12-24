// 스턴 CC가 풀리면 Idle로 복귀
public class StunToIdle_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.IDLE;

    private CrowdController _crowdController;

    public StunToIdle_Entity(CrowdController crowdController)
    {
        _crowdController = crowdController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        return _crowdController.IsApply(CrowdController.CC_TAG.STUN) == false;
    }

    public void OnTransition()
    {
    }
}
