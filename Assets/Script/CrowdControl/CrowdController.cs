using System;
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
        STUN,
    }

    // CC가 실제로 걸리고 풀릴 때 통지 — 효과 아이콘 표시(StatusEffectList)가 구독한다
    public event Action<CC_TAG, float> Applied;
    public event Action<CC_TAG> Restored;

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
        CrowdControls.Add(CC_TAG.STUN , new CC_Stun());
    }

    public void CrowdController_Update(float fTimeDelta)
    {
        foreach(var CC in CrowdControls)
        {
            if(CC.Value.isFlag == false) continue;

            // 종료 판정은 Tick 이전에 수행 — 에어본은 자신의 상승 Move 직후 isGrounded가 항상 false가 되어 착지 판정이 성립하지 않는다
            if(CC.Value.IsExpired() == true)
            {
                Restore(CC.Key);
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

        // 넘어지면 스턴은 끝난다 — 누운 몸 위에 스턴 표시가 남지 않게
        if(tag == CC_TAG.KNOCKDOWN) Restore(CC_TAG.STUN);

        bool isFirstApply = CrowdControls[tag].isFlag == false;
        CrowdControls[tag].Apply(data);
        Applied?.Invoke(tag, CrowdControls[tag].fDuration);

        if (isFirstApply && TryGetTextType(tag, out CombatTextUI.TextType textType)
            && attacker != null && attacker.gameObject != gameObject
            && attacker.TryGetComponent(out CombatTextPresenter presenter))
            presenter.Show(textType, 0f, transform);
    }

    // 넉백은 거의 모든 타격에 붙으므로 텍스트를 띄우지 않는다
    private static bool TryGetTextType(CC_TAG tag, out CombatTextUI.TextType type)
    {
        switch (tag)
        {
            case CC_TAG.FREEZE:    type = CombatTextUI.TextType.FREEZE;    return true;
            case CC_TAG.AIRBORNE:  type = CombatTextUI.TextType.AIRBORNE;  return true;
            case CC_TAG.KNOCKDOWN: type = CombatTextUI.TextType.KNOCKDOWN; return true;
            case CC_TAG.STUN:      type = CombatTextUI.TextType.STUN;      return true;
            default:               type = default;                         return false;
        }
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
        bool isApplied = CrowdControls[tag].isFlag;
        CrowdControls[tag].Restore();

        if(isApplied == true)
            Restored?.Invoke(tag);
    }

    public void RestoreAll()
    {
        foreach(var CC in CrowdControls)
        {
            Restore(CC.Key);
        }
    }

    private void OnDisable() {

        RestoreAll(); 
    }

}
