using UnityEngine;

[CreateAssetMenu(fileName = "Player_Data", menuName = "Scriptable Objects/Player_Data")]
public class Player_Data : Entity_Data
{
    [Header("점프")]
    public float fJumpAmount = 10f;
    public float fJumpDelay = 0.1f;

    [Header("UI")]
    [SerializeField] private Sprite _icon;   // HUD 좌측 캐릭터 슬롯에 표시할 초상화

    public Sprite Icon => _icon;
}
