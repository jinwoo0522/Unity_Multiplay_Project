using UnityEngine;

[System.Serializable]
public class RecoveryModule : ISkillModule
{
    private Skill _skill;
    private Stat _stat;
    private readonly StatStepTimer _stepTimer = new();

    public void Bind(Skill skill)
    {
        _skill = skill;
    }

    public void Enter()
    {
        _stat = _skill.Owner.GetComponent<Stat>();
        _stepTimer.Reset();
    }

    public void ServerTick(float fTimeDelta)
    {
        _skill.transform.position = _skill.Owner.transform.position;

        if (_stepTimer.Tick(fTimeDelta, out float fStepTime) == false) return;

        float fHealAmount = _skill.Data.fHealAmountPerSecond * fStepTime;
        _stat.Heal(fHealAmount);
    }
}
