using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// 캐릭터 전신의 머티리얼을 일괄 교체/복구한다 (빙결 등 상태 표현용)
// 상태 판정은 서버에서 하지만 렌더링은 각 피어에서 이뤄지므로 ClientRpc로 전파한다
public class MaterialChanger : NetworkBehaviour
{
    public enum MAT_TAG
    {
        FROZEN,
        DISSOLVE,
        INVINCIBLE,
    }

    private static readonly int _iEdgeLightColorID = Shader.PropertyToID("_EdgeLightColor");

    [SerializeReference, SubclassSelector] private IStateMaterial[] _changeMats;   // 등록 순서 무관, 각자 Tag로 식별한다
    [SerializeField] private Color _enemyEdgeColor = new Color(1f, 0.08f, 0.05f);   // 적(다른 플레이어, 몬스터)의 윤곽 빛

    private readonly Dictionary<MAT_TAG, IStateMaterial> _matTable = new();
    private IStateMaterial _currentMat;
    private bool _isChanged;

    private Renderer[] _renderers;
    private Material[][] _assetMats;    // 렌더러별 프로젝트 원본 에셋
    private Material[][] _originMats;   // 상태 연출이 없을 때 입는 머티리얼 (적이면 붉은 윤곽 복제본)
    private readonly List<Material> _enemyMats = new();   // 적에게 입힌 재질 복제본
    private Renderer[] _overlayRenderers;   // 서브메시가 여러 개인 렌더러의 덧그리기용 복제본 (하나면 null)

    public override void OnNetworkSpawn()
    {
        // 몸·무기처럼 별도 메시로 구성된 파츠까지 상태 머티리얼을 적용한다
        List<Renderer> renderers = new();
        renderers.AddRange(GetComponentsInChildren<SkinnedMeshRenderer>(true));
        renderers.AddRange(GetComponentsInChildren<MeshRenderer>(true));
        _renderers = renderers.ToArray();
        _assetMats = new Material[_renderers.Length][];
        _originMats = new Material[_renderers.Length][];

        for (int i = 0; i < _renderers.Length; ++i)
        {
            _assetMats[i] = _renderers[i].sharedMaterials;
            _originMats[i] = _renderers[i].sharedMaterials;
        }

        // 팀이 없으므로 내가 조작하는 플레이어 말고는 모두 적이다 (몬스터는 호스트 소유라 따로 구분한다)
        bool isMine = TryGetComponent<Player>(out _) && DebugDummies.IsLocalControlled(NetworkObject);
        if (isMine == false)
            ApplyEnemyEdge();

        _overlayRenderers = new Renderer[_renderers.Length];
        for (int i = 0; i < _renderers.Length; ++i)
        {
            if (_originMats[i].Length > 1)
                _overlayRenderers[i] = CreateOverlayRenderer(_renderers[i]);
        }

        // 머티리얼 인스턴스는 캐릭터마다 하나씩 만든다 — 공유 에셋을 건드리지 않아야 개별 연출이 가능하다
        for (int i = 0; i < _changeMats.Length; ++i)
        {
            if (_changeMats[i] is DissolveMaterial dissolve)
                dissolve.SetDuration(GetComponent<Stat>()._data.fDissolveDuration);

            _changeMats[i].Init();
            _matTable.Add(_changeMats[i].Tag, _changeMats[i]);
        }
    }

    public override void OnNetworkDespawn()
    {
        _isChanged = false;

        // 풀에서 재사용될 때 파괴된 복제본이 남지 않게 원본 에셋으로 되돌린다
        for (int i = 0; i < _renderers.Length; ++i)
        {
            _renderers[i].sharedMaterials = _assetMats[i];
            if (_overlayRenderers[i] != null)
                Destroy(_overlayRenderers[i].gameObject);
        }

        for (int i = 0; i < _changeMats.Length; ++i)
            _changeMats[i].Release();

        foreach (Material mat in _enemyMats)
            Destroy(mat);

        _enemyMats.Clear();
        _matTable.Clear();
    }

    public void Change(MAT_TAG tag)
    {
        if(IsSpawned == false) return;

        Change_ClientRpc((int)tag);
    }

    public void Restore()
    {
        if(IsSpawned == false) return;

        Restore_ClientRpc();
    }

