using UnityEngine;

// 스턴 — 지정한 시간 동안 행동 불가. 머리 위 표시는 StatusEffectList를 보는 StunEffect가 담당한다
public class CC_Stun : ICrowdControl
{
    public bool isFlag {get; private set;}
    public float fDuration {get; private set;}

    private float _fTime;

    public void Apply(ICrowdControl.CCData data)
    {
        // 이미 걸린 스턴이 더 길게 남았으면 짧은 스턴이 줄이지 않게 한다
        _fTime = isFlag ? Mathf.Max(_fTime, data._fValue) : data._fValue;
        isFlag = true;
        fDuration = _fTime;
    }

    public void Tick(float fTimeDelta)
    {
        _fTime -= fTimeDelta;
    }

    public bool IsExpired()
    {
        return _fTime <= 0f;
    }

    public void Restore()
    {
        isFlag = false;
    }
}
