using UnityEngine;

[System.Serializable]
public class DamageOnCollision : ICollisionEventModule
{
    [SerializeField] private CollisionTiming _timing = CollisionTiming.ENTER; // 캐스트 반응 시점

    private Skill _skill;

    public CollisionTiming Timing => _timing;

    // 데미지 계산에 쓸 시전 스킬 주입 (프리팹 생성 시 1회)
    public void Bind(Skill skill) => _skill = skill;

    // 충돌 대상에 데미지 (서버 전용)
    public void Collision(Collider col)
    {
        if (_skill.IsServer == false) return;                             // 데미지는 서버 권위
        if (col.TryGetComponent(out IDamagable target) == false) return;

        target.Hit(new IDamagable.DamageInfo{
            Damage = FinalDamage(), Attacker = _skill.Owner.transform, Point = col.ClosestPoint(_skill.transform.position)});
    }

    private float FinalDamage()
        => _skill.Owner.GetComponent<Stat>().GetSkillDamage(_skill.Data);
}
