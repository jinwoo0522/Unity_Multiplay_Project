// 디버그 씬 전용 치트 플래그 — DebugSceneController가 토글하고 Stat.TakeDamage가 읽는다
// RoundManager가 없는 씬(디버그 씬)에서만 적용되므로 실제 게임 라운드에는 영향이 없다
public static class DebugCheats
{
    // 무적이면 피격 반응·데미지 텍스트는 그대로 나오고 HP만 줄지 않는다
    public static bool IsPlayerInvincible  = true;    // 기존 동작(디버그 씬에선 플레이어 피해 무시)과 맞춰 기본 ON
    public static bool IsMonsterInvincible = false;

    public static void Reset()
    {
        IsPlayerInvincible  = true;
        IsMonsterInvincible = false;
    }
}
