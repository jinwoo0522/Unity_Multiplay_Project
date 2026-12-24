using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 상단 나침반 — 360도를 펼친 눈금 이미지를 카메라 방향에 맞춰 옆으로 흘린다 (월드 +Z가 북쪽)
public class Compass : MonoBehaviour
{
    private const float fFullAngle = 360f;

    [SerializeField] private RawImage _tape;             // 가로 전체가 360도, 왼쪽 끝이 북쪽인 반복 텍스처
    [SerializeField] private TMP_Text _headingText;
    [SerializeField] private float _fVisibleAngle = 120f;   // 한 번에 보이는 각도 범위

    private Transform _camera;
    private int _iHeading = -1;

    private void Start()
    {
        _camera = GameManager.Instance.cameraManager.Get_Camera(CameraManager.CameraTag.MAIN).transform;
    }

    // 시네머신이 LateUpdate에서 카메라를 옮기지만 한 프레임 차이는 눈에 띄지 않는다
    private void LateUpdate()
    {
        float fYaw = _camera.eulerAngles.y;
        float fWidth = _fVisibleAngle / fFullAngle;
        _tape.uvRect = new Rect(fYaw / fFullAngle - fWidth * 0.5f, 0f, fWidth, 1f);

        int iHeading = Mathf.RoundToInt(fYaw) % (int)fFullAngle;
        if (iHeading == _iHeading) return;

        _iHeading = iHeading;
        _headingText.SetText("{0}", iHeading);
    }
}
