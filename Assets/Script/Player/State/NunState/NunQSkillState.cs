using UnityEngine;

// Nun Q 스킬 — 검을 휘두르는 시점에 오른손 위치에서 카메라 정면(조준 방향)으로 전기 투사체를 발사
public class NunQSkillState : NunSkillState
{
    const float fFireTime = 0.48f;   // 상태 진입 후 발사 시점(초) — 애니메이션 오른손 속도 최고점(0.47초) 직후

    // 트레일 — 칼끝 속도 기준 본 베기(0.43~0.60초, 0.63초에 정지)를 감싸는 구간
    protected override float fTrailStartTime => 0.30f;
    protected override float fTrailEndTime => 0.62f;
    protected override NUN.NunTrail TrailType => NUN.NunTrail.Q_TRAIL;

    readonly Nun_Player _player;
    readonly Transform _shootPos;

    public NunQSkillState(Nun_Player player, Transform shootPos) : base(player, NUN.StateType.Q_SKILL)
    {
        _player = player;
        _shootPos = shootPos;
    }

    public override void Create()
    {
        base.Create();
        StateEvents.Add((fFireTime, FireProjectile));
    }

    // 서버 권위 — 입력으로 동기화된 조준점을 향해 발사한다 (상하 포함)
    void FireProjectile()
    {
        Vector3 vShootPos = _shootPos.position;
        _player._skillCaster.TryCast(NetworkObjectType.NUN_Q_SKILL, vShootPos, _player._input.GetAimDirFrom(vShootPos));
    }
}
