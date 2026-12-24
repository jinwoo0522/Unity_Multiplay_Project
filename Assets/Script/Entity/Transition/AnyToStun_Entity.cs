// 스턴 CC가 걸리면 전환한다 — 빙결이 겹치면 빙결이 우선이고, 빙결이 먼저 풀리면 남은 시간만큼 스턴으로 이어진다
public class AnyToStun_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.STUN;

    private CrowdController _crowdController;

    public AnyToStun_Entity(CrowdController crowdController)
    {
        _crowdController = crowdController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        if(_crowdController.IsApply(CrowdController.CC_TAG.FREEZE) == true)
            return false;

        return _crowdController.IsApply(CrowdController.CC_TAG.STUN);
    }

    public void OnTransition()
    {
    }
}
