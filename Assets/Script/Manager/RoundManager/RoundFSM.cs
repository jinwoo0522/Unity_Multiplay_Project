using System.Collections.Generic;

public class RoundFSM
{
    public IRoundState CurrentState => _currentState;

    private readonly Dictionary<RoundManager.RoundPhase, IRoundState> _states = new();
    private readonly RoundManager _roundManager;
    private IRoundState _currentState;
    private RoundManager.RoundPhase _currentPhase;
    private bool _isInitialized;

    public RoundFSM(RoundManager roundManager)
    {
        _roundManager = roundManager;
        CreateStates(roundManager);
        TransitionTo(RoundManager.RoundPhase.WAITING);
    }

    public void Update(double dServerTime)
    {
        if (!_isInitialized) return;

        _currentState.Update(dServerTime);
        CheckTransition(dServerTime);
    }

    public void LateUpdate(double dServerTime)
    {
        if (!_isInitialized) return;

        _currentState.LateUpdate(dServerTime);
        CheckTransition(dServerTime);
    }

    internal void OnClientDisconnected()
    {
        _currentState.OnClientDisconnected();
    }

    internal void RequestGameOver()
    {
        _currentState.RequestGameOver();
    }

    public void TransitionTo(RoundManager.RoundPhase nextState)
    {
        if (_isInitialized && _currentPhase == nextState) return;

        IRoundState state = _states[nextState];
        if (_isInitialized)
            _currentState.Exit();

        _currentState = state;
        _currentPhase = nextState;
        _isInitialized = true;
        _roundManager.SetPhase(nextState);
        _currentState.Enter();
    }

    private void CreateStates(RoundManager roundManager)
    {
        _states.Add(RoundManager.RoundPhase.WAITING, new RoundWaitingState(roundManager));
        _states.Add(RoundManager.RoundPhase.PREPARING, new RoundPreparingState(roundManager));
        _states.Add(RoundManager.RoundPhase.PLAYING, new RoundPlayingState(roundManager));
        _states.Add(RoundManager.RoundPhase.RESULT, new RoundResultState(roundManager));
        _states.Add(RoundManager.RoundPhase.GAME_OVER, new RoundGameOverState(roundManager));
    }

    private void CheckTransition(double dServerTime)
    {
        if (!_currentState.TryGetTransition(dServerTime, out IRoundTransition transition)) return;
        if (transition.NextState == _currentPhase) return;

        transition.OnTransition();
        TransitionTo(transition.NextState);
    }
}
