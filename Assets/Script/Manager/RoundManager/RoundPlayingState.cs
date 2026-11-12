using System.Collections.Generic;

public class RoundPlayingState : RoundState
{
    private readonly RoundResultTransition _resultTransition;

    protected override bool HasPendingTransition => base.HasPendingTransition || _resultTransition.IsComplete;

    public RoundPlayingState(RoundManager roundManager) : base(roundManager)
    {
        _resultTransition = new RoundResultTransition();
        _transitions.Add(_resultTransition);
    }

    public override void Enter()
    {
        base.Enter();
        _resultTransition.Reset();
        _roundManager.BeginCombat();
    }

    public override void Update(double dServerTime)
    {
        _isTransitionCheckReady = false;
    }

    public override void LateUpdate(double dServerTime)
    {
        if (!HasPendingTransition && _roundManager.TryGetRoundWinners(dServerTime, out List<ulong> winners))
            CompleteRound(winners);

        _roundManager.ClearDeathsThisFrame();
        _isTransitionCheckReady = true;
    }

    public override void OnClientDisconnected()
    {
        if (HasPendingTransition) return;

        List<ulong> survivors = _roundManager.GetSurvivors();
        if (survivors.Count == 1)
            CompleteRound(survivors);
    }

    private void CompleteRound(List<ulong> winners)
    {
        _roundManager.EndRound(winners);
        _resultTransition.Complete();
    }
}
