using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 좌측 하단 HUD — 로컬 플레이어의 이름·HP·마나·경험치를 표시하는 씬 단일 오브젝트.
// BattleUIManager가 로컬 플레이어의 PlayerHUDBinder에 전달해 연결한다.
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Slider          _hpSlider;
    [SerializeField] private Slider          _manaSlider;
    [SerializeField] private Slider          _expSlider;

    // 바 가운데 "현재 / 최대" 수치 — 씬의 HPBar/ManaBar 아래 HPValueText/ManaValueText를 연결
    [SerializeField] private TextMeshProUGUI _hpValueText;
    [SerializeField] private TextMeshProUGUI _manaValueText;
    [SerializeField] private TextMeshProUGUI _levelText;   // 경험치 바 위의 현재 레벨

    // 슬롯 프레임(PlayerSlot)이 아닌 프레임 안쪽의 캐릭터 초상화 이미지
    [SerializeField] private Image           _characterIcon;

    private Sprite[] _idleFrames = new Sprite[0];
    private float    _fIdleFrameRate;
    private float    _fIdleStartTime;
    private Sprite[] _hitFrames = new Sprite[0];
    private float    _fHitFrameRate;
    private float    _fHitStartTime;
    private bool     _isHitPlaying;

    // 인스펙터 연결이 빠져도 예외로 BattleUIManager의 나머지 바인딩(스킬 쿨타임·전투 텍스트)이 끊기지 않도록 경고만 남긴다
    public void SetName(string name)
    {
        if (IsLinked(_nameText, nameof(_nameText)) == false) return;
        _nameText.text = name;
    }

    public void SetIcon(Sprite icon, Sprite[] idleFrames, float fIdleFrameRate)
    {
        if (IsLinked(_characterIcon, nameof(_characterIcon)) == false) return;
        _characterIcon.sprite  = icon;
        _characterIcon.enabled = icon != null;
        _idleFrames            = idleFrames;
        _fIdleFrameRate        = fIdleFrameRate;
    }

    public void SetHitFrames(Sprite[] hitFrames, float fHitFrameRate)
    {
        _hitFrames     = hitFrames;
        _fHitFrameRate = fHitFrameRate;
        _isHitPlaying  = false;
    }

    // 재생 중에 다시 맞으면 처음부터 다시 재생한다
    public void PlayHit()
    {
        _fHitStartTime = Time.time;
        _isHitPlaying  = _hitFrames.Length > 0;
    }

    public void SetHp(float cur, float max)
    {
        if (IsLinked(_hpSlider, nameof(_hpSlider)) == false) return;
        _hpSlider.maxValue = max;
        _hpSlider.value    = cur;
        SetValueText(_hpValueText, cur, max);
    }

    public void SetMana(float cur, float max)
    {
        if (IsLinked(_manaSlider, nameof(_manaSlider)) == false) return;
        _manaSlider.maxValue = max;
        _manaSlider.value    = cur;
        SetValueText(_manaValueText, cur, max);
    }

    // 최대 레벨이면 필요 경험치가 0으로 들어온다 — 바를 가득 채운다
    public void SetExp(int iLevel, int iExp, int iRequiredExp)
    {
        if (IsLinked(_expSlider, nameof(_expSlider)) == false) return;

        bool isMaxLevel = iRequiredExp == 0;
        _expSlider.maxValue = isMaxLevel ? 1f : iRequiredExp;
        _expSlider.value    = isMaxLevel ? 1f : iExp;
        _levelText.SetText("Lv. {0}", iLevel);
    }

    // 소수 재생(마나 리젠 등)이 있어도 깔끔하게 보이도록 정수로 표시 — 0.x 남은 체력이 0으로 보이지 않게 올림
    private void SetValueText(TextMeshProUGUI text, float cur, float max)
    {
        if (text == null) return;
        text.SetText("{0} / {1}", Mathf.Ceil(cur), Mathf.Ceil(max));
    }

    private void Update()
    {
        if (_isHitPlaying)
        {
            int iHitFrame = (int)((Time.time - _fHitStartTime) * _fHitFrameRate);
            if (iHitFrame < _hitFrames.Length)
            {
                _characterIcon.sprite = _hitFrames[iHitFrame];
                return;
            }

            // 피격 마지막 자세가 Idle 첫 장과 같으므로 Idle을 처음부터 잇는다
            _isHitPlaying   = false;
            _fIdleStartTime = Time.time;
        }

        if (_idleFrames.Length == 0) return;

        int iFrame = (int)((Time.time - _fIdleStartTime) * _fIdleFrameRate) % _idleFrames.Length;
        _characterIcon.sprite = _idleFrames[iFrame];
    }

    private bool _isWarned;

    private bool IsLinked(Object target, string fieldName)
    {
        if (target != null) return true;

        if (_isWarned == false)
        {
            Debug.LogWarning($"PlayerHUD: {fieldName}가 연결되지 않았습니다.", this);
            _isWarned = true;
        }
        return false;
    }
}
