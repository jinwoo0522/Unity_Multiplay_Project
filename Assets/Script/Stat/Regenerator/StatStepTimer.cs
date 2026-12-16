// 매 프레임 회복·소모를 일정 간격으로 묶어 스탯 동기화 횟수를 줄인다
public class StatStepTimer
{
    public const float Interval = 0.2f;

    private float _fElapsed;

    public void Reset()
    {
        _fElapsed = 0f;
    }

    // 간격이 차면 그동안 쌓인 시간을 돌려준다
    public bool Tick(float fTimeDelta, out float fStepTime)
    {
        _fElapsed += fTimeDelta;
        fStepTime = _fElapsed;
        if (_fElapsed < Interval) return false;

        _fElapsed = 0f;
        return true;
    }
}
