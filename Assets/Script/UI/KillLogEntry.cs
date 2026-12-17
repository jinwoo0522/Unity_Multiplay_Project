using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 킬로그 한 줄을 담당하는 뷰 컴포넌트 — KillFeed 풀에서 재사용됨
// [킬러 얼굴] 킬러 [킬 아이콘] 피해자 [피해자 얼굴]
public class KillLogEntry : MonoBehaviour
{
    [SerializeField] private RawImage        _killerFace;
    [SerializeField] private TextMeshProUGUI _killerText;
    [SerializeField] private TextMeshProUGUI _victimText;
    [SerializeField] private RawImage        _victimFace;

    public void SetData(string killer, Player_Data killerData, string victim, Player_Data victimData)
    {
        _killerText.text = killer;
        _victimText.text = victim;
        SetFace(_killerFace, killerData);
        SetFace(_victimFace, victimData);
    }

    // 상반신 초상화에서 캐릭터별 얼굴 영역만 잘라 표시
    private void SetFace(RawImage face, Player_Data data)
    {
        face.enabled = data != null;
        if (data == null) return;

        face.texture = data.Icon.texture;
        face.uvRect  = data.FaceUV;
    }
}
