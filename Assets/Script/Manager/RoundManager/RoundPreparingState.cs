public class RoundPreparingState : RoundState
{
    public RoundPreparingState(RoundManager roundManager) : base(roundManager)
    {
        _transitions.Add(new RoundPlayingTransition(roundManager));
    }

    public override void Enter()
    {
        base.Enter();
        _roundManager.PrepareRound();
    }
}
