using System.Collections.Generic;
using UnityEngine;

// 발동 시 전방으로 빔을 1회 쏴 경로 위의 모든 대상에 충돌 이벤트를 실행하는 모듈 (대상은 관통, 지형에는 막힘)
// 빔 굵기는 SkillData.fRadius를 쓴다. 서버 권위 — 판정은 서버(ServerTick)에서만 수행한다.
[System.Serializable]
public class SkillBeamCast : ISkillModule
{
    [SerializeField] private float          _fRange;        // 최대 사거리
    [SerializeField] private LayerMask      _targetMask;    // 판정 대상 레이어
    [SerializeField] private LayerMask      _blockMask;     // 빔을 막는 지형 레이어
    [SerializeField] private PoolObjectType _impactEffect;  // 적중 지점마다 재생할 이펙트
    [SerializeReference, SubclassSelector] private List<ICollisionEventModule> _onHit = new List<ICollisionEventModule>();

    private Skill          _skill;
    private EntityEffector _ownerEffector;
    private Collider[]     _hitBuffer;
    private bool           _isCast;

    public void Bind(Skill skill)
    {
        _skill     = skill;
        _hitBuffer = new Collider[16];

        for (int i = 0; i < _onHit.Count; ++i)
            _onHit[i].Bind(skill);
    }

    public void Enter()
    {
        _isCast = false;
        _ownerEffector = _skill.Owner.GetComponent<EntityEffector>();
    }

    public void ServerTick(float fTimeDelta)
    {
        if (_isCast) return;
        _isCast = true;

        Cast();
    }

    private void Cast()
    {
        Vector3 vStart = _skill.transform.position;
        Vector3 vDir   = _skill.transform.forward;
        Vector3 vEnd   = vStart + vDir * _fRange;

        if (Physics.Raycast(vStart, vDir, out RaycastHit hit, _fRange, _blockMask))
        {
            vEnd = hit.point;
            _ownerEffector.PlayPoolEffect(_impactEffect, vEnd);
        }

        int iCount = Physics.OverlapCapsuleNonAlloc(vStart, vEnd, _skill.Data.fRadius, _hitBuffer, _targetMask);
        for (int i = 0; i < iCount; ++i)
        {
            Collider col = _hitBuffer[i];

            if (col.transform.root == _skill.Owner.transform) continue;   // 시전자 제외

            for (int j = 0; j < _onHit.Count; ++j)
                _onHit[j].Collision(col);

            _ownerEffector.PlayPoolEffect(_impactEffect, col.ClosestPoint(vStart));
        }
    }
}
