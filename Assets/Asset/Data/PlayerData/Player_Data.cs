using UnityEngine;

[CreateAssetMenu(fileName = "Player_Data", menuName = "Scriptable Objects/Player_Data")]
public class Player_Data : Entity_Data
{
    [Header("점프")]
    public float fJumpAmount = 10f;
    public float fJumpDelay = 0.1f;

    [Header("UI")]
    [SerializeField] private Sprite _icon;   // HUD 좌측 캐릭터 슬롯에 표시할 초상화
    [SerializeField] private Rect   _faceUV = new Rect(0.35f, 0.55f, 0.3f, 0.3f);   // 킬로그용 얼굴 영역 (초상화 텍스처 UV, 좌하단 기준)

    public Sprite Icon   => _icon;
    public Rect   FaceUV => _faceUV;
}
