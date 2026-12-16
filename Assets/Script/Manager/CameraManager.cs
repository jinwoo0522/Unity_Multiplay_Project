using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

// 카메라 등록·조회와 로컬 전용 연출(쉐이크, FOV 펀치) — 호출한 클라이언트 화면에만 적용된다
public class CameraManager
{
    public enum CameraTag { MAIN };
    public enum CinemachineTag { PLAYER };
    private Dictionary<CameraTag , Camera> Cameras = new Dictionary<CameraTag , Camera>();
    private Dictionary<CinemachineTag , CinemachineCamera> Cinemachines = new Dictionary<CinemachineTag , CinemachineCamera>();

    private readonly MonoBehaviour _coroutineRunner;
    private readonly CinemachineImpulseDefinition _impulse = new()
    {
        ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump,
        ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform,
    };
    private Coroutine _fovPunchRoutine;
    private float _fBaseFov;

    public CameraManager(MonoBehaviour coroutineRunner)
    {
        _coroutineRunner = coroutineRunner;
    }

    public void Push_Camera(CameraTag strCameraName , Camera camera)
    {
        Cameras.Add(strCameraName , camera);
    }
    public Camera Get_Camera(CameraTag strCameraName)
    {
        Camera camera;

        if(Cameras.TryGetValue(strCameraName , out camera))
            return camera;

        Debug.Log("해당 키값을 가진 카메라가 없음");
        return null;
    }

    public void Remove_Camera(CameraTag strCameraName)
    {
        Cameras.Remove(strCameraName);
    }

    public void Push_Cinemachine(CinemachineTag strCinemachineName , CinemachineCamera camera)
    {
        Cinemachines.Add(strCinemachineName , camera);
    }
    public CinemachineCamera Get_Cinemachine(CinemachineTag strCinemachineName)
    {
        CinemachineCamera cinemachine;

        if(Cinemachines.TryGetValue(strCinemachineName , out cinemachine))
            return cinemachine;

        Debug.Log("해당 키값을 가진 카메라가 없음");
        return null;
    }

    public void Remove_Cinemachine(CinemachineTag strCameraName)
    {
        Cinemachines.Remove(strCameraName);
    }

    // 임펄스 리스너가 붙은 시네머신 카메라를 흔든다 — Uniform 타입이라 거리 감쇠 없음
    public void Shake(float fForce, float fDuration)
    {
        _impulse.ImpulseDuration = fDuration;
        _impulse.CreateEvent(Get_Camera(CameraTag.MAIN).transform.position, Random.onUnitSphere * fForce);
    }

    // 플레이어 시네머신 FOV를 순간적으로 넓혔다가 기본값으로 되돌린다
    public void PunchFov(float fAmount, float fDuration)
    {
        CinemachineCamera cinemachine = Get_Cinemachine(CinemachineTag.PLAYER);

        if(_fovPunchRoutine != null)
        {
            _coroutineRunner.StopCoroutine(_fovPunchRoutine);
            cinemachine.Lens.FieldOfView = _fBaseFov;
        }

        _fBaseFov = cinemachine.Lens.FieldOfView;
        _fovPunchRoutine = _coroutineRunner.StartCoroutine(FovPunchRoutine(cinemachine, fAmount, fDuration));
    }

    private IEnumerator FovPunchRoutine(CinemachineCamera cinemachine, float fAmount, float fDuration)
    {
        for(float fTime = 0f; fTime < fDuration; fTime += Time.deltaTime)
        {
            cinemachine.Lens.FieldOfView = _fBaseFov + fAmount * (1f - fTime / fDuration);
            yield return null;
        }

        cinemachine.Lens.FieldOfView = _fBaseFov;
        _fovPunchRoutine = null;
    }
}
