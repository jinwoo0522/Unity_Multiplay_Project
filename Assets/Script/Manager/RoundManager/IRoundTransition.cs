public interface IRoundTransition
{
    public RoundManager.RoundPhase NextState { get; }

    public bool CheckRule(double dServerTime);
    public void OnTransition();
}
