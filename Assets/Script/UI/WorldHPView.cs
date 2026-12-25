using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WorldHPView : MonoBehaviour
{
    [SerializeField] private Slider _hpSlider;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _damageTrail;
    [SerializeField] private float _fTrailHoldTime = 0.3f;
    [SerializeField] private float _fTrailShrinkTime = 0.5f;
    [SerializeField] private Color _levelColor = new Color(0.55f, 1f, 0.35f);

    private string _strName;
    private int _iLevel;   // 0이면 레벨이 없는 대상(몬스터)이라 이름만 표시한다
    private float _fTrailRatio = 1f;
    private float _fTrailTimer;

    public void SetHp(float fHp, float fMaxHp)
    {
        float fRatio = fHp / fMaxHp;

        // 잔상이 남은 채 또 맞으면 지금 보이는 끝점부터 이어서 깎인 구간을 보여준다
        if (fRatio < _hpSlider.value)
        {
            _fTrailRatio = _damageTrail.enabled ? GetTrailEnd() : _hpSlider.value;

            _fTrailTimer = 0f;
            _damageTrail.enabled = true;
        }
        else if (fRatio > _hpSlider.value)
        {
            HideTrail();
        }

        _hpSlider.value = fRatio;
        UpdateTrail();
    }

    public void SetName(string strName)
    {
        _strName = strName;
        RefreshNameText();
    }

    public void SetLevel(int iLevel)
    {
        _iLevel = iLevel;
        RefreshNameText();
    }

    private void Awake()
    {
        HideTrail();
    }

    private void Update()
    {
        if (_damageTrail.enabled == false) return;

        _fTrailTimer += Time.deltaTime;
        if (_fTrailTimer >= _fTrailHoldTime + _fTrailShrinkTime)
        {
            HideTrail();
            return;
        }

        UpdateTrail();
    }

    private void RefreshNameText()
    {
        _nameText.text = _iLevel > 0
            ? $"<color=#{ColorUtility.ToHtmlStringRGB(_levelColor)}>Lv.{_iLevel}</color> {_strName}"
            : _strName;
    }

    private void UpdateTrail()
    {
        RectTransform trailRect = _damageTrail.rectTransform;
        trailRect.anchorMin = new Vector2(_hpSlider.value, 0f);
        trailRect.anchorMax = new Vector2(GetTrailEnd(), 1f);
    }

    // 유지 시간이 지나면 끝점이 현재 HP 쪽으로 줄어든다
    private float GetTrailEnd()
    {
        float fShrink = Mathf.Clamp01((_fTrailTimer - _fTrailHoldTime) / _fTrailShrinkTime);
        return Mathf.Lerp(_fTrailRatio, _hpSlider.value, fShrink);
    }

    private void HideTrail()
    {
        _damageTrail.enabled = false;
        _fTrailRatio = _hpSlider.value;
    }
}
