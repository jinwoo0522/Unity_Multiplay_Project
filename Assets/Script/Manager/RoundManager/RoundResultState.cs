public class RoundResultState : RoundState
{
    public RoundResultState(RoundManager roundManager) : base(roundManager)
    {
        _transitions.Add(new RoundStartTransition(roundManager, true));
    }
}
