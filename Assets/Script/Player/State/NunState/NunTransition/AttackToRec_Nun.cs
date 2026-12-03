using UnityEngine;

// 공격 애니메이션이 끝났는데 다음 공격 입력이 없으면 Rec로
// (AttackToNext_Nun보다 뒤에 등록해야 입력이 있을 때 다음 공격이 우선된다)
public class AttackToRec_Nun : ITransition
{
    public uint NextState => _recState;

    readonly uint _recState;
    EntityAnimator _aniController;

    public AttackToRec_Nun(uint recState, EntityAnimator aniController)
    {
        _recState = recState;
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
