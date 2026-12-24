using UnityEngine;

// 누움 상태 — 넘어지는 모션의 마지막 자세를 유지한 채 넘어짐 CC가 풀릴 때까지 기다린다
// 상체 잠금은 넘어짐 상태에서 이어지며, 해제는 일어남 상태(EntityGetupState)의 Exit가 담당한다
public class EntityLayState : EntityState
{
    private IEntityMovement _move;
    private CrowdController _crowdController;

    public EntityLayState(Entity entity)
    {
        _move = entity._move;
        _crowdController = entity._crowdController;
    }

    public override void Create()
    {
        TransitionList.Add(new LayToGetup_Entity(_crowdController));
    }

    // 애니메이션 상태를 바꾸지 않아야 넘어진 마지막 자세가 그대로 유지된다
    public override void Enter()
    {
    }

    public override void Exit()
    {
    }

    protected override void UpdateState(float fTimedelta, uint curState)
    {
        _move.Gravity();
    }
}
