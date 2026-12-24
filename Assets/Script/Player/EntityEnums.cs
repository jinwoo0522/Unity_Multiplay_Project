using System;
using UnityEngine;

namespace ENTITY
{
    [Flags]
    public enum StateType : uint
    {
        NONE,
        IDLE = 1 << 0,
        WALK = 1 << 1,
        JUMP = 1 << 2,
        ATTACK = 1 << 3 ,
        DIE = 1 << 5,
        RUN = 1 << 6,
        LAND = 1 << 7,
        AIRBORNE = 1 << 8,
        FROZEN = 1 << 9,
        // 1 << 10 ~ 1 << 16 은 캐릭터 전용 상태가 쓰므로 비워둔다
        KNOCKDOWN = 1 << 17,
        GETUP = 1 << 18,
        LAY = 1 << 19,
        STUN = 1 << 20,
    }

    public enum UpperStateType : uint
    {
        NONE,
        IDLE = 1 << 0,
        HIT = 1 << 1,
        // 하체 전신 스킬 중 상체 레이어를 꺼두는 빈 상태
        // 1 << 2 ~ 1 << 4 는 캐릭터별 공격 상태가 쓰므로 비워둔다
        EMPTY = 1 << 5
    }

    // 등록소 조회 축 — 값이 곧 리스트 인덱스이므로 0부터 연속이어야 한다
    public enum Faction : byte
    {
        PLAYER,
        MONSTER,
    }

    [Flags]
    public enum InputFlagType : ushort
    {
        NONE = 0,
        JUMP = 1 << 0,
        Q =  1 << 1,
        MOUSE_LEFT = 1 << 2,
        MOUSE_RIGHT = 1 << 3,
        SPRINT = 1 << 4,
        MOVE = 1 << 5,
    }
}

// 몬스터 전용 상태 — 상·하체 분리가 없어 ENTITY.StateType의 빈 비트를 이어서 쓴다
namespace MONSTER
{
    public enum StateType : uint
    {
        HIT = 1 << 4,
    }

    public enum GoblinEffect
    {
        HIT_EFFECT,
    }

    public enum GoblinTrail
    {
        WEAPON_TRAIL,
    }
}

namespace ELF
{
    public enum StateType : uint
    {
        MOUSE_SKILL = 1 << 10,
        Q_SKILL = 1 << 11,
    }
    public enum UpperStateType : uint
    {
        NONE = 0,
        IDLE = 1 << 0,
        HIT = 1 << 1,
        ATTACK_START = 1 << 2,
        ATTACK_MIDDLE = 1 << 3,
        ATTACK_LAST = 1 << 4,
    }

    public enum ElfEffect
    {
        QSKILL,
        MOUSE_SKILL,
        WEAPON_PARTICLE,
        HIT_EFFECT,
    }
    public enum ElfTrail
    {
        WEAPON_TRAIL,
    }

            
}

namespace GOLEM
{

    public enum StateType : uint
    {
        MOUSE_SKILL = 1 << 10,
        Q_SKILL = 1 << 11,
    }
    public enum UpperStateType : uint
    {
        NONE = 0,
        IDLE = 1 << 0,
        HIT = 1 << 1,
        ATTACK_START = 1 << 2,
        ATTACK_LAST = 1 << 3,
    }

    public enum GolemEffect
    {
        HIT_EFFECT,
        MOUSE_SKILL,
        DASH_TRAIL,
        Q_SKILL, 
    }

    public enum GolemTrail
    {
        WEAPON_TRAIL,
    }
}

namespace MAGICIAN
{
    public enum StateType : uint
    {
        MOUSE_SKILL = 1 << 10,
        // 기본공격 3단 콤보·Q스킬은 이동 불가 전신 동작이라 하체 상태머신에 둔다
        ATTACK_1    = 1 << 11,
        ATTACK_2    = 1 << 12,
        ATTACK_3    = 1 << 13,
        Q_SKILL     = 1 << 14,
    }

    public enum MagicianEffect
    {
        QSKILL,
        FIREBALL_CHARGE,
        FIREBALL_CHARGE_FAST,   // 발사가 빠른 2·3타용 2.5배속
        LIGHTNING_CHARGE,
        LIGHTNING_AURA,      // 기 모으는 동안 몸·바닥에 튀는 번개
    }
    public enum  MagicianTrail
    {
        Staff_Head,
        Left_Hand,
    }
}

namespace NUN
{
    // 기본공격은 이동 불가 전신 동작이라 하체 상태머신에 둔다 (1 << 10 부터 캐릭터 전용)
    public enum StateType : uint
    {
        ATTACK_A     = 1 << 10,
        ATTACK_A_REC = 1 << 11,
        ATTACK_B     = 1 << 12,
        ATTACK_B_REC = 1 << 13,
        ATTACK_C     = 1 << 14,
        Q_SKILL      = 1 << 15,
        MOUSE_SKILL  = 1 << 16,
    }

    public enum NunTrail
    {
        DASH_TRAIL,
        Q_TRAIL,
    }
}
