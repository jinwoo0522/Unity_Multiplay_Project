using UnityEngine;

public interface ITransition 
{
    bool CheckRule(float fTimeDelta);
    void OnTransition();
    public uint NextState {get;}
}
