public class RoundPlayingTransition : IRoundTransition
{
    public RoundManager.RoundPhase NextState => RoundManager.RoundPhase.PLAYING;

    private readonly RoundManager _roundManager;

    public RoundPlayingTransition(RoundManager roundManager)
    {
        _roundManager = roundManager;
    }

    public bool CheckRule(double dServerTime)
    {
        return dServerTime >= _roundManager.PhaseEndTime;
    }

    public void OnTransition() { }
}
