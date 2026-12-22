using System.Collections.Generic;
using UnityEngine;

public class CrowdController : MonoBehaviour
{
    public enum CC_TAG
    {
        KNOCKBACK,
        FREEZE,
        AIRBORNE,
        KNOCKDOWN,
    }

    Dictionary<CC_TAG , ICrowdControl> CrowdControls = new();
    IDamagable _damagable;
    void Awake()
    {
        _damagable = GetComponent<IDamagable>();

        CharacterController cct = GetComponent<CharacterController>();
        MaterialChanger matChanger = GetComponent<MaterialChanger>();
        EntityEffector effector = GetComponent<EntityEffector>();

        CrowdControls.Add(CC_TAG.KNOCKBACK , new CC_Knockback(cct));
        CrowdControls.Add(CC_TAG.AIRBORNE , new CC_AirBorne(cct));
        CrowdControls.Add(CC_TAG.FREEZE , new CC_Freeze(matChanger, effector));
        CrowdControls.Add(CC_TAG.KNOCKDOWN , new CC_Knockdown());
    }

    public void CrowdController_Update(float fTimeDelta)
    {
        foreach(var CC in CrowdControls)
        {
            if(CC.Value.isFlag == false) continue;

            // 종료 판정은 Tick 이전에 수행 — 에어본은 자신의 상승 Move 직후 isGrounded가 항상 false가 되어 착지 판정이 성립하지 않는다
            if(CC.Value.IsExpired() == true)
            {
                CC.Value.Restore();
                continue;
            }

            CC.Value.Tick(fTimeDelta);
        }
    }

    public bool IsApply(CC_TAG tag)
    {
        
        return CrowdControls[tag].isFlag;
    }

    public void Apply(CC_TAG tag , ICrowdControl.CCData data, Transform attacker = null)
    {
        if(_damagable._isDead == true || IsBlocked(tag) == true) return;
        bool isFirstApply = CrowdControls[tag].isFlag == false;
        CrowdControls[tag].Apply(data);

        if (isFirstApply && (tag == CC_TAG.FREEZE || tag == CC_TAG.AIRBORNE)
            && attacker != null && attacker.gameObject != gameObject
            && attacker.TryGetComponent(out CombatTextPresenter presenter))
            presenter.Show(tag == CC_TAG.FREEZE ? CombatTextUI.TextType.FREEZE
                : CombatTextUI.TextType.AIRBORNE, 0f, transform);
    }
    
    // 넘어진 동안에는 밀려나는 것만 허용하고, 빙결·에어본 중에는 넘어지지 않는다
    private bool IsBlocked(CC_TAG tag)
    {
        if(_damagable._isInvincible == true) return true;

        if(IsApply(CC_TAG.KNOCKDOWN) == true)
            return tag != CC_TAG.KNOCKBACK;

        return tag == CC_TAG.KNOCKDOWN
            && (IsApply(CC_TAG.FREEZE) == true || IsApply(CC_TAG.AIRBORNE) == true);
    }

    public void Restore(CC_TAG tag)
    {
        CrowdControls[tag].Restore();
    }

    public void RestoreAll()
    {
        foreach(var CC in CrowdControls)
        {
            CC.Value.Restore();
        }
    }

    private void OnDisable() {

        RestoreAll(); 
    }

}
