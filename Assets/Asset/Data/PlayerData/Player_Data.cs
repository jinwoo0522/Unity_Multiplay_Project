using UnityEngine;

[CreateAssetMenu(fileName = "Player_Data", menuName = "Scriptable Objects/Player_Data")]
public class Player_Data : Entity_Data
{
    [Header("점프")]
    public float fJumpAmount = 10f;
    public float fJumpDelay = 0.1f;

    [Header("성장")]
    [SerializeField] private LevelGrowthData _levelGrowth;   // 레벨당 증가 수치

    [Header("UI")]
    [SerializeField] private Sprite _icon;   // HUD 좌측 캐릭터 슬롯에 표시할 초상화
    [SerializeField] private Sprite[] _idleFrames;   // HUD 초상화 Idle 프레임 — 비어 있으면 _icon을 정지 이미지로 표시
    [SerializeField] private float _fIdleFrameRate = 7.2f;   // 초상화 Idle 초당 프레임 수
    [SerializeField] private Sprite[] _hitFrames;   // HUD 초상화 피격 프레임 — 체력이 줄 때 한 번 재생
    [SerializeField] private float _fHitFrameRate = 24f;   // 초상화 피격 초당 프레임 수
    [SerializeField] private Rect   _faceUV = new Rect(0.35f, 0.55f, 0.3f, 0.3f);   // 킬로그용 얼굴 영역 (초상화 텍스처 UV, 좌하단 기준)

    public LevelGrowthData LevelGrowth => _levelGrowth;
    public Sprite Icon   => _icon;
    public Sprite[] IdleFrames => _idleFrames;
    public float IdleFrameRate => _fIdleFrameRate;
    public Sprite[] HitFrames => _hitFrames;
    public float HitFrameRate => _fHitFrameRate;
    public Rect   FaceUV => _faceUV;
}
