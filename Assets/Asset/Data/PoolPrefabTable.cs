using System;
using System.Collections.Generic;
using UnityEngine;

// 풀 대상 프리팹 목록 — enum 키와 프리팹을 직접 짝지어 로드 순서가 enum 값을 결정하지 않게 한다
[CreateAssetMenu(fileName = "PoolPrefabTable", menuName = "Scriptable Objects/PoolPrefabTable")]
public class PoolPrefabTable : ScriptableObject
{
    [Serializable]
    public struct Entry<TType> where TType : Enum
    {
        public TType Type => _type;
        public GameObject Prefab => _prefab;

        [SerializeField] private TType _type;
        [SerializeField] private GameObject _prefab;
    }

    public IReadOnlyList<Entry<NetworkObjectType>> NetworkPrefabs => _networkPrefabs;
    public IReadOnlyList<Entry<PoolObjectType>> LocalPrefabs => _localPrefabs;

    [SerializeField] private List<Entry<NetworkObjectType>> _networkPrefabs = new();
    [SerializeField] private List<Entry<PoolObjectType>> _localPrefabs = new();
}
