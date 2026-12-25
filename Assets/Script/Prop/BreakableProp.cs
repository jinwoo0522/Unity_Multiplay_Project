using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

// 공격에 맞으면 미리 쪼개둔 조각으로 부서지는 소품 (항아리·상자).
// 파괴 판정은 서버가 하고, 조각 물리와 연기는 동기화 없이 각 클라이언트가 로컬로 재생한다.
public class BreakableProp : NetworkBehaviour, IDamagable
{
    public bool _isHit {get; set;}
    public bool _isDead {get; set;}
    public bool _isInvincible {get; set;}
    public IDamagable.DamageInfo _damageInfo {get; private set;}

    private const float STACK_CHECK_HEIGHT = 0.15f;
    private const float MIN_HIT_HEIGHT = 0.9f;   // 근접 평타 판정의 아래 끝(0.75m)보다 높아야 맞는다
    private const float FRAGMENT_VIEW_DISTANCE = 20f;

    [Header("조각")]
    [SerializeField] private GameObject _fragmentRoot;      // 평소에는 꺼두는 조각들의 부모
    [SerializeField] private Rigidbody[] _fragments;

    [Header("튀는 세기")]
    [SerializeField] private float _fBurstSpeed = 3f;       // 중심에서 사방으로 퍼지는 속도
    [SerializeField] private float _fPushSpeed = 1.5f;      // 맞은 반대쪽으로 밀리는 속도
    [SerializeField] private float _fUpSpeed = 2.5f;
    [SerializeField] private float _fSpinSpeed = 12f;

    [Header("사라짐")]
    [SerializeField] private float _fFragmentLifetime = 3f;
    [SerializeField] private float _fShrinkDuration = 0.4f;

    // 나중에 들어온 클라이언트도 깨진 상태를 알 수 있게 상태는 변수로 동기화한다
    private readonly NetworkVariable<bool> _isBroken = new NetworkVariable<bool>();
    private Renderer _renderer;
    private Collider[] _colliders;
    private Pose[] _fragmentPoses;       // 복구할 때 되돌릴 조각들의 처음 자리
    private NavMeshObstacle _obstacle;   // 고블린이 돌아가게 하고, 부서지면 길을 연다

    public override void OnNetworkSpawn()
    {
        _isBroken.OnValueChanged += HandleBrokenChanged;

        if (_isBroken.Value == true)
            SetIntact(false);
    }

    public override void OnNetworkDespawn()
    {
        _isBroken.OnValueChanged -= HandleBrokenChanged;
    }

    public void Hit(IDamagable.DamageInfo damageInfo)
    {
        if (IsServer == false || _isDead == true || _isInvincible == true) return;

        _damageInfo = damageInfo;
        _isBroken.Value = true;
        PlayBreak_ClientRpc(damageInfo.Point);
        if (damageInfo.Attacker.TryGetComponent(out Player player))
            player._level.GainExp(GameManager.Instance.GameData.LevelExpTable.PropBreakExp, _renderer.bounds.center);
        BreakStackedProps(damageInfo);
    }

    // 서버 전용 — 라운드가 새로 시작될 때 부서진 소품을 원래대로 되돌린다
    public void Restore()
    {
        _isBroken.Value = false;
    }

    private void Awake()
    {
        _renderer = GetComponent<Renderer>();
        AddHitTrigger();
        _colliders = GetComponents<Collider>();
        _obstacle = GetComponent<NavMeshObstacle>();

        _fragmentPoses = new Pose[_fragments.Length];
        for (int i = 0; i < _fragments.Length; i++)
            _fragments[i].transform.GetLocalPositionAndRotation(out _fragmentPoses[i].position, out _fragmentPoses[i].rotation);
    }

    // 낮은 소품도 근접 공격에 맞게 피격 판정만 위로 늘린다. 트리거라서 이동은 막지 않는다
    private void AddHitTrigger()
    {
        Bounds bounds = _renderer.localBounds;
        float fHeight = MIN_HIT_HEIGHT / transform.lossyScale.y;
        if (bounds.max.y >= fHeight) return;

        BoxCollider trigger = gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(bounds.center.x, fHeight * 0.5f, bounds.center.z);
        trigger.size = new Vector3(bounds.size.x, fHeight, bounds.size.z);
    }

