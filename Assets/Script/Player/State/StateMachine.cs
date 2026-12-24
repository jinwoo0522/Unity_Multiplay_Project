using System;
using System.Collections.Generic;
using UnityEngine;

public class StateMachine
{
    private Dictionary<uint , IState> States = new(); // 선택된 상태만 감지하는 상태
    private List<ITransition> AnyTransition= new(); // 항상 감지하는 상태

    private uint CurState = 0;

    private bool _isLock;   // 빙결 등으로 잠기면 상태 갱신·전환을 모두 멈춘다
    private bool _isTransitionLock;   // 사망 등 종료 상태 — 갱신은 계속하되 전환만 막는다

    // 다른 상태머신(상·하체)이 현재 상태를 조회할 때 사용
    public uint CurrentState => CurState;

    // 현재 상태·포즈를 그대로 둔 채 갱신만 정지 (외부 상태머신이 제어)
    public void Lock() => _isLock = true;
    public void Unlock() => _isLock = false;

    // 현재 상태의 갱신은 유지한 채 전환만 정지 (사망 후에도 중력 같은 처리는 계속돼야 한다)
    public void LockTransition() => _isTransitionLock = true;
    public void UnlockTransition() => _isTransitionLock = false;

    public void State_Update(float fTimeDelta)
    {
        if(_isLock == true) return;

        if(_isTransitionLock == false)
        {
            if(ChangeAnyState(fTimeDelta) == true) return;
            if(ChangeState(fTimeDelta) == true) return;
        }

        States[CurState].Update(fTimeDelta, CurState);
    }

    public void CreateState(uint tag , IState state)
    {
        if(States.TryAdd(tag , state) == false) 
            Debug.LogError("State 추가 Null 발생");

          States[tag].Create(); // 트랜지션 생성 
    }
    // 상태 생성 후 캐릭터별 전환을 외부에서 주입 (CreateState 이후 호출해야 함)
    public void AddTransition(uint tag, ITransition trans) => States[tag].AddTransition(trans);

    public void CreateAnyTransition(ITransition trans)
    {
        if(trans == null) 
            Debug.LogError("AnyTransition 추가 Null 발생");

        AnyTransition.Add(trans);
    }

    public void TransitionTo(uint next)
    {
        if(CurState == next) return;

        if(CurState != 0) States[CurState].Exit();
        CurState = next;
        States[next].Reset();
        States[next].Enter();

    }

    // 현재 상태가 from일 때만 전환 — 그사이 끼어든 다른 상태(피격 등)를 덮어쓰지 않는다
    public void TransitionFrom(uint from, uint next)
    {
        if(CurState == from) TransitionTo(next);
    }

    private bool ChangeState(float fTimeDelta)
    {
        uint nextState = States[CurState].Check_Transition(fTimeDelta, CurState);
        if(nextState != 0)
        {
            TransitionTo(nextState);
            return true;
        }
        return false;
    }
    private bool ChangeAnyState(float fTimeDelta)
    {
        uint nextState = Check_AnyTransition(fTimeDelta);
        
        if(nextState != 0)
        {
            TransitionTo(nextState);
            return true;
        }
        return false;
    }

    public uint Check_AnyTransition(float fTimedelta)
    {
        foreach(var trans in AnyTransition)
        {
            if(trans.CheckRule(fTimedelta) == false) continue; 
            if(trans.NextState == CurState) continue; // 바꿀 상태가 같은 상태이면 안 바꿈

            trans.OnTransition();

            return trans.NextState;
        }

        return 0;
    }

}
