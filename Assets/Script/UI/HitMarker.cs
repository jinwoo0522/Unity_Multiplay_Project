using UnityEngine;

// 적에게 피해를 입히면 X자 가시 4개가 중앙으로 찔러 들어왔다가 돌아간다 — 서버가 확정한 피해 알림(CombatTextUI)으로 재생
public class HitMarker : MonoBehaviour
{
    // 가시 끝(스프라이트 피벗)이 중앙을 향하도록 대각선 4방향에 배치한다
    private static readonly Vector2[] vSpikeDirs =
    {
        new Vector2(1f, 1f).normalized, new Vector2(-1f, 1f).normalized,
        new Vector2(-1f, -1f).normalized, new Vector2(1f, -1f).normalized,
    };

    [SerializeField] private RectTransform[] _spikes;
    [SerializeField] private float _fFarOffset = 16f;     // 시작·복귀 시 가시 끝과 중앙 사이 거리
    [SerializeField] private float _fNearOffset = 2f;     // 가장 깊이 찔러 들어왔을 때 거리
    [SerializeField] private float _fDuration = 0.25f;    // 찔렀다 돌아오는 시간 — 돌아오면 바로 사라진다

    private float _fElapsed;

    private void Awake()
    {
        for (int i = 0; i < _spikes.Length; i++)
            _spikes[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-vSpikeDirs[i].y, -vSpikeDirs[i].x) * Mathf.Rad2Deg - 90f);

        _fElapsed = _fDuration;
        SetSpikesActive(false);
    }

    public void Play()
    {
        _fElapsed = 0f;
        SetSpikesActive(true);
        ApplyOffset(_fFarOffset);
    }

    private void Update()
    {
        if (_fElapsed >= _fDuration) return;

        _fElapsed += Time.deltaTime;
        float fT = Mathf.Clamp01(_fElapsed / _fDuration);
        ApplyOffset(Mathf.Lerp(_fFarOffset, _fNearOffset, Mathf.Sin(fT * Mathf.PI)));

        if (fT >= 1f)
            SetSpikesActive(false);
    }

    private void ApplyOffset(float fOffset)
    {
        for (int i = 0; i < _spikes.Length; i++)
            _spikes[i].anchoredPosition = vSpikeDirs[i] * fOffset;
    }

    private void SetSpikesActive(bool isActive)
    {
        foreach (RectTransform spike in _spikes)
            spike.gameObject.SetActive(isActive);
    }
}
