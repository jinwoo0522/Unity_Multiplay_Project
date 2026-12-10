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

        // 고블린 등 서버 소유 오브젝트의 OwnerClientId는 호스트와 같다 — 플레이어가 죽였을 때만 킬로 인정한다
        if (_damageInfo.Attacker != null && _damageInfo.Attacker.TryGetComponent(out Player killer))
            GameManager.Instance.scoreManager.RegisterKill(killer.OwnerClientId, victim.OwnerClientId);
        else
            GameManager.Instance.scoreManager.RegisterDeath(victim.OwnerClientId);
    }
}
