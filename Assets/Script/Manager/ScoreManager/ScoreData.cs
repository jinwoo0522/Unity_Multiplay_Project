// 서버 전용 점수 집계 데이터 — ScoreManager의 Dictionary 값으로 사용
public class ScoreData
{
    public ulong  clientId;
    public string name;
    public int    kills;
    public int    deaths;
    public int    roundWins;
    public int    level = 1;   // 라운드가 바뀌어도 유지되는 성장 진행도 (PlayerLevel이 갱신)
    public int    exp;
}
