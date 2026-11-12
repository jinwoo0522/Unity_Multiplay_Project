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

        // 무적 시간과 관계없이 기존 HP 변경 경로로 사망 처리한다.
        entity._stat.Set_Stat(Stat.STAT_TAG.HP, 0f);
    }
}
