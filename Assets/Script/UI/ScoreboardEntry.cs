using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 항목 프리팹용 — Scoreboard.OnListChanged에서 SetData 호출로 값 갱신
public class ScoreboardEntry : MonoBehaviour
{
    [SerializeField] private RawImage        _face;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _levelText;
    [SerializeField] private TextMeshProUGUI _killsText;
    [SerializeField] private TextMeshProUGUI _deathsText;
    [SerializeField] private TextMeshProUGUI _roundWinsText;

    // 정렬 기준값 — SortAndRearrange에서 비교
    public int Kills { get; private set; }

    public void SetData(string playerName, int level, int kills, int deaths, int roundWins)
    {
        Kills               = kills;
        _nameText.text      = playerName;
        _levelText.text     = level.ToString();
        _killsText.text     = kills.ToString();
        _deathsText.text    = deaths.ToString();
        _roundWinsText.text = roundWins.ToString();
    }

    // 현재 플레이 중인 캐릭터 초상화에서 얼굴 영역만 표시 — 플레이어 오브젝트가 없으면 숨김
    public void SetFace(Player_Data data)
    {
        _face.enabled = data != null;
        if (data == null) return;

        _face.texture = data.Icon.texture;
        _face.uvRect  = data.FaceUV;
    }
}
