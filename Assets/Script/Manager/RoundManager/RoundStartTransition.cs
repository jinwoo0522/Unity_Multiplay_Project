public class RoundStartTransition : IRoundTransition
{
    public RoundManager.RoundPhase NextState => RoundManager.RoundPhase.PREPARING;

    private readonly RoundManager _roundManager;
    private readonly bool _isRespawn;

    public RoundStartTransition(RoundManager roundManager, bool isRespawn)
    {
        _roundManager = roundManager;
        _isRespawn = isRespawn;
    }

    public bool CheckRule(double dServerTime)
    {
        return dServerTime >= _roundManager.PhaseEndTime && _roundManager.CanStartRound;
    }

    public void OnTransition()
    {
        _roundManager.StartRound(_isRespawn);
    }
}
