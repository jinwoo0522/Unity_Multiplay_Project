using UnityEngine;

// 넘어짐 — 넘어지는 모션과 누워 있는 시간을 합친 만큼 유지되고, 풀리면 상태머신이 누움(LAY)에서 일어남(GETUP)으로 넘긴다
public class CC_Knockdown : ICrowdControl
{
    public bool isFlag {get; private set;}
    public float fDuration => fFallDuration + fLieDuration;

    // 넘어지는 모션 길이(초) — 모든 캐릭터 공통, 각 Animator의 Knockdown 재생 속도도 이 길이에 맞춰져 있다
    private const float fFallDuration = 0.8f;
    private const float fLieDuration = 2f;   // 누워 있는 시간(초)

    private float _fTime;

    public void Apply(ICrowdControl.CCData data)
    {
        isFlag = true;
        _fTime = fDuration;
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
