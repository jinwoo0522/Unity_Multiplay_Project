using System.Collections;
using Unity.Netcode;
using UnityEngine;

// 플레이어의 머리 위 UI, 사망 완료 신호, 오너 화면의 피격 쉐이크를 담당한다.
public class PlayerCamera : NetworkBehaviour
{
    [SerializeField] private Canvas canvas;
    [SerializeField] private float _fHitShakeForce = 0.5f;
    [SerializeField] private float _fHitShakeDuration = 0.2f;

    private SpectatorCamera _spectatorCamera;
    private Stat _stat;
    private float _fLastHp;

    public override void OnNetworkSpawn()
    {
        WorldHPPresenter worldHpPresenter = canvas.GetComponent<WorldHPPresenter>();
        worldHpPresenter.SetName($"client : {OwnerClientId}");

        if(IsOwner == false) return;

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
        if(_stat == null) return;

        _stat.StatChanged -= OnStatChanged;
        _stat = null;
    }

    // HP 감소는 서버가 동기화한 값이라 오너가 직접 감지해 로컬 화면만 흔든다
    private void OnStatChanged(Stat.STAT_TAG tag)
    {
        if(tag != Stat.STAT_TAG.HP) return;

        float fHp = _stat.Get_Stat(Stat.STAT_TAG.HP);
        if(fHp < _fLastHp)
            GameManager.Instance.cameraManager.Shake(_fHitShakeForce, _fHitShakeDuration);

        _fLastHp = fHp;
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
        if(IsOwner == true)
            _spectatorCamera.StartSpectating();
        gameObject.SetActive(false);
    }
}
