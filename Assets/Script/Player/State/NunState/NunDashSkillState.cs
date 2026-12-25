using UnityEngine;

// Nun 우클릭 스킬 — 바라보는 방향으로 돌진하며 경로상의 적을 벤다
// 판정 박스는 캐릭터를 따라 이동하므로 돌진 구간 동안 켜두면 지나온 경로 전체가 판정된다
public class NunDashSkillState : NunSkillState
{
    const float fDashTime = 0.15f;      // 상태 진입 후 전진 시작 시점(초) — 애니메이션 본 베기(0.32~0.44초)와 겹침
    const float fDashSpeed = 30f;
    const float fDashDistance = 9f;     // 기존 6m의 1.5배
    const float fDashEndTime = fDashTime + fDashDistance / fDashSpeed;   // 전진 종료 시점(초)

    // 회전 — 돌진 시작 전엔 조준 방향으로 회전, 돌진 후 마무리 동작까지 몸통·카메라 회전 고정, 애니메이션(1.88초) 끝 무렵부터 다시 회전
    // 카메라도 같이 고정해야 조준 방향이 그대로 남아 잠금이 풀릴 때 몸통이 갑자기 돌지 않는다
    const float fRotateUnlockTime = 1.4f;

    // 트레일 — 칼끝 속도 기준 본 베기(0.33~0.45초, 0.47초에 정지)를 감싸는 구간
    protected override float fTrailStartTime => 0.28f;
    protected override float fTrailEndTime => 0.48f;

    // 공격 판정 — 돌진 시작부터 종료 직후까지 (돌진 거리가 바뀌어도 경로 전체를 덮도록 돌진 시간에서 계산)
    const float fHitDuration = fDashDistance / fDashSpeed + 0.05f;
    readonly Vector3 vHitCenter = new Vector3(0f, 1f, 0.75f);
    readonly Vector3 vHitHalfExtents = new Vector3(0.75f, 0.75f, 1f);

    // 피격 대상 큰 넉백 — 넘어짐과 함께 걸려 밀려나며 쓰러진다
    const float fKnockbackPower = 25f;
    const float fKnockbackDecay = 12f;

    // 관통 이펙트 — 창끝이 로컬 +X, 꼬리가 -X로 남는 이펙트라 Y -90°로 캐릭터 정면에 맞춘다
    // 돌진 종료 시점의 실제 도착 위치 기준으로 월드에 재생해 지나온 경로 위에 꼬리가 남게 한다
    readonly Vector3 vPierceEffectPosition = new Vector3(0f, 0.8f, 1.5f); // 캐릭터 기준 로컬 위치
    readonly Vector3 vPierceEffectRotation = new Vector3(0f, -90f, 0f);   // 캐릭터 기준 로컬 회전(Euler)

    Transform _transform;
    Quaternion _qDashRotation;   // 돌진 시작 시점의 방향 — 회전이 다시 풀린 뒤에도 이펙트를 지나온 경로에 맞춘다
    IHitter _hitter;
    Stat _stat;
    EntityEffector _effector;
    Player_Input _input;
    PlayerCamera _playerCamera;
    Nun_Player _player;
    readonly SkillData _skillData;

    public NunDashSkillState(Nun_Player player) : base(player, NUN.StateType.MOUSE_SKILL)
    {
        _player = player;
        _transform = player.transform;
        _input = player._input;
        _playerCamera = player.GetComponent<PlayerCamera>();
        _hitter = player._hitter;
        _stat = player._stat;
        _effector = player._effector;
        player._skillCaster.TryGetSkillData(NetworkObjectType.NUN_MOUSE_SKILL, out _skillData);
    }

    // 마나는 진입 시 선차감 — 진입 전환(StateToSkill_Nun)에서 이미 마나·쿨타임을 확인했다
    public override void Enter()
    {
        base.Enter();
        _player._skillCaster.TryConsume(NetworkObjectType.NUN_MOUSE_SKILL);
    }

    public override void Create()
    {
        base.Create();
        StateEvents.Add((fDashTime, StartDash));
        StateEvents.Add((fRotateUnlockTime, UnlockRotation));
        StateEvents.Add((fDashEndTime, PlayPierceEffect));
    }

    // 피격·사망 등으로 중간에 빠져나가도 카메라 잠금이 남지 않게 한다
    public override void Exit()
    {
        base.Exit();
        _input.SetCameraLock(false);
    }

    void UnlockRotation()
    {
        _canRotate = true;
        _input.SetCameraLock(false);
    }

    void StartDash()
    {
        _canRotate = false;
        _input.SetCameraLock(true);
        _qDashRotation = _transform.rotation;
        _move.Dash(fDashSpeed, fDashDistance);
        _playerCamera.PlayDashEffect();
        _hitter.DoHitCheck(vHitCenter, vHitHalfExtents, fHitDuration, HitHandler);
    }

    void PlayPierceEffect()
    {
        _effector.PlayPoolEffect(PoolObjectType.NUN_PIERCE_EFFECT,
            _transform.position + _qDashRotation * vPierceEffectPosition,
            _qDashRotation * Quaternion.Euler(vPierceEffectRotation));
    }

    void HitHandler(IHitter.HitInfo hitInfo)
    {
        hitInfo.Target.Hit(new IDamagable.DamageInfo{
            Damage = _stat.GetSkillDamage(_skillData), Attacker = _stat.transform, Point = hitInfo.Point});
        _effector.PlayPoolEffect(PoolObjectType.NUN_HIT_EFFECT, hitInfo.Point);

        if(hitInfo.Collider.TryGetComponent(out CrowdController crowdController) == true)
        {
            Vector3 vKnockbackDir = Vector3.Normalize(hitInfo.Point - _stat.transform.position);
            crowdController.Apply(CrowdController.CC_TAG.KNOCKBACK, new ICrowdControl.CCData(fKnockbackPower, fKnockbackDecay, vKnockbackDir));
            crowdController.Apply(CrowdController.CC_TAG.KNOCKDOWN, default, _stat.transform);
        }
    }
}
