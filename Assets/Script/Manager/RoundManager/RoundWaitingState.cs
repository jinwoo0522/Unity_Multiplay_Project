public class RoundWaitingState : RoundState
{
    public RoundWaitingState(RoundManager roundManager) : base(roundManager)
    {
        _transitions.Add(new RoundStartTransition(roundManager, false));
    }

    public override void Enter()
    {
        base.Enter();
        _roundManager.BeginWaiting();
    }
}
