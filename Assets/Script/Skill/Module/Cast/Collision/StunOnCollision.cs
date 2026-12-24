using UnityEngine;

// 캐스트로 감지한 대상을 지정 시간 동안 스턴시키는 반응 모듈.
// 서버 권위 — CC 판정/적용은 서버에서만 수행한다.
[System.Serializable]
public class StunOnCollision : ICollisionEventModule
{
    [SerializeField] private CollisionTiming _timing = CollisionTiming.ENTER; // 스턴 판정 시점(진입/겹침)

    private Skill _skill;

    public CollisionTiming Timing => _timing;

    // 시전 스킬 주입 (프리팹 생성 시 1회)
    public void Bind(Skill skill) => _skill = skill;

    // 충돌 대상에 스턴 적용 (서버 전용)
    public void Collision(Collider col)
    {
        if (col.TryGetComponent(out CrowdController crowdController) == false) return;

        crowdController.Apply(CrowdController.CC_TAG.STUN,
            new ICrowdControl.CCData(_skill.Data.fStunTime), _skill.Owner.transform);
    }
}
