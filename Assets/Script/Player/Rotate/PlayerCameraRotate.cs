using UnityEngine;

// 조준 방향(입력이 소유)을 소비해 몸통 yaw만 회전 — 상하(pitch)는 몸통에 반영하지 않는다
// 컴포넌트가 아닌 순수 C# 객체 — 상태머신이 서버에서만 돌므로 서버 권위는 호출 시점이 보장한다
public class PlayerCameraRotate : IEntityRotate
{
    private Transform _transform;
    private Player_Input _input;

    // 조준점이 이보다 가까우면(벽 앞·바닥 조준) 몸통이 옆으로 크게 틀어지지 않도록 조준선을 따라 밀어낸다
    private const float fMinAimDistance = 3f;

    public PlayerCameraRotate(Transform transform, Player_Input input)
    {
        _transform = transform;
        _input = input;
    }

    // 숄더 오프셋 때문에 카메라 방향과 평행하게 돌면 몸통 정면이 조준선과 어긋난다
    // → 몸통 위치에서 조준점을 바라보는 방향의 수평 성분으로 회전 (수직 조준 시 기존 회전 유지)
    public void Rotate()
    {
        Vector3 vFlat = _input.GetAimDirFrom(_transform.position, fMinAimDistance);
        vFlat.y = 0f;

        if(vFlat.sqrMagnitude < 0.0001f) return;

        _transform.rotation = Quaternion.LookRotation(vFlat);
    }
}