    // 연출 진행은 각 피어가 로컬로 굴린다 — CC의 Update는 서버에서만 돌기 때문에 여기서 대신 돌린다
    private void Update()
    {
        if(_isChanged == false) return;

        _currentMat.Tick(Time.deltaTime);
    }

    // 서버는 화면을 그리지 않으므로 직접 적용 없이 전파만 한다
    [ClientRpc]
    private void Change_ClientRpc(int iMatNumber)
    {
        _currentMat = _matTable[(MAT_TAG)iMatNumber];
        _currentMat.Enter();
        _isChanged = true;

        if (_currentMat.IsOverlay)
        {
            ApplyOverlay();
            return;
        }

        HideOverlay();
        for (int i = 0; i < _renderers.Length; ++i)
        {
            // 슬롯 수만큼 채우지 않으면 해당 파츠가 원래 재질로 남는다 (엘프 body는 2슬롯)
            // sharedMaterials로 넣어야 Unity가 렌더러마다 또 복제하지 않고 인스턴스 하나를 공유한다
            Material[] mats = new Material[_originMats[i].Length];
            for (int j = 0; j < mats.Length; ++j)
                mats[j] = _currentMat.Material;

            _renderers[i].sharedMaterials = mats;
        }
    }

    [ClientRpc]
    private void Restore_ClientRpc()
    {
        _isChanged = false;

        HideOverlay();
        for (int i = 0; i < _renderers.Length; ++i)
            _renderers[i].sharedMaterials = _originMats[i];
    }

    // 복제본을 원본 자리에 넣어, 상태 연출이 끝나고 복구될 때도 붉은 윤곽이 유지되게 한다
    private void ApplyEnemyEdge()
    {
        for (int i = 0; i < _renderers.Length; ++i)
        {
            for (int j = 0; j < _originMats[i].Length; ++j)
            {
                // 이펙트처럼 윤곽 빛이 없는 재질은 그대로 둔다
                if (_originMats[i][j].HasProperty(_iEdgeLightColorID) == false) continue;

                Material mat = new Material(_originMats[i][j]);
                mat.SetColor(_iEdgeLightColorID, _enemyEdgeColor);
                _enemyMats.Add(mat);
                _originMats[i][j] = mat;
            }

            _renderers[i].sharedMaterials = _originMats[i];
        }
    }

    // 원본 머티리얼을 유지한 채 상태 머티리얼을 한 번 더 그린다
    private void ApplyOverlay()
    {
        for (int i = 0; i < _renderers.Length; ++i)
        {
            if (_overlayRenderers[i] == null)
            {
                _renderers[i].sharedMaterials = new[] { _originMats[i][0], _currentMat.Material };
                continue;
            }

            _renderers[i].sharedMaterials = _originMats[i];

            Material[] mats = new Material[_originMats[i].Length];
            for (int j = 0; j < mats.Length; ++j)
                mats[j] = _currentMat.Material;

            _overlayRenderers[i].sharedMaterials = mats;
            _overlayRenderers[i].enabled = true;
        }
    }

    private void HideOverlay()
    {
        foreach (Renderer overlay in _overlayRenderers)
        {
            if (overlay != null)
                overlay.enabled = false;
        }
    }

    // 서브메시 수를 넘는 머티리얼 슬롯은 마지막 서브메시에만 그려지므로, 여러 개면 같은 메시를 쓰는 렌더러를 따로 둔다
    private static Renderer CreateOverlayRenderer(Renderer source)
    {
        GameObject overlayObject = new GameObject($"{source.name}_Overlay");
        overlayObject.layer = source.gameObject.layer;
        overlayObject.transform.SetParent(source.transform, false);

        Renderer overlay;
        if (source is SkinnedMeshRenderer skinned)
        {
            SkinnedMeshRenderer skinnedOverlay = overlayObject.AddComponent<SkinnedMeshRenderer>();
            skinnedOverlay.sharedMesh = skinned.sharedMesh;
            skinnedOverlay.bones = skinned.bones;
            skinnedOverlay.rootBone = skinned.rootBone;
            skinnedOverlay.localBounds = skinned.localBounds;
            overlay = skinnedOverlay;
        }
        else
        {
            overlayObject.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            overlay = overlayObject.AddComponent<MeshRenderer>();
        }

        overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        overlay.enabled = false;
        return overlay;
    }
}
