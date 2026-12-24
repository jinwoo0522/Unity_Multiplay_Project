// 네트워크 풀 대상 종류
public enum NetworkObjectType
{
    ELECTRONIC_SKILL,
    ICE_EXPLOSION,
    LIGHTNING,
    FIRE_EXPLOSION,
    FIRE_BUFF,
    ELF_MOUSE_SKILL,
    ELF_Q_SKILL,
    GOBLIN,
    NUN_Q_SKILL,
    // 풀 프리팹이 없는 즉발 스킬 — SkillCaster의 마나·쿨타임 키로만 쓴다 (풀 로드 순서와 무관하도록 항상 맨 뒤에 둔다)
    NUN_MOUSE_SKILL,
}

