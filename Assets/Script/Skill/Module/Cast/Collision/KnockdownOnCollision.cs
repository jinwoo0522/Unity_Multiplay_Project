using UnityEngine;

// 캐스트로 감지한 대상을 넘어뜨리는 반응 모듈.
// 지속시간은 모든 캐릭터 공통이라 CC_Knockdown이 소유하므로 데이터는 넘기지 않는다.
// 서버 권위 — CC 판정/적용은 서버에서만 수행한다.
[System.Serializable]
public class KnockdownOnCollision : ICollisionEventModule
{
    [SerializeField] private CollisionTiming _timing = CollisionTiming.ENTER; // 넘어짐 판정 시점(진입/겹침)

    private Skill _skill;

    public CollisionTiming Timing => _timing;

    // 시전 스킬 주입 (프리팹 생성 시 1회)
    public void Bind(Skill skill) => _skill = skill;

    // 충돌 대상에 넘어짐 적용 (서버 전용)
    public void Collision(Collider col)
    {
        if (col.TryGetComponent(out CrowdController crowdController) == false) return;

        crowdController.Apply(CrowdController.CC_TAG.KNOCKDOWN, default, _skill.Owner.transform);
    }
}
