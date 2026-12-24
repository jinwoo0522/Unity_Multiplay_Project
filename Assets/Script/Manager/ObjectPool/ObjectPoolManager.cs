using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// 네트워크 오브젝트와 이펙트(클라 로컬)를 각각의 enum 키로 풀링 관리하는 매니저.
// 네트워크 풀과 로컬 풀을 컨테이너부터 분리한다.
public class ObjectPoolManager
{
    // 네트워크 풀 — NGO 어댑터 보유
    private Dictionary<NetworkObjectType, NetworkPoolHandler> _networkPools = new();
    // 로컬 풀 — 순수 IPoolable 풀
    private Dictionary<PoolObjectType, PooledHandler> _effectPools = new();

    private int _iMaxSize;
    private int _iMinSize;

    public ObjectPoolManager(PoolPrefabTable table, int iMin, int iMax)
    {
        _iMinSize = iMin;
        _iMaxSize = iMax;

        Init(table);
    }

    // 로컬 풀 — 이펙트 등 IPoolable을 제네릭 타입으로 획득
    public T Get<T>(PoolObjectType type) where T : Component, IPoolable
    {
        return (T)_effectPools[type].Get();
    }

    // 네트워크 풀 — 스킬을 제네릭 타입으로 획득 (직접 Get은 NGO 스폰 우회)
    public T Get<T>(NetworkObjectType type) where T : Component, IPoolable
    {
        return (T)_networkPools[type].Get();
    }

    public T Get<T>(NetworkObjectType type, Vector3 vPosition, Quaternion qRotation) where T : Component, IPoolable
    {
        return (T)_networkPools[type].Get(vPosition, qRotation);
    }

    public void Clear()
    {
        foreach (NetworkPoolHandler pool in _networkPools.Values)
            pool.Clear();

        foreach (PooledHandler pool in _effectPools.Values)
            pool.Clear();
    }

    private void Init(PoolPrefabTable table)
    {
        // 네트워크 풀 — 테이블의 프리팹마다 NGO 어댑터 생성 및 등록
        foreach (PoolPrefabTable.Entry<NetworkObjectType> entry in table.NetworkPrefabs)
        {
            if (IsValidEntry(entry, _networkPools) == false) continue;

            NetworkPoolHandler handler = new NetworkPoolHandler(entry.Prefab, _iMinSize, _iMaxSize);
            _networkPools.Add(entry.Type, handler);

            NetworkManager.Singleton.PrefabHandler.
                AddHandler(entry.Prefab, handler);
        }

        // 로컬 풀 — 테이블의 이펙트마다 순수 풀 생성
        foreach (PoolPrefabTable.Entry<PoolObjectType> entry in table.LocalPrefabs)
        {
            if (IsValidEntry(entry, _effectPools) == false) continue;

            PooledHandler handler = new PooledHandler(entry.Prefab, _iMinSize, _iMaxSize);
            _effectPools.Add(entry.Type, handler);
        }

        // 네트워크 enum에는 프리팹 없이 마나·쿨타임 키로만 쓰는 값(NUN_MOUSE_SKILL)이 있어 누락 검사는 로컬 풀만 한다
        foreach (PoolObjectType type in Enum.GetValues(typeof(PoolObjectType)))
        {
            if (_effectPools.ContainsKey(type) == false)
                Debug.LogError($"PoolPrefabTable: {type} 항목이 없습니다.");
        }

        NetworkManager.Singleton.OnClientStarted += ClientStart;
    }

    // 테이블은 인스펙터 입력이라 시작할 때 빈 프리팹·중복 키를 검증한다
    private static bool IsValidEntry<TType, THandler>(PoolPrefabTable.Entry<TType> entry, Dictionary<TType, THandler> pools)
        where TType : Enum
    {
        if (entry.Prefab != null && pools.ContainsKey(entry.Type) == false) return true;

        Debug.LogError($"PoolPrefabTable: {entry.Type} 항목의 프리팹이 비어 있거나 중복입니다.");
        return false;
    }


    private void PreCreate(int iCount)
    {
        foreach (var networkPool in _networkPools)
            networkPool.Value.Prewarm(iCount);

        foreach (var effectpool in _effectPools)
            effectpool.Value.Prewarm(iCount);
    }

    private void OnSceneLoaded(string sceneName, LoadSceneMode mode,
                   List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        // 로딩 씬에서 미리 만들면 게임 씬으로 넘어갈 때 파괴된 오브젝트가 풀에 남는다
        if (sceneName != GameManager.Instance.GameData.GameSceneName) return;

        PreCreate(30);
    }

    private void ClientStart()
    {
        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoaded;
    }
}
