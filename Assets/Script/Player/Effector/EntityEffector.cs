using System.Collections.Generic;
using Drakkar.GameUtils;
using Unity.Netcode;
using UnityEngine;

using UnityEngine.Networking;


public class EntityEffector : NetworkBehaviour , IEffector
{
    [System.Serializable]
    public struct TrailRenderers
    {
        public TrailRenderer[] trailRenderers;
        public DrakkarTrail[] drakkarTrails;    // 무기 궤적 전용 트레일 (Begin/End로 제어)
    }

    [System.Serializable]
    public struct EffectPool
    {
        public ParticleSystem effect;   // 원본 파티클
        public int poolSize;            // 풀 크기
    }

    [SerializeField]
    private EffectPool[] Effects;

    [SerializeField]
    private TrailRenderers[] Trails;

    private ParticleSystem[][] _pools;  // 이펙트 인덱스별 인스턴스 풀
    private int[] _nextIndex;           // 전부 재생 중일 때 라운드로빈 포인터

    // 엔티티에 부착된 풀 이펙트 — 디스폰 시 떼어내 엔티티와 함께 파괴되는 것을 막는다
    private readonly List<EffectView> _attachedEffects = new List<EffectView>();

    private void Awake()
    {
        BuildPools();
    }

    public override void OnNetworkDespawn()
    {
        for (int i = 0; i < _pools.Length; i++)
        {
            _nextIndex[i] = 0;
            foreach (var ps in _pools[i])
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
            }
        }

        foreach (var group in Trails)
        {
            foreach (var trail in group.trailRenderers)
            {
                trail.emitting = false;
                trail.Clear();
            }
            foreach (var trail in group.drakkarTrails)
            {
                trail.Clear();
            }
        }

