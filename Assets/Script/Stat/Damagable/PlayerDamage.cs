using Unity.Netcode;
using UnityEngine;

// 플레이어 피격 반응 — 상체만 경직되고 하체는 계속 움직인다
public class PlayerDamage : EntityDamage
{
    protected override void OnHit(IDamagable.DamageInfo damageInfo)
    {
    }

    protected override void OnDeath()
    {
        NetworkObject victim = GetComponent<NetworkObject>();
        if (NetworkManager.Singleton.IsServer == false) return;

        RoundManager.Instance.NotifyDeath(victim.OwnerClientId);
        if(_damageInfo.Attacker == null) return;

        NetworkObject killer = _damageInfo.Attacker.GetComponent<NetworkObject>();
        if (killer == null) return;

        GameManager.Instance.scoreManager.RegisterKill(killer.OwnerClientId, victim.OwnerClientId);
    }
}
