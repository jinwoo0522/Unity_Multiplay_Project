using UnityEngine;

// 로컬 플레이어 이름 저장과 이름 규칙(최대 길이·검증·기본 이름)을 한 곳에서 관리한다
// 서버도 클라이언트가 보낸 이름을 같은 규칙으로 다시 검증한다
public static class PlayerNameStorage
{
    public const int MaxLength = 8;

    private const string PrefsKey = "PlayerName";

    public static bool HasName => TryNormalize(PlayerPrefs.GetString(PrefsKey), out _);
    public static string Name => PlayerPrefs.GetString(PrefsKey);

    public static void Save(string strName)
    {
        PlayerPrefs.SetString(PrefsKey, strName);
        PlayerPrefs.Save();
    }

    // 앞뒤 공백을 제거한 뒤 1 ~ MaxLength 글자만 허용한다
    public static bool TryNormalize(string strRaw, out string strName)
    {
        strName = strRaw == null ? string.Empty : strRaw.Trim();
        return strName.Length > 0 && strName.Length <= MaxLength;
    }

    // 이름이 없거나 검증에 실패했을 때 쓰는 기본 이름
    public static string Fallback(ulong clientId) => $"client : {clientId}";
}
