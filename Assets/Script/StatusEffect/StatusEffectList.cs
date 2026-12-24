using System;
using Unity.Netcode;

// 엔티티에 걸린 효과를 적용된 순서대로 동기화한다 — 표시 전용이며 효과의 실제 동작은 관여하지 않는다
// CC는 CrowdController 통지를 받아 자동으로 등록하고, 나머지 효과는 서버에서 Show/Remove를 직접 호출한다
public class StatusEffectList : NetworkBehaviour
{
    public event Action Changed;

    public int Count => _effects.Count;

    private readonly NetworkList<StatusEffectEntry> _effects = new();
    private CrowdController _crowdController;

    public StatusEffectEntry Get(int iIndex) => _effects[iIndex];

    public bool Contains(StatusEffectType type) => IndexOf(type) >= 0;

    public float GetRemainingTime(StatusEffectEntry entry)
    {
        return Math.Max(0f, (float)(entry.dEndTime - NetworkManager.ServerTime.Time));
    }

    // 이미 걸린 효과면 자리는 그대로 두고 시간만 갱신한다. fDuration을 생략하면 Remove할 때까지 유지된다
    public void Show(StatusEffectType type, float fDuration = 0f)
    {
        if (IsServer == false || IsSpawned == false) return;

        StatusEffectEntry entry = new StatusEffectEntry
        {
            type      = type,
            fDuration = fDuration,
            dEndTime  = NetworkManager.ServerTime.Time + fDuration,
        };

        int iIndex = IndexOf(type);
        if (iIndex < 0)
        {
            _effects.Add(entry);
            return;
        }

        // 유지 중인 채널링 효과를 짧은 효과가 덮어써 먼저 지우지 않게 한다
        if (_effects[iIndex].HasDuration == false && entry.HasDuration == true) return;

        _effects[iIndex] = entry;
    }

    public void Remove(StatusEffectType type)
    {
        if (IsServer == false || IsSpawned == false) return;

        int iIndex = IndexOf(type);
        if (iIndex >= 0)
            _effects.RemoveAt(iIndex);
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            // 풀에서 다시 나온 몬스터에 이전 효과가 남지 않게 한다
            _effects.Clear();
            _crowdController.Applied  += OnCrowdControlApplied;
            _crowdController.Restored += OnCrowdControlRestored;
        }

        _effects.OnListChanged += OnListChanged;
    }

    public override void OnNetworkDespawn()
    {
        _effects.OnListChanged -= OnListChanged;

        if (IsServer == false) return;
        _crowdController.Applied  -= OnCrowdControlApplied;
        _crowdController.Restored -= OnCrowdControlRestored;
    }

    protected override void OnNetworkPostSpawn()
    {
        // 늦게 참가한 클라이언트는 이미 걸려 있던 효과를 바로 표시한다
        Changed?.Invoke();
    }

    private void Awake()
    {
        _crowdController = GetComponent<CrowdController>();
    }

    private void Update()
    {
        if (IsServer == false || IsSpawned == false) return;

        for (int i = _effects.Count - 1; i >= 0; i--)
        {
            if (_effects[i].HasDuration && GetRemainingTime(_effects[i]) <= 0f)
                _effects.RemoveAt(i);
        }
    }

    private int IndexOf(StatusEffectType type)
    {
        for (int i = 0; i < _effects.Count; i++)
        {
            if (_effects[i].type == type) return i;
        }

        return -1;
    }

    private void OnListChanged(NetworkListEvent<StatusEffectEntry> changeEvent)
    {
        Changed?.Invoke();
    }

    private void OnCrowdControlApplied(CrowdController.CC_TAG tag, float fDuration)
    {
        if (TryGetEffectType(tag, out StatusEffectType type))
            Show(type, fDuration);
    }

    private void OnCrowdControlRestored(CrowdController.CC_TAG tag)
    {
        if (TryGetEffectType(tag, out StatusEffectType type))
            Remove(type);
    }

    // 넉백은 순간적으로 밀리기만 하므로 아이콘을 표시하지 않는다
    private static bool TryGetEffectType(CrowdController.CC_TAG tag, out StatusEffectType type)
    {
        switch (tag)
        {
            case CrowdController.CC_TAG.FREEZE:    type = StatusEffectType.FREEZE;    return true;
            case CrowdController.CC_TAG.AIRBORNE:  type = StatusEffectType.AIRBORNE;  return true;
            case CrowdController.CC_TAG.KNOCKDOWN: type = StatusEffectType.KNOCKDOWN; return true;
            case CrowdController.CC_TAG.STUN:      type = StatusEffectType.STUN;      return true;
            default:                               type = default;                    return false;
        }
    }
}
