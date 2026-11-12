using TMPro;
using Unity.Netcode;
using UnityEngine;

public class RoundUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _playerCountText;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private TextMeshProUGUI _announcementText;

    private void Update()
    {
        RoundManager roundManager = RoundManager.Instance;
        if (roundManager == null || !roundManager.IsSpawned) return;

        RoundManager.RoundPhase phase = roundManager.Phase;
        _playerCountText.text = phase == RoundManager.RoundPhase.WAITING
            ? $"참가자 {roundManager.PlayerCount}명"
            : string.Empty;

        if (phase == RoundManager.RoundPhase.WAITING || phase == RoundManager.RoundPhase.PLAYING ||
            phase == RoundManager.RoundPhase.PREPARING)
        {
            double dRemaining = roundManager.PhaseEndTime - NetworkManager.Singleton.ServerTime.Time;
            int iSeconds = Mathf.Max(0, Mathf.CeilToInt((float)dRemaining));

            if (phase == RoundManager.RoundPhase.PREPARING)
            {
                _timerText.text = string.Empty;
                _announcementText.text = Mathf.Max(1, iSeconds).ToString();
                return;
            }

            _timerText.text = phase == RoundManager.RoundPhase.WAITING
                ? $"라운드 시작까지 {iSeconds}초"
                : $"남은 시간 {iSeconds}초";
            _announcementText.text = string.Empty;
        }
        else
        {
            _timerText.text = string.Empty;
            _announcementText.text = roundManager.Announcement;
        }
    }
}
