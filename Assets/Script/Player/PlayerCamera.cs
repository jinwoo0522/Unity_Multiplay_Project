using System.Collections;
using Unity.Netcode;
using UnityEngine;

// 플레이어의 머리 위 UI, 사망 완료 신호, 오너 화면의 피격 쉐이크·대쉬 연출을 담당한다.
public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private float _fHitShakeForce = 0.5f;
    [SerializeField] private float _fHitShakeDuration = 0.2f;
    [SerializeField] private float _fDashShakeForce = 0.2f;
    [SerializeField] private float _fDashEffectDuration = 0.6f;
    [SerializeField] private float _fCameraHeightOffset;   // 기본 카메라 높이에 더할 값(m) — 덩치가 큰 캐릭터용

    public float CameraHeightOffset => _fCameraHeightOffset;

    private SpectatorCamera _spectatorCamera;
    private WorldHPPresenter _worldHpPresenter;
    private Player _player;
    private Stat _stat;
    private float _fLastHp;

    public override void OnNetworkSpawn()
    {
        _worldHpPresenter = canvas.GetComponent<WorldHPPresenter>();
        _player = GetComponent<Player>();
        _worldHpPresenter.SetName(_player.DisplayName);
        _player.DisplayNameChanged += _worldHpPresenter.SetName;
        RefreshLevel();
        _player._level.Changed += RefreshLevel;

        if(DebugDummies.IsLocalControlled(NetworkObject) == false) return;

        _spectatorCamera = GameManager.Instance.cameraManager
            .Get_Cinemachine(CameraManager.CinemachineTag.PLAYER)
            .GetComponent<SpectatorCamera>();

        _spectatorCamera.BindPlayer(transform, canvas);
        canvas.gameObject.SetActive(false);

        // 0에서 시작해 스폰 직후 첫 통지·리스폰 회복은 증가로 취급돼 흔들리지 않는다
        _fLastHp = 0f;
        _stat = GetComponent<Stat>();
        _stat.StatChanged += OnStatChanged;
    }

    public override void OnNetworkDespawn()
    {
        _player.DisplayNameChanged -= _worldHpPresenter.SetName;
        _player._level.Changed -= RefreshLevel;

        if(_stat == null) return;

        _stat.StatChanged -= OnStatChanged;
        _stat = null;
    }

    private void RefreshLevel() => _worldHpPresenter.SetLevel(_player._level.Level);

    // HP 감소는 서버가 동기화한 값이라 오너가 직접 감지해 로컬 화면만 흔든다
    private void OnStatChanged(Stat.STAT_TAG tag)
    {
        if(tag != Stat.STAT_TAG.HP) return;

        float fHp = _stat.Get_Stat(Stat.STAT_TAG.HP);
        if(fHp < _fLastHp)
            GameManager.Instance.cameraManager.Shake(_fHitShakeForce, _fHitShakeDuration);

        _fLastHp = fHp;
    }

    // 서버 전용 — 대쉬 상태가 호출하면 오너 화면에만 쉐이크·대쉬 볼륨·방사형 블러를 재생한다
    // fStrength: 1이 스킬 대쉬 기준, 평타 전진처럼 약하게 줄 때 낮춘다
    public void PlayDashEffect(float fStrength = 1f)
    {
        PlayDashEffect_ClientRpc(fStrength, new ClientRpcParams
        {
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new[] { OwnerClientId },
            },
        });
    }

    [ClientRpc]
    private void PlayDashEffect_ClientRpc(float fStrength, ClientRpcParams clientRpcParams = default)
    {
        if(IsOwner == false) return;

        CameraManager cameraManager = GameManager.Instance.cameraManager;
        cameraManager.Shake(_fDashShakeForce * fStrength, _fDashEffectDuration);
        cameraManager.PulseDashScreen(_fDashEffectDuration, fStrength);
    }

    public void BeginSpectatingAfterDissolve()
    {
        StartCoroutine(SpectateAfterDissolve());
    }

    private IEnumerator SpectateAfterDissolve()
    {
        yield return new WaitForSeconds(GetComponent<Stat>()._data.fDissolveDuration);
        FinishDeath_ClientRpc();
    }

    [ClientRpc]
    private void FinishDeath_ClientRpc()
    {
        if(DebugDummies.IsLocalControlled(NetworkObject) == true)
            _spectatorCamera.StartSpectating();
        gameObject.SetActive(false);
    }
}
