using System;
using System.Collections.Generic;
using UnityEngine;

// 효과 종류별 아이콘과 좋은 효과·나쁜 효과 색
[CreateAssetMenu(fileName = "StatusEffectIconTable", menuName = "Scriptable Objects/StatusEffectIconTable")]
public class StatusEffectIconTable : ScriptableObject
{
    [Serializable]
    private struct Entry
    {
        public StatusEffectType Type => _type;
        public Sprite Icon => _icon;
        public bool IsBuff => _isBuff;

        [SerializeField] private StatusEffectType _type;
        [SerializeField] private Sprite _icon;
        [SerializeField] private bool _isBuff;
    }

    [SerializeField] private Color _buffColor = Color.white;
    [SerializeField] private Color _debuffColor = Color.white;
    [SerializeField] private List<Entry> _entries = new();

    public Sprite GetIcon(StatusEffectType type) => Find(type).Icon;

    public Color GetColor(StatusEffectType type) => Find(type).IsBuff ? _buffColor : _debuffColor;

    private Entry Find(StatusEffectType type) => _entries.Find(entry => entry.Type == type);
}