        // 아직 부착 중인 것만 떼어낸다 (반납·재사용된 것은 부모가 바뀌어 있음)
        foreach (var effect in _attachedEffects)
        {
            if (effect.transform.parent == transform)
                effect.Stop();
        }
        _attachedEffects.Clear();
    }

    public void PlayEffect(int iEffectNumber, Vector3 vPos = default) => PlayEffect_ClientRpc(iEffectNumber, vPos);

    public void PlayTrail(int iTrailtNumber) => PlayTrail_ClientRpc(iTrailtNumber);

    public void StopEffect(int iEffectNumber) => StopEffect_ClientRpc(iEffectNumber);

    // 이미 나온 파티클까지 즉시 지운다 — 시전이 끊긴 기 모으기 이펙트용
    public void ClearEffect(int iEffectNumber) => ClearEffect_ClientRpc(iEffectNumber);

    // fFadeDuration > 0 이면 Drakkar 트레일이 점 추가를 멈춘 뒤 그 시간에 맞춰 사라진다
    public void StopTrail(int iTrailtNumber, float fFadeDuration = 0f) => StopTrail_ClientRpc(iTrailtNumber, fFadeDuration);

    // 풀 이펙트를 엔티티 위치에서 1회 재생 — 인스펙터 등록 없이 공용 풀을 쓰는 상태 이펙트용
    public void PlayPoolEffect(PoolObjectType type) => PlayPoolEffect_ClientRpc((int)type);

    // 풀 이펙트를 월드 위치·회전에서 1회 재생 — 엔티티에 부착하지 않는다 (피격 지점, 지나온 경로 등)
    public void PlayPoolEffect(PoolObjectType type, Vector3 vWorldPos) => PlayPoolEffect(type, vWorldPos, Quaternion.identity);
    public void PlayPoolEffect(PoolObjectType type, Vector3 vWorldPos, Quaternion qWorldRot)
        => PlayPoolEffectAt_ClientRpc((int)type, vWorldPos, qWorldRot);

    // 풀 이펙트를 엔티티 기준 로컬 위치·회전으로 재생하고 엔티티에 부착 — 같은 이펙트를 회전만 달리해 쓰는 경우
    public void PlayAttachedPoolEffect(PoolObjectType type, Vector3 vLocalPos, Quaternion qLocalRot)
        => PlayAttachedPoolEffect_ClientRpc((int)type, vLocalPos, qLocalRot);

    // 인스펙터 설정대로 이펙트별 풀을 구성
    void BuildPools()
    {
        _pools = new ParticleSystem[Effects.Length][];
        _nextIndex = new int[Effects.Length];

        for (int i = 0; i < Effects.Length; i++)
        {
            ParticleSystem src = Effects[i].effect;
            int size = Mathf.Max(1, Effects[i].poolSize);

            // 원본을 0번으로 두고, 나머지는 같은 부모 아래로 복제 (size 1이면 원본 1개 풀)
            ParticleSystem[] pool = new ParticleSystem[size];
            pool[0] = src;
            for (int n = 1; n < size; n++)
            {
                ParticleSystem copy = Instantiate(src, src.transform.parent);
                copy.transform.localPosition = src.transform.localPosition;
                copy.transform.localRotation = src.transform.localRotation;
                copy.gameObject.SetActive(false);
                pool[n] = copy;
            }
            _pools[i] = pool;
        }
    }

    // 비활성(재생 종료) 인스턴스를 우선 반환, 전부 재생 중이면 라운드로빈 재사용
    ParticleSystem GetAvailable(int iEffectNumber)
    {
        ParticleSystem[] pool = _pools[iEffectNumber];

        for (int n = 0; n < pool.Length; n++)
        {
            if (!pool[n].gameObject.activeSelf)
                return pool[n];
        }

        int idx = _nextIndex[iEffectNumber];
        _nextIndex[iEffectNumber] = (idx + 1) % pool.Length;
        return pool[idx];
    }

    

    [ClientRpc]
    void PlayEffect_ClientRpc(int iEffectNumber, Vector3 vPos = default)
    {
        ParticleSystem ps = GetAvailable(iEffectNumber);

        if(vPos != Vector3.zero)
            ps.transform.position = vPos;

        ps.gameObject.SetActive(true);
        ps.Clear();
        ps.Play();
    }
    [ClientRpc]
    void PlayPoolEffect_ClientRpc(int iType)
    {
        EffectView effect = GameManager.Instance.objectPoolManager.Get<EffectView>((PoolObjectType)iType);
        effect.Play(transform.position, Quaternion.identity);
    }

    [ClientRpc]
    void PlayPoolEffectAt_ClientRpc(int iType, Vector3 vWorldPos, Quaternion qWorldRot)
    {
        EffectView effect = GameManager.Instance.objectPoolManager.Get<EffectView>((PoolObjectType)iType);
        effect.Play(vWorldPos, qWorldRot);
    }

    [ClientRpc]
    void PlayAttachedPoolEffect_ClientRpc(int iType, Vector3 vLocalPos, Quaternion qLocalRot)
    {
        EffectView effect = GameManager.Instance.objectPoolManager.Get<EffectView>((PoolObjectType)iType);
        effect.Play(transform.TransformPoint(vLocalPos), transform.rotation * qLocalRot);
        effect.Attach(transform);

        _attachedEffects.RemoveAll(e => e.transform.parent != transform);   // 이미 반납된 것 정리
        _attachedEffects.Add(effect);
    }

    [ClientRpc]
    void PlayTrail_ClientRpc(int iTrailtNumber)
    {
        foreach(var trail in Trails[iTrailtNumber].trailRenderers)
        {
            trail.emitting = true;
        }
        foreach(var trail in Trails[iTrailtNumber].drakkarTrails)
        {
            trail.Begin();
        }
    }
    [ClientRpc]
    void StopEffect_ClientRpc(int iEffectNumber) // 파티클 이펙트에 StopAction -> Disable 필수
    {
        foreach(var ps in _pools[iEffectNumber])
        {
            ps.Stop();
        }
    }
    [ClientRpc]
    void ClearEffect_ClientRpc(int iEffectNumber)
    {
        foreach(var ps in _pools[iEffectNumber])
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
    [ClientRpc]
    void StopTrail_ClientRpc(int iTrailtNumber, float fFadeDuration)
    {
        foreach(var trail in Trails[iTrailtNumber].trailRenderers)
        {
            trail.emitting = false;
        }
        foreach(var trail in Trails[iTrailtNumber].drakkarTrails)
        {
            trail.End(fFadeDuration);
        }
    }

}
