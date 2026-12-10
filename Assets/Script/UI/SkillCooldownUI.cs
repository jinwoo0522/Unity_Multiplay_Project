using UnityEngine;
using UnityEngine.UI;

// 스킬 쿨타임 HUD 컨트롤러 (owner 로컬 전용, NetworkBehaviour 아님).
// 오버레이 Image의 fillAmount로 쿨타임 진행을 표시한다.
// 슬롯 0=Q(Buff), 슬롯 1=우클릭(Attack_Skill).
public class SkillCooldownUI : MonoBehaviour
{
    [SerializeField] private Image[] _overlays;
    [SerializeField] private Image[] _icons;      // 각 슬롯의 자식 Icon 이미지 (슬롯 프레임 이미지가 아님)

    private readonly float[] _remainingTimes = { -1f, -1f };
    private readonly float[] _totalTimes = new float[2];

    public void SetCooldown(int iSlot, float fRemainingTime, float fTotalTime)
    {
        if (IsValidSlot(iSlot) == false) return;

        _totalTimes[iSlot] = fTotalTime;
        _remainingTimes[iSlot] = fRemainingTime;

        RefreshOverlay(iSlot);
    }

    public void SetIcon(int iSlot, Sprite icon)
    {
        if (IsValidSlot(iSlot) == false || iSlot >= _icons.Length) return;

        // 슬롯 프레임이 아닌 슬롯 안의 Icon 이미지에 스킬 그림을 넣는다 — 그림이 없으면 빈 흰 사각형 대신 숨긴다
        _icons[iSlot].sprite = icon;
        _icons[iSlot].enabled = icon != null;
    }

    private void Update()
    {
        for (int i = 0; i < _remainingTimes.Length; ++i)
        {
            if (_remainingTimes[i] <= 0f) continue;

            _remainingTimes[i] = Mathf.Max(0f, _remainingTimes[i] - Time.unscaledDeltaTime);
            RefreshOverlay(i);
        }
    }

    private bool IsValidSlot(int iSlot)
    {
        return iSlot >= 0 && iSlot < _overlays.Length;
    }

    private void RefreshOverlay(int iSlot)
    {
        bool isCoolingDown = _remainingTimes[iSlot] > 0f && _totalTimes[iSlot] > 0f;
        _overlays[iSlot].gameObject.SetActive(isCoolingDown);
        _overlays[iSlot].fillAmount = isCoolingDown
            ? _remainingTimes[iSlot] / _totalTimes[iSlot]
            : 0f;
    }

}