    // 위에 얹힌 소품이 공중에 뜨지 않게 같이 부순다
    private void BreakStackedProps(IDamagable.DamageInfo damageInfo)
    {
        Bounds bounds = _renderer.bounds;
        Vector3 vTop = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
        Vector3 vHalfExtents = new Vector3(bounds.extents.x, STACK_CHECK_HEIGHT, bounds.extents.z);
        damageInfo.Point = bounds.center;

        foreach (Collider col in Physics.OverlapBox(vTop, vHalfExtents, Quaternion.identity, 1 << gameObject.layer))
        {
            // 옆에 붙어 있는 소품은 바닥 높이(피벗)가 낮으므로 걸러진다
            if (col.transform.position.y > bounds.center.y && col.TryGetComponent(out BreakableProp prop))
                prop.Hit(damageInfo);
        }
    }

    private void HandleBrokenChanged(bool isPrevious, bool isCurrent)
    {
        if (isCurrent == false)
            ResetFragments();

        SetIntact(isCurrent == false);
    }

    private void SetIntact(bool isIntact)
    {
        _isDead = isIntact == false;
        _renderer.enabled = isIntact;
        _obstacle.enabled = isIntact;

        foreach (Collider col in _colliders)
            col.enabled = isIntact;
    }

    // 다음에 다시 부서질 수 있게 날아가고 줄어든 조각을 처음 상태로 되돌린다
    private void ResetFragments()
    {
        StopAllCoroutines();
        _fragmentRoot.SetActive(false);

        for (int i = 0; i < _fragments.Length; i++)
        {
            Rigidbody fragment = _fragments[i];
            fragment.transform.SetLocalPositionAndRotation(_fragmentPoses[i].position, _fragmentPoses[i].rotation);
            fragment.transform.localScale = Vector3.one;
            fragment.isKinematic = false;
            fragment.GetComponent<Collider>().enabled = true;
        }
    }

    [ClientRpc]
    private void PlayBreak_ClientRpc(Vector3 vHitPoint)
    {
        Vector3 vCenter = _renderer.bounds.center;
        EffectView smoke = GameManager.Instance.objectPoolManager.Get<EffectView>(PoolObjectType.PROP_BREAK_SMOKE_EFFECT);
        smoke.Play(vCenter, Quaternion.identity);

        // 멀리서 깨진 소품은 연기만 보여준다
        if (Vector3.Distance(Camera.main.transform.position, vCenter) > FRAGMENT_VIEW_DISTANCE) return;

        _fragmentRoot.SetActive(true);
        Vector3 vPush = Vector3.ProjectOnPlane(vCenter - vHitPoint, Vector3.up).normalized * _fPushSpeed;

        foreach (Rigidbody fragment in _fragments)
        {
            Vector3 vBurst = (fragment.position - vCenter).normalized * (_fBurstSpeed * Random.Range(0.7f, 1.3f));
            Vector3 vUp = Vector3.up * (_fUpSpeed * Random.Range(0.5f, 1f));

            fragment.linearVelocity = vBurst + vPush + vUp;
            fragment.angularVelocity = Random.insideUnitSphere * _fSpinSpeed;
        }

        StartCoroutine(RemoveFragments());
    }

    // 조각이 한순간에 사라지지 않게 줄이면서 치운다
    private IEnumerator RemoveFragments()
    {
        yield return new WaitForSeconds(_fFragmentLifetime);

        // 줄어드는 동안 충돌체가 매 프레임 갱신되지 않게 물리를 끈다
        foreach (Rigidbody fragment in _fragments)
        {
            fragment.isKinematic = true;
            fragment.GetComponent<Collider>().enabled = false;
        }

        for (float fElapsed = 0f; fElapsed < _fShrinkDuration; fElapsed += Time.deltaTime)
        {
            Vector3 vScale = Vector3.one * (1f - fElapsed / _fShrinkDuration);
            foreach (Rigidbody fragment in _fragments)
                fragment.transform.localScale = vScale;

            yield return null;
        }

        _fragmentRoot.SetActive(false);
    }
}
