using UnityEngine;

// 캐릭터별 성장 수치 — 레벨이 1 오를 때마다 더해지는 값
[CreateAssetMenu(fileName = "LevelGrowthData", menuName = "Scriptable Objects/LevelGrowthData")]
public class LevelGrowthData : ScriptableObject
{
    public float MaxHp => _fMaxHp;
    public float MaxMana => _fMaxMana;
    public float SkillDamage => _fSkillDamage;
    public float MoveSpeed => _fMoveSpeed;

    [SerializeField] private float _fMaxHp;
    [SerializeField] private float _fMaxMana;
    [SerializeField] private float _fSkillDamage;
    [SerializeField] private float _fMoveSpeed;     // 걷기·달리기에 똑같이 더한다
}
