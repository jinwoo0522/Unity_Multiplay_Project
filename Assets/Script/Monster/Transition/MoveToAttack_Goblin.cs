using UnityEngine;

// 보정값이 포함된 공격 진입 거리 안으로 들어오면 공격 시작
// 타겟을 놓친 프레임에는 거리 계산이 돌면 안 되므로 MoveToIdle 뒤에 등록해야 한다
public class MoveToAttack_Goblin : ITransition
{
    public ushort NextState => (ushort)ENTITY.StateType.ATTACK;

    private MonsterTargeter _targeter;

    private float _fStopDistance;
    private float _fAttackDistanceOffset = 1f;

    public MoveToAttack_Goblin(MonsterTargeter targeter, float fStopDistance)
    {
        _targeter = targeter;
        _fStopDistance = fStopDistance;
    }

    public bool CheckRule(float fTimeDelta)
    {
        return _targeter.IsInRange(_fStopDistance + _fAttackDistanceOffset);
    }

    public void OnTransition()
    {
    }
}
