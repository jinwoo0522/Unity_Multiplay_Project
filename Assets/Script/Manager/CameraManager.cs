using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 카메라 등록·조회와 로컬 전용 연출(쉐이크, FOV 펀치, 대쉬 볼륨·방사형 블러) — 호출한 클라이언트 화면에만 적용된다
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

    // 씬 글로벌 볼륨보다 우선해야 대쉬 중 효과가 덮어써진다
    private const float fDashVolumePriority = 100f;
    private readonly Volume _dashVolume;
    private Coroutine _dashScreenRoutine;

    // 방사형 블러 피처는 대쉬 중에만 켜서 평소 풀스크린 패스 비용을 없앤다
    private const float fDashScreenRiseRatio = 0.15f;   // 전체 연출 시간 중 최대 세기까지 차오르는 구간 비율
    private static readonly int iDashBlurIntensityId = Shader.PropertyToID("_DashBlurIntensity");
    private readonly ScriptableRendererFeature _dashBlurFeature;

    public CameraManager(MonoBehaviour coroutineRunner, VolumeProfile dashVolumeProfile, ScriptableRendererFeature dashBlurFeature)
    {
        _coroutineRunner = coroutineRunner;
        _dashVolume = CreateDashVolume(coroutineRunner.transform, dashVolumeProfile);
        _dashBlurFeature = dashBlurFeature;
        _dashBlurFeature.SetActive(false);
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

    // 대쉬 볼륨·방사형 블러를 fStrength까지 빠르게 켰다가 fDuration 동안 서서히 끈다
    public void PulseDashScreen(float fDuration, float fStrength)
    {
        if(_dashScreenRoutine != null)
            _coroutineRunner.StopCoroutine(_dashScreenRoutine);

        _dashScreenRoutine = _coroutineRunner.StartCoroutine(DashScreenRoutine(fDuration, fStrength));
    }

    private IEnumerator DashScreenRoutine(float fDuration, float fStrength)
    {
        _dashBlurFeature.SetActive(true);

        // 짧게 차오른 뒤 제곱 곡선으로 빠져서 켜지고 꺼지는 순간이 툭 끊기지 않게 한다
        for(float fTime = 0f; fTime < fDuration; fTime += Time.deltaTime)
        {
            float fT = fTime / fDuration;
            float fFadeOut = 1f - Mathf.InverseLerp(fDashScreenRiseRatio, 1f, fT);
            SetDashScreenWeight(fStrength * (fT < fDashScreenRiseRatio ? fT / fDashScreenRiseRatio : fFadeOut * fFadeOut));
            yield return null;
        }

        SetDashScreenWeight(0f);
        _dashBlurFeature.SetActive(false);
        _dashScreenRoutine = null;
    }

    private void SetDashScreenWeight(float fWeight)
    {
        _dashVolume.weight = fWeight;
        Shader.SetGlobalFloat(iDashBlurIntensityId, fWeight);
    }

    // GameManager(DontDestroyOnLoad) 자식으로 두어 씬마다 배치하지 않아도 되게 한다
    private static Volume CreateDashVolume(Transform parent, VolumeProfile profile)
    {
        GameObject volumeObject = new GameObject("DashVolume");
        volumeObject.transform.SetParent(parent, false);

        Volume volume = volumeObject.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = fDashVolumePriority;
        volume.sharedProfile = profile;
        volume.weight = 0f;
        return volume;
    }
}
