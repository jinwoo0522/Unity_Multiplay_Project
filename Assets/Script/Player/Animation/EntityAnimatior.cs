using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class EntityAnimator
{

    public Animator _animator {get; private set;}
    public NetworkAnimator _networkAnimator {get; private set;}
    public NetworkVariable<uint> _state => animState;

    private Dictionary<uint, string> anims = new();
    
    

    NetworkVariable<uint> animState;
    
    private bool isActvieLayer;
    int iLayerNumber = 0;
    float fDuration = 0.15f;
    float fLayerWeight = 0f;
    float fWeightLerpSpeed = 1f;
    private int _iRequestFrame = -1;   // 마지막으로 재생을 요청한 프레임

    public EntityAnimator(Animator animator , NetworkAnimator networkAnimator, 
    AnimData animData, NetworkVariable<uint> State)
    {
        _animator = animator;
        _networkAnimator = networkAnimator;
        
        iLayerNumber = animData.iLayerNumber;
        fDuration = animData.fDuration;
        fWeightLerpSpeed = animData.fWeightLerpSpeed;

        animState = State;
        LinkAnim(animData);
    }

    public void Bind()
    {
        animState.OnValueChanged += HandleStateChanged;
        fLayerWeight = 0f;
        isActvieLayer = false;
    }

    public void Unbind()
    {
        animState.OnValueChanged -= HandleStateChanged;
    }

    public void Refresh()
    {
        if (ActiveLayer(animState.Value) == false) return;
        _animator.Play(anims[animState.Value], iLayerNumber, 0f);
        _iRequestFrame = Time.frameCount;
    }

    private void HandleStateChanged(uint cur, uint next)
    {
        if (ActiveLayer(next) == false) return;
        RequestCrossFade(next);
    }

    private void RequestCrossFade(uint state)
    {
        _animator.CrossFade(anims[state], fDuration, iLayerNumber);
        _iRequestFrame = Time.frameCount;
    }
    
    void LinkAnim(AnimData animData)
    {
        foreach (var entry in animData.animEntries)
        {
            if (!anims.TryAdd(entry.key, entry.clipName))
            {
                Debug.LogWarning($"중복된 key: {entry.key}");
            }
        }
    }

    bool ActiveLayer(uint state)
    {
         if(state != 0) // NONE이면 레이어를 비활성화시킴
            return isActvieLayer = true;
         else
            return isActvieLayer = false;
    }

    void LerpLayerWeight(float fTimeDelta)
    {
        int iTargetWeight = isActvieLayer ? 1 : 0;
         _animator.SetLayerWeight(iLayerNumber, fLayerWeight = Mathf.MoveTowards(fLayerWeight , iTargetWeight , fTimeDelta * fWeightLerpSpeed) );

        if(IsCurrentStateFinished() == true)
        {
            isActvieLayer = false; 
        }
    }

    // 현재 레이어의 클립이 끝까지 재생됐는지 (서버에서 Animator 시간 기준으로 판정)
    public bool IsCurrentStateFinished()
    {
        // NONE은 재생할 클립이 없고, 요청한 프레임에는 Animator가 아직 이전 상태를 가리킨다
        if (animState.Value == 0 || _iRequestFrame == Time.frameCount) return false;
        if (_animator.IsInTransition(iLayerNumber) == true) return false;

        var info = _animator.GetCurrentAnimatorStateInfo(iLayerNumber);
        if (info.IsName(anims[animState.Value]) == true)
            return info.normalizedTime >= 1f;

        // 한 프레임에 겹친 CrossFade는 무시될 수 있다 — 다시 요청하지 않으면 종료를 영원히 기다린다
        // 빙결(speed 0) 중에는 멈춘 자세를 유지한다
        if (_animator.speed > 0f)
            RequestCrossFade(animState.Value);

        return false;
    }

    public void AnimUpdate(float fTimeDelta)
    {
        LerpLayerWeight(fTimeDelta);
    }
}
