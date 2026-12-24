using UnityEngine;

// 넘어지는 모션이 끝까지 재생되면 누운 상태로 넘어간다
public class KnockdownToLay_Entity : ITransition
{
    public uint NextState => (uint)ENTITY.StateType.LAY;

    private EntityAnimator _aniController;

    public KnockdownToLay_Entity(EntityAnimator aniController)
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
