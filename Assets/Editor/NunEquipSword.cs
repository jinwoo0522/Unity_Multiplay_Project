#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Nun_Player 프리팹의 오른손(CC_Base_R_Hand)에 Sword5_1_3 을 쥐어준다.
/// 칼 메쉬 모양으로 손잡이/칼날 방향을 판단해서, 손바닥 가운데에 손잡이를 맞추고
/// 칼날은 검지 쪽으로, 날은 손가락 방향으로 향하게 한다.
/// 메뉴: Tools > Nun > Sword5_1_3 착용 (컴파일 후 한 번 자동 실행)
/// </summary>
[InitializeOnLoad]
public static class NunEquipSword
{
    const string PrefabPath = "Assets/Resources/Prefabs/Player/Nun_Player.prefab";
    const string SwordPath = "Assets/Asset/Weapon/Art/Weapons/Stylized/Swords/_PrefabsSwords/Sword5_1_3.prefab";
    const string HandName = "CC_Base_R_Hand";
    const string AutoRunKey = "NunEquipSword_AutoRun_v1";

    static NunEquipSword() { EditorApplication.delayCall += AutoRun; }

    static void AutoRun()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (EditorPrefs.GetBool(AutoRunKey, false)) return;
        EditorPrefs.SetBool(AutoRunKey, true);
        Debug.Log("[NunEquipSword] 자동 실행 시작");
        Run();
    }

    [MenuItem("Tools/Nun/Sword5_1_3 착용")]
    public static void Run()
    {
        var swordAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
        if (swordAsset == null) { Debug.LogError("[NunEquipSword] 칼 프리팹 없음: " + SwordPath); return; }

        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var hand = Find(root.transform, HandName);
            if (hand == null) { Debug.LogError("[NunEquipSword] 오른손 본 없음"); return; }

            // 이미 있으면 지우고 다시 (위치 재계산)
            for (int i = hand.childCount - 1; i >= 0; i--)
                if (hand.GetChild(i).name == swordAsset.name) Object.DestroyImmediate(hand.GetChild(i).gameObject);

            var mid1 = Find(root.transform, "CC_Base_R_Mid1");
            var index1 = Find(root.transform, "CC_Base_R_Index1");
            var pinky1 = Find(root.transform, "CC_Base_R_Pinky1");
            var thumb2 = Find(root.transform, "CC_Base_R_Thumb2") ?? Find(root.transform, "CC_Base_R_Thumb1");
            var head = Find(root.transform, "CC_Base_Head");
            var foot = Find(root.transform, "CC_Base_R_Foot");
            if (mid1 == null || index1 == null || pinky1 == null || thumb2 == null)
            { Debug.LogError("[NunEquipSword] 손가락 본을 못 찾음"); return; }

            // ---- 손 기준 방향 (월드) ----
            Vector3 h = hand.position;
            Vector3 a = (index1.position - pinky1.position).normalized;            // 손잡이 축: 새끼 → 검지 (칼날 방향)
            Vector3 f = Vector3.ProjectOnPlane(mid1.position - h, a).normalized;    // 손가락 방향 (날 방향)
            Vector3 p = Vector3.Cross(a, f).normalized;                             // 손바닥 법선
            if (Vector3.Dot(p, thumb2.position - h) < 0) p = -p;                    // 손바닥 쪽으로
            float palmLen = (mid1.position - h).magnitude;
            Vector3 grip = h + (mid1.position - h) * 0.55f + p * palmLen * 0.35f;

            // ---- 칼 메쉬 분석 (로컬) ----
            var mf = swordAsset.GetComponentInChildren<MeshFilter>();
            var verts = mf.sharedMesh.vertices;
            var b = mf.sharedMesh.bounds;
            int ax = 0; for (int i = 1; i < 3; i++) if (b.size[i] > b.size[ax]) ax = i;
            int o1 = (ax + 1) % 3, o2 = (ax + 2) % 3;
            float lo = b.min[ax], hi = b.max[ax];
            const int NB = 30;
            var mn = new Vector3[NB]; var mx = new Vector3[NB]; var has = new bool[NB];
            foreach (var v in verts)
            {
                int k = Mathf.Clamp((int)((v[ax] - lo) / (hi - lo) * NB), 0, NB - 1);
                if (!has[k]) { mn[k] = v; mx[k] = v; has[k] = true; }
                else { mn[k] = Vector3.Min(mn[k], v); mx[k] = Vector3.Max(mx[k], v); }
            }
            float Ratio(int k) { if (!has[k]) return 0; float w1 = mx[k][o1] - mn[k][o1], w2 = mx[k][o2] - mn[k][o2]; return Mathf.Min(w1, w2) / Mathf.Max(1e-5f, Mathf.Max(w1, w2)); }
            float Width(int k) { if (!has[k]) return 0; return Mathf.Max(mx[k][o1] - mn[k][o1], mx[k][o2] - mn[k][o2]); }
            int endN = NB / 6;
            float rLo = 0, rHi = 0; for (int k = 0; k < endN; k++) { rLo += Ratio(k); rHi += Ratio(NB - 1 - k); }
            bool handleAtLow = rLo >= rHi;                          // 단면이 둥근 쪽 = 손잡이
            // 코등이: 손잡이 쪽 절반에서 가장 넓은 곳
            int guard = -1; float gw = -1;
            for (int k = 0; k < NB / 2; k++) { int kk = handleAtLow ? k : NB - 1 - k; if (Width(kk) > gw) { gw = Width(kk); guard = kk; } }
            float guardPos = lo + (hi - lo) * (guard + 0.5f) / NB;
            float handleEnd = handleAtLow ? lo : hi;
            float gripAlong = (guardPos + handleEnd) * 0.5f;
            // 칼날의 얇은 축
            float t1 = 0, t2 = 0; int cnt = 0;
            for (int k = 0; k < NB; k++)
            {
                bool blade = handleAtLow ? k > guard + 1 : k < guard - 1;
                if (!blade || !has[k]) continue;
                t1 += mx[k][o1] - mn[k][o1]; t2 += mx[k][o2] - mn[k][o2]; cnt++;
            }
            int thin = t1 < t2 ? o1 : o2;
            Vector3 L = Vector3.zero; L[ax] = handleAtLow ? 1 : -1;   // 손잡이 → 칼끝
            Vector3 T = Vector3.zero; T[thin] = 1;
            Vector3 gripLocal = b.center; gripLocal[ax] = gripAlong;

            // ---- 크기: 칼 길이를 키의 약 55%로 (너무 크거나 작을 때만) ----
            float swordLen = hi - lo;
            float height = (head != null && foot != null) ? Mathf.Abs(head.position.y - foot.position.y) * 1.08f : 0;
            float worldScale = 1f;
            if (height > 0)
            {
                float ratio = swordLen / height;
                if (ratio < 0.4f || ratio > 0.7f) worldScale = 0.55f * height / swordLen;
            }

            // ---- 배치 ----
            var sword = (GameObject)PrefabUtility.InstantiatePrefab(swordAsset, hand);
            sword.name = swordAsset.name;
            Quaternion rot = Quaternion.LookRotation(a, p) * Quaternion.Inverse(Quaternion.LookRotation(L, T));
            sword.transform.rotation = rot;
            float handScale = hand.lossyScale.x;
            sword.transform.localScale = Vector3.one * (worldScale / Mathf.Max(1e-6f, handScale));
            sword.transform.position = grip - rot * (gripLocal * worldScale);

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[NunEquipSword] Sword5_1_3 착용 완료 → {HandName}. 칼 길이 {swordLen * worldScale:F2}, 키 {height:F2}, 손잡이 {(handleAtLow ? "-" : "+")}{"XYZ"[ax]}, 날 두께축 {"XYZ"[thin]}");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++) { var r = Find(t.GetChild(i), name); if (r) return r; }
        return null;
    }
}
#endif
