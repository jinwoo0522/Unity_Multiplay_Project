#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MagicaCloth2;

/// <summary>
/// Nun_Player 프리팹의 양팔(상완/전완)에 MagicaCapsuleCollider를 달고,
/// BackCloth_MagicaCloth 의 Collider List 에만 추가한다. (Skirt / Hair 는 건드리지 않음)
/// 메뉴: Tools > Nun > BackCloth 팔 콜라이더 추가
/// 여러 번 실행해도 중복으로 추가되지 않는다.
/// </summary>
public static class NunBackClothArmColliders
{
    const string PrefabPath = "Assets/Resources/Prefabs/Player/Nun_Player.prefab";
    const string ClothName = "BackCloth_MagicaCloth";

    // 본 이름, 시작 반지름, 끝 반지름, 길이 (모델 로컬 단위, 팔 본은 +Y 방향)
    struct ArmDef { public string bone; public float r0, r1, len; }
    static readonly ArmDef[] Arms =
    {
        new ArmDef { bone = "CC_Base_L_Upperarm", r0 = 0.16f, r1 = 0.13f, len = 0.82f },
        new ArmDef { bone = "CC_Base_L_Forearm",  r0 = 0.13f, r1 = 0.10f, len = 0.64f },
        new ArmDef { bone = "CC_Base_R_Upperarm", r0 = 0.16f, r1 = 0.13f, len = 0.82f },
        new ArmDef { bone = "CC_Base_R_Forearm",  r0 = 0.13f, r1 = 0.10f, len = 0.64f },
    };

    [MenuItem("Tools/Nun/BackCloth 팔 콜라이더 추가")]
    public static void Run()
    {
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var clothTf = Find(root.transform, ClothName);
            var cloth = clothTf ? clothTf.GetComponent<MagicaCloth>() : null;
            if (cloth == null) { Debug.LogError($"[NunArmColliders] {ClothName} 를 찾을 수 없음"); return; }

            var so = new SerializedObject(cloth);
            var list = so.FindProperty("serializeData.colliderCollisionConstraint.colliderList");
            var existing = new HashSet<Object>();
            for (int i = 0; i < list.arraySize; i++) existing.Add(list.GetArrayElementAtIndex(i).objectReferenceValue);

            int added = 0;
            foreach (var a in Arms)
            {
                var bone = Find(root.transform, a.bone);
                if (bone == null) { Debug.LogWarning($"[NunArmColliders] 본 없음: {a.bone}"); continue; }

                // 이미 BackCloth 리스트에 들어간 콜라이더가 이 본에 있으면 건너뜀
                bool already = false;
                foreach (var c in bone.GetComponents<MagicaCapsuleCollider>())
                    if (existing.Contains(c)) { already = true; break; }
                if (already) continue;

                var col = bone.gameObject.AddComponent<MagicaCapsuleCollider>();
                var cso = new SerializedObject(col);
                cso.FindProperty("direction").intValue = 1;            // Y
                cso.FindProperty("reverseDirection").boolValue = false;
                cso.FindProperty("alignedOnCenter").boolValue = false; // 본 위치에서 시작해 +Y로 뻗음
                cso.FindProperty("center").vector3Value = Vector3.zero;
                cso.FindProperty("size").vector3Value = new Vector3(a.r0, a.r1, a.len);
                cso.ApplyModifiedPropertiesWithoutUndo();

                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = col;
                existing.Add(col);
                added++;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"[NunArmColliders] 팔 콜라이더 {added}개 추가 → {ClothName} 리스트 총 {list.arraySize}개");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = Find(t.GetChild(i), name);
            if (r) return r;
        }
        return null;
    }
}
#endif
