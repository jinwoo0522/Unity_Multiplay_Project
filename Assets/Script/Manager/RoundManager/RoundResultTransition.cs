public class RoundResultTransition : IRoundTransition
{
    public RoundManager.RoundPhase NextState => RoundManager.RoundPhase.RESULT;
    public bool IsComplete => _isRoundComplete;

    private bool _isRoundComplete;

    public bool CheckRule(double dServerTime)
    {
        return _isRoundComplete;
    }

    public void OnTransition() { }

    public void Complete()
    {
        _isRoundComplete = true;
    }

    public void Reset()
    {
        _isRoundComplete = false;
    }
}
