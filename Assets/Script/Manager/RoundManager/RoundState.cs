using System.Collections.Generic;

public abstract class RoundState : IRoundState
{
    protected readonly RoundManager _roundManager;
    protected readonly List<IRoundTransition> _transitions = new();
    protected readonly RoundGameOverTransition _gameOverTransition;
    protected bool _isTransitionCheckReady;
    protected virtual bool HasPendingTransition => _gameOverTransition.IsRequested;

    protected RoundState(RoundManager roundManager)
    {
        _roundManager = roundManager;
        _gameOverTransition = new RoundGameOverTransition();
        _transitions.Add(_gameOverTransition);
    }

    public virtual void Enter()
    {
        _gameOverTransition.Reset();
    }
    public virtual void Exit() { }

    public virtual void Update(double dServerTime)
    {
        _isTransitionCheckReady = true;
    }

    public virtual void LateUpdate(double dServerTime)
    {
        _isTransitionCheckReady = false;
    }

    public virtual void OnClientDisconnected() { }

    public void RequestGameOver()
    {
        _gameOverTransition.Request();
    }

    public bool TryGetTransition(double dServerTime, out IRoundTransition transition)
    {
        foreach (IRoundTransition candidate in _transitions)
        {
            // 퇴장에 따른 게임 종료는 갱신 단계와 관계없이 우선 처리한다.
            if (!_isTransitionCheckReady && candidate.NextState != RoundManager.RoundPhase.GAME_OVER) continue;
            if (!candidate.CheckRule(dServerTime)) continue;

            transition = candidate;
            return true;
        }

        transition = default;
        return false;
    }
}
