using UnityEngine;

// 경험치 구슬 연출 — 임의 방향으로 살짝 떠오른 뒤 가속하며 플레이어 몸으로 들어간다
// 표현 전용이라 각 클라이언트가 로컬로 재생하고, 경험치 지급은 PlayerLevel이 같은 시간표로 서버에서 처리한다
public class ExpOrb : MonoBehaviour, IPoolable
{
    public IPoolReturner Handler { get; set; }

    [SerializeField] private ParticleSystem _core;
    [SerializeField] private ParticleSystem _glow;
    [SerializeField] private TrailRenderer _trail;

    [Header("부유")]
    [SerializeField] private float _fFloatDistance = 0.9f;
    [SerializeField] private float _fFloatRise = 0.6f;
    [SerializeField] private float _fBobHeight = 0.08f;
    [SerializeField] private float _fBobSpeed = 6f;

    [Header("색")]
    [SerializeField] private Vector2 _vHueRange = new Vector2(0.19f, 0.42f);   // 연두 ~ 청록 사이의 색상값
    [SerializeField] private float _fGlowAlpha = 0.6f;

    private CharacterController _target;
    private Vector3 _vStart;
    private Vector3 _vDrift;
    private float _fFloatTime;
    private float _fHomeTime;
    private float _fElapsed;
    private float _fBobPhase;

    public void Play(Vector3 vStart, CharacterController target, float fFloatTime, float fHomeTime)
    {
        _target = target;
        _vStart = vStart;
        _fFloatTime = fFloatTime;
        _fHomeTime = fHomeTime;
        _fElapsed = 0f;
        _fBobPhase = Random.Range(0f, Mathf.PI * 2f);

        Vector2 vSide = Random.insideUnitCircle * _fFloatDistance;
        _vDrift = new Vector3(vSide.x, _fFloatRise * Random.Range(0.3f, 1f), vSide.y);

        transform.position = vStart;
        ApplyRandomColor();
        _trail.Clear();
        _core.Play();
        _glow.Play();
    }

    public void Active() => gameObject.SetActive(true);

    public void Release() => gameObject.SetActive(false);

    public void Destroy() => GameObject.Destroy(gameObject);

    private void Update()
    {
        // 날아가는 도중 라운드가 바뀌면 플레이어가 먼저 파괴된다
        if (_target == null)
        {
            Handler.Return(this);
            return;
        }

        _fElapsed += Time.deltaTime;

        float fFloat = Mathf.Clamp01(_fElapsed / _fFloatTime);
        float fEaseOut = 1f - (1f - fFloat) * (1f - fFloat);
        Vector3 vHover = _vStart + _vDrift * fEaseOut;
        vHover.y += Mathf.Sin(_fElapsed * _fBobSpeed + _fBobPhase) * _fBobHeight * fEaseOut;

        // 세제곱으로 보간해 천천히 끌려오다 급격히 빨라진다. 대상이 움직여도 도착 시각은 변하지 않는다
        float fHome = Mathf.Clamp01((_fElapsed - _fFloatTime) / _fHomeTime);
        Vector3 vBody = _target.transform.TransformPoint(_target.center);
        transform.position = Vector3.Lerp(vHover, vBody, fHome * fHome * fHome);

        if (fHome >= 1f)
            Handler.Return(this);
    }

    private void ApplyRandomColor()
    {
        Color color = Random.ColorHSV(_vHueRange.x, _vHueRange.y, 0.75f, 1f, 0.85f, 1f);

        ParticleSystem.MainModule core = _core.main;
        core.startColor = Color.Lerp(color, Color.white, 0.25f);

        Color glowColor = color;
        glowColor.a = _fGlowAlpha;
        ParticleSystem.MainModule glow = _glow.main;
        glow.startColor = glowColor;

        _trail.startColor = glowColor;
        glowColor.a = 0f;
        _trail.endColor = glowColor;
    }
}
