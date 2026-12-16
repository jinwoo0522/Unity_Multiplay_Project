using Unity.Netcode;
using UnityEngine;

// 서버에서 요청한 사운드를 모든 클라에 전파하는 컴포넌트 — 게임 씬에 배치해 세션과 함께 스폰된다
public class SoundNetwork : NetworkBehaviour
{
    public override void OnNetworkSpawn()
    {
        GameManager.Instance.RegisterSoundNetwork(this);
    }

    public override void OnNetworkDespawn()
    {
        GameManager.Instance.RegisterSoundNetwork(null);
    }

    public void PlaySfx3D(SfxType type, Vector3 vPosition) => PlaySfx3D_ClientRpc(type, vPosition);

    [ClientRpc]
    private void PlaySfx3D_ClientRpc(SfxType type, Vector3 vPosition)
    {
        GameManager.Instance.soundManager.PlaySfx3D(type, vPosition);
    }
}
