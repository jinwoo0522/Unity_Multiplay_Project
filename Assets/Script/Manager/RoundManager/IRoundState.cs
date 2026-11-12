public interface IRoundState
{
    public void Enter();
    public void Exit();
    public void Update(double dServerTime);
    public void LateUpdate(double dServerTime);
    public void OnClientDisconnected();
    public void RequestGameOver();
    public bool TryGetTransition(double dServerTime, out IRoundTransition transition);
}
