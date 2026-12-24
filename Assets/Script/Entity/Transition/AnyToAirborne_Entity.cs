using UnityEngine;

public class AnyToAirborne_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.AIRBORNE;


    CrowdController _crowdController;
    public AnyToAirborne_Entity(CrowdController crowdController)
    {
        _crowdController = crowdController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        // 빙결 중에는 FROZEN을 유지한다 — 전환하면 Frozen Exit가 상체 잠금을 풀어 빙결 중 공격이 가능해진다
        // 띄우는 이동은 CrowdController가 상태와 무관하게 계속 적용한다
        if(_crowdController.IsApply(CrowdController.CC_TAG.FREEZE) == true)
            return false;

        // 스턴도 같은 이유로 STUN을 유지한다
        if(_crowdController.IsApply(CrowdController.CC_TAG.STUN) == true)
            return false;

        if(_crowdController.IsApply(CrowdController.CC_TAG.AIRBORNE) == true)
            return true;

        return false;
    }

    public void OnTransition()
    {
    }
}
