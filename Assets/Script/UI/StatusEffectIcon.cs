using UnityEngine;
using UnityEngine.UI;

// 효과 아이콘 한 칸 — 시간이 지날수록 어두운 덮개가 시계 방향으로 차오르고, 다 차면 목록에서 사라진다
public class StatusEffectIcon : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private Image _overlay;

    public void SetData(Sprite icon, Color color)
    {
        _icon.sprite = icon;
        _icon.color  = color;
    }

    public void SetElapsedRatio(float fRatio)
    {
        _overlay.fillAmount = fRatio;
    }
}
