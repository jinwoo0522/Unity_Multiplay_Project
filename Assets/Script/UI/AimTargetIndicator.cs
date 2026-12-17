using Unity.Cinemachine;
using UnityEngine;

// 화면 중앙 레이가 공격 가능한 대상(IDamagable)에 닿으면 조준 링을 띄우고 회전시킨다 — 로컬 화면 표시 전용
public class AimTargetIndicator : MonoBehaviour
{
    [SerializeField] private RectTransform _ring;
    [SerializeField] private LayerMask _targetMask;
    [SerializeField] private float _fMaxDistance = 100f;
    [SerializeField] private float _fRotateSpeed = 90f;   // 초당 회전 각도
    [SerializeField] private float _fHoldDuration = 1f; // 대상에서 벗어난 뒤 링을 유지하는 시간

    private Camera _mainCamera;
    private CinemachineCamera _playerCamera;
    private float _fHideTime;

    private void Start()
    {
        _mainCamera = GameManager.Instance.cameraManager.Get_Camera(CameraManager.CameraTag.MAIN);
        _playerCamera = GameManager.Instance.cameraManager.Get_Cinemachine(CameraManager.CinemachineTag.PLAYER);
        _ring.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (IsAimingAtDamagable())
            _fHideTime = Time.time + _fHoldDuration;

        bool isVisible = Time.time < _fHideTime;
        if (_ring.gameObject.activeSelf != isVisible)
            _ring.gameObject.SetActive(isVisible);

        if (isVisible)
            _ring.Rotate(0f, 0f, -_fRotateSpeed * Time.deltaTime);
    }

    // Player_Input 조준 레이와 같은 기준 — 추적 대상 깊이부터 쏴서 자기 캐릭터와 카메라~캐릭터 사이 물체를 무시한다
    private bool IsAimingAtDamagable()
    {
        Transform camTransform = _mainCamera.transform;
        Vector3 vForward = camTransform.forward;
        Transform trackingTarget = _playerCamera.Target.TrackingTarget;   // 스폰 전·자유시점에는 비어 있다
        float fDepth = trackingTarget == null ? 0f : Vector3.Dot(trackingTarget.position - camTransform.position, vForward);
        Vector3 vOrigin = camTransform.position + vForward * fDepth;

        if (Physics.Raycast(vOrigin, vForward, out RaycastHit hit, _fMaxDistance, _targetMask, QueryTriggerInteraction.Ignore) == false)
            return false;

        return hit.collider.TryGetComponent(out IDamagable damagable) && damagable._isDead == false;
    }
}
