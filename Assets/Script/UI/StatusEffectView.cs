using System.Collections.Generic;
using UnityEngine;

// 걸린 효과를 적용된 순서대로 가로로 나열한다 — HUD와 머리 위 HP바가 함께 쓴다
public class StatusEffectView : MonoBehaviour
{
    [SerializeField] private StatusEffectIconTable _iconTable;
    [SerializeField] private StatusEffectIcon      _iconPrefab;
    [SerializeField] private StatusEffectList      _source;   // 머리 위 HP바는 프리팹에서 연결, HUD는 비워두고 Bind로 연결

    private readonly List<StatusEffectIcon> _icons = new();

    public void Bind(StatusEffectList source)
    {
        Unbind();
        _source = source;
        _source.Changed += Refresh;
        Refresh();
    }

    public void Unbind()
    {
        // 플레이어가 먼저 파괴된 뒤에도 남은 아이콘을 지워야 하므로 Unity의 파괴 판정을 쓰지 않는다
        if (_source is null) return;

        _source.Changed -= Refresh;
        _source = null;
        HideFrom(0);
    }

    private void OnEnable()
    {
        if (_source == null) return;

        _source.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (_source != null)
            _source.Changed -= Refresh;
    }

    private void Update()
    {
        if (_source == null || _source.IsSpawned == false) return;

        for (int i = 0; i < _source.Count; i++)
            UpdateElapsed(i);
    }

    private void Refresh()
    {
        for (int i = 0; i < _source.Count; i++)
        {
            if (i == _icons.Count)
                _icons.Add(Instantiate(_iconPrefab, transform));

            StatusEffectType type = _source.Get(i).type;
            _icons[i].SetData(_iconTable.GetIcon(type), _iconTable.GetColor(type));
            _icons[i].gameObject.SetActive(true);
            UpdateElapsed(i);
        }

        HideFrom(_source.Count);
    }

    // 끝나는 시점이 정해지지 않은 효과는 덮개 없이 아이콘만 유지한다
    private void UpdateElapsed(int iIndex)
    {
        StatusEffectEntry entry = _source.Get(iIndex);
        _icons[iIndex].SetElapsedRatio(entry.HasDuration
            ? 1f - _source.GetRemainingTime(entry) / entry.fDuration
            : 0f);
    }

    private void HideFrom(int iStart)
    {
        for (int i = iStart; i < _icons.Count; i++)
            _icons[i].gameObject.SetActive(false);
    }
}
