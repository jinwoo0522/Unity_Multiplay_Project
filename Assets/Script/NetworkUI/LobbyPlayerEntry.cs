using TMPro;
using UnityEngine;

// 대기방 참가자 목록의 한 줄
public class LobbyPlayerEntry : MonoBehaviour
{
    [SerializeField] private TMP_Text _nameText;

    public void SetName(string strName)
    {
        _nameText.text = strName;
    }
}
