using UnityEngine;

// 일어나는 모션이 끝까지 재생되면 대기로 복귀
public class GetupToIdle_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.IDLE;

    private EntityAnimator _aniController;

    public GetupToIdle_Entity(EntityAnimator aniController)
    {
        _aniController = aniController;
    }

    public bool CheckRule(float fTimeDelta)
    {
        return _aniController.IsCurrentStateFinished();
    }

    public void OnTransition()
    {
    }
}
