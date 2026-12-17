using TMPro;
using Unity.Netcode;
using UnityEngine;

public class RoundUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _playerCountText;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private TextMeshProUGUI _announcementText;
    [SerializeField] private GameObject      _survivorBadge;       // 우측 상단 [사람 아이콘] N 배지
    [SerializeField] private TextMeshProUGUI _survivorCountText;
    [SerializeField] private TextMeshProUGUI _scoreboardRoundText; // Tab 점수판 상단 라운드·시간·남은 승수

    private void Update()
    {
        RoundManager roundManager = RoundManager.Instance;
        if (roundManager == null || !roundManager.IsSpawned) return;

        RoundManager.RoundPhase phase = roundManager.Phase;
        _playerCountText.text = phase == RoundManager.RoundPhase.WAITING
            ? $"참가자 {roundManager.PlayerCount}명"
            : string.Empty;

        bool isRoundActive = phase != RoundManager.RoundPhase.WAITING;
        _survivorBadge.SetActive(isRoundActive);
        if (isRoundActive)
            _survivorCountText.SetText("{0}", roundManager.SurvivorCount);

        // 점수판이 열려 있을 때만 갱신
        if (_scoreboardRoundText.gameObject.activeInHierarchy)
            UpdateScoreboardRound(roundManager, phase);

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

    // 전투 중에만 남은 시간 표시, 나머지 페이즈는 --:--
    private void UpdateScoreboardRound(RoundManager roundManager, RoundManager.RoundPhase phase)
    {
        string time = "--:--";
        if (phase == RoundManager.RoundPhase.PLAYING)
        {
            double dRemaining = roundManager.PhaseEndTime - NetworkManager.Singleton.ServerTime.Time;
            int iSeconds = Mathf.Max(0, Mathf.CeilToInt((float)dRemaining));
            time = $"{iSeconds / 60:00}:{iSeconds % 60:00}";
        }

        int iWinsLeft = roundManager.WinningPoints - roundManager.LeaderPoints;
        _scoreboardRoundText.text =
            $"ROUND {roundManager.RoundNumber}    {time}    {roundManager.WinningPoints}선승 · 우승까지 {iWinsLeft}승";
    }
}
