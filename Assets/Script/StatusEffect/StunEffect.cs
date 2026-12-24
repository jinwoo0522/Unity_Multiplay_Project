using UnityEngine;

// 스턴에 걸린 동안 머리 위 이펙트를 켠다 — 동기화된 효과 목록을 보고 각 클라이언트가 로컬로 표시한다
public class StunEffect : MonoBehaviour
{
    [SerializeField] private GameObject _effect;   // 머리 위에 배치한 Stun_loop

    private StatusEffectList _statusEffects;

    private void Awake()
    {
        _statusEffects = GetComponent<StatusEffectList>();
    }

    private void OnEnable()
    {
        _statusEffects.Changed += Refresh;
    }

    private void OnDisable()
    {
        _statusEffects.Changed -= Refresh;
        _effect.SetActive(false);
    }

    private void Refresh()
    {
        _effect.SetActive(_statusEffects.Contains(StatusEffectType.STUN));
    }
}
