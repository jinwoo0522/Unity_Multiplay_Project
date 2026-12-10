using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class DeadLine : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Entity entity = other.GetComponentInParent<Entity>();
        if (entity == null) return;
        if (entity.IsServer == false || entity.IsSpawned == false) return;
        if (entity._damagable._isDead == true) return;

        // 비전투 단계의 사망은 라운드 판정에 기록되지 않아 시체가 생존자로 남는다 — 죽이지 않고 스폰 지점으로 돌려보낸다
        if (entity is Player player && RoundManager.Instance != null && RoundManager.Instance.IsCombatActive == false)
        {
            RoundManager.Instance.ReturnToSpawn(player);
            return;
        }

        // 무적 시간과 관계없이 기존 HP 변경 경로로 사망 처리한다.
        entity._stat.Set_Stat(Stat.STAT_TAG.HP, 0f);
    }
}
