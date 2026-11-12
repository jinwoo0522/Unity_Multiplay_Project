public class RoundGameOverState : RoundState
{
    public RoundGameOverState(RoundManager roundManager) : base(roundManager)
    {
        _transitions.Clear();
    }

    public override void Update(double dServerTime)
    {
        if (dServerTime >= _roundManager.PhaseEndTime)
            _roundManager.ReturnToMainMenu();
    }
}
