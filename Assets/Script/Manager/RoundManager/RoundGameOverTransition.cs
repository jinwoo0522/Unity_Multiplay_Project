public class RoundGameOverTransition : IRoundTransition
{
    public RoundManager.RoundPhase NextState => RoundManager.RoundPhase.GAME_OVER;
    public bool IsRequested => _isGameOverRequested;

    private bool _isGameOverRequested;

    public bool CheckRule(double dServerTime)
    {
        return _isGameOverRequested;
    }

    public void OnTransition() { }

    public void Request()
    {
        _isGameOverRequested = true;
    }

    public void Reset()
    {
        _isGameOverRequested = false;
    }
}
