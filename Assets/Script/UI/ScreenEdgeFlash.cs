using UnityEngine;
using UnityEngine.UI;

// 로컬 플레이어가 피해·회복·보호막을 받으면 화면 가장자리를 해당 색으로 물들였다가 서서히 지운다
public class ScreenEdgeFlash : MonoBehaviour
{
    private const float HP_EPSILON = 0.01f;   // 부동소수점 오차를 체력 변화로 보지 않기 위한 허용값

    [SerializeField] private Image _edgeImage;
    [SerializeField] private Sprite _damageSprite;   // 핏자국 노이즈 — 피해에만 사용
    [SerializeField] private Sprite _smoothSprite;   // 회복·보호막용
    [SerializeField] private Color _damageColor = new Color(1f, 0.05f, 0.05f, 0.85f);
    [SerializeField] private Color _healColor = new Color(0.2f, 1f, 0.35f, 0.5f);
    [SerializeField] private Color _shieldColor = new Color(1f, 0.85f, 0.15f, 0.6f);
    [SerializeField] private float _fFadeDuration = 0.8f;

    private Stat _stat;
    private StatusEffectList _statusEffects;
    private Color _color;
    private float _fRemainTime;
    private float _fPrevHp;
    private float _fPrevMaxHp;
    private double _dPrevShieldEndTime;
    private bool _isHealPlaying;

    public void Bind(Stat stat, StatusEffectList statusEffects)
    {
        _stat = stat;
        _statusEffects = statusEffects;
        _fPrevHp = _stat.Get_Stat(Stat.STAT_TAG.HP);
        _fPrevMaxHp = _stat.Get_Stat(Stat.STAT_TAG.MAX_HP);
        _dPrevShieldEndTime = GetShieldEndTime();

        _stat.StatChanged += OnStatChanged;
        _statusEffects.Changed += OnStatusEffectsChanged;
    }

    public void Unbind()
    {
        // 플레이어가 먼저 파괴된 뒤에도 구독을 해제해야 하므로 Unity의 파괴 판정을 쓰지 않는다
        if (_stat is null) return;

        _stat.StatChanged -= OnStatChanged;
        _statusEffects.Changed -= OnStatusEffectsChanged;
        _stat = null;
        _statusEffects = null;
    }

    private void Awake()
    {
        _edgeImage.enabled = false;
    }

    private void Update()
    {
        if (_fRemainTime <= 0f) return;

        _fRemainTime -= Time.deltaTime;
        ApplyAlpha();
    }

    private void OnStatChanged(Stat.STAT_TAG tag)
    {
        if (tag == Stat.STAT_TAG.MAX_HP)
        {
            // 레벨업은 최대 체력이 오른 만큼 현재 체력도 이어서 오른다 — 그만큼은 회복으로 보지 않는다
            float fMaxHp = _stat.Get_Stat(Stat.STAT_TAG.MAX_HP);
            _fPrevHp += fMaxHp - _fPrevMaxHp;
            _fPrevMaxHp = fMaxHp;
            return;
        }

        if (tag != Stat.STAT_TAG.HP) return;

        float fHp = _stat.Get_Stat(Stat.STAT_TAG.HP);
        if (Mathf.Abs(fHp - _fPrevHp) < HP_EPSILON) return;

        if (fHp < _fPrevHp)
            Play(_damageSprite, _damageColor, false);
        // 지속 회복이 피해·보호막 표시를 바로 덮어쓰지 않게 한다
        else if (_fRemainTime <= 0f || _isHealPlaying)
            Play(_smoothSprite, _healColor, true);

        _fPrevHp = fHp;
    }

    private void OnStatusEffectsChanged()
    {
        double dEndTime = GetShieldEndTime();
        // 보호막이 사라질 때는 0으로 바뀌므로 표시하지 않는다
        if (dEndTime > 0d && dEndTime != _dPrevShieldEndTime)
            Play(_smoothSprite, _shieldColor, false);

        _dPrevShieldEndTime = dEndTime;
    }

    private double GetShieldEndTime()
    {
        for (int i = 0; i < _statusEffects.Count; i++)
        {
            StatusEffectEntry entry = _statusEffects.Get(i);
            if (entry.type == StatusEffectType.SHIELD) return entry.dEndTime;
        }

        return 0d;
    }

    private void Play(Sprite sprite, Color color, bool isHeal)
    {
        _edgeImage.sprite = sprite;
        _color = color;
        _isHealPlaying = isHeal;
        _fRemainTime = _fFadeDuration;
        ApplyAlpha();
    }

    private void ApplyAlpha()
    {
        float fRatio = Mathf.Clamp01(_fRemainTime / _fFadeDuration);
        Color color = _color;
        color.a *= fRatio;
        _edgeImage.color = color;
        _edgeImage.enabled = fRatio > 0f;
    }
}
