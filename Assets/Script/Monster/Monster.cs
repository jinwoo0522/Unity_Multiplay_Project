using UnityEngine;
using UnityEngine.AI;

// 몬스터 공통 베이스 — 모든 몬스터가 쓰는 타격 판정기와 타겟 보관소를 여기서 만든다
public abstract class Monster : Entity, IPoolable
{
    public IPoolReturner Handler { get; set; }
    public IHitter _hitter {get; protected set;}
    public MonsterTargeter _targeter {get; protected set;}
    public NavMeshAgent _agent {get; protected set;}
    public EnemyData _enemyData => (EnemyData)_stat._data;
    public void Active()
    {
        gameObject.SetActive(true);
    }

    public void Release()
    {
        gameObject.SetActive(false);
    }

    public void Destroy()
    {
        UnityEngine.Object.Destroy(gameObject);
    }

    protected override void Awake()
    {
        base.Awake();

        _hitter = GetComponent<IHitter>();
        _agent = GetComponent<NavMeshAgent>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        // 타겟 보관소 — 탐색은 IDLE 상태가 주기적으로 돌린다
        _targeter = new MonsterTargeter(transform);
    }

    protected override void OnNetworkPostSpawn()
    {
        if (IsServer)
            GetComponent<MonsterMove>().ResetMovement();

        base.OnNetworkPostSpawn();
    }
}
