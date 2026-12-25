using UnityEngine;

public enum CooldownTiming
{
    ON_CAST,
    ON_END,
}

[CreateAssetMenu(fileName = "SkillData", menuName = "Scriptable Objects/SkillData")]
public class SkillData : ScriptableObject
{
    public float fSpeed;
    public float fLifetime;
    public float fDamage;
    public float fSkillDamagePercent;   // 시전자의 스킬피해량 중 이 스킬 피해에 더할 비율(%)
    public float fRadius;
    public float fKnockbackPower;
    public float fKnockbackDecay;
    public float fAirbornePower;
    public float fAirborneDecay;
    public float fFreezeTime;
    public float fStunTime;
    public float fManaCost;
    public float fManaCostPerSecond;
    public float fHealAmountPerSecond;
    public float fCooldown;
    [SerializeField] private Sprite _icon;
    [SerializeField] private CooldownTiming _cooldownTiming;

    public Sprite Icon => _icon;
    public CooldownTiming CooldownTiming => _cooldownTiming;
}
