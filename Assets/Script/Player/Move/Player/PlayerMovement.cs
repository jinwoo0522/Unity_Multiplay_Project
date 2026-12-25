using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour ,IJumpMovement, IEntityMovement
{   
    [SerializeField] private float _fPlayerSeparationSpeed = 4f;

    [SerializeField]
    private Player_Data playerData;
    private CharacterController               _cct;
    private Animator                          _animator;
    private Stat                              _stat;
    private CrowdController                   _crowdController;
    private IDamagable                        _damagable;
    private Coroutine                         _dashRoutine;
    private Vector3                           _vCharacterPushDirection;


    private float                   verticalVelocity = 0f;
    public bool isGrounded => _cct.isGrounded;

    public override void OnNetworkSpawn()
    {
        // 이 객체들은 서버에서도 갱신 되어야 하기 때문에 실행해야함
        _cct         = GetComponent<CharacterController>();
        _animator    = GetComponent<Animator>();
        _stat       = GetComponent<Stat>();
        _crowdController = GetComponent<CrowdController>();
        _damagable  = GetComponent<IDamagable>();

        if(IsOwner == false)
            return;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    public void Move(Vector2 MoveDir , bool isSprint)
    {
        // 스킬 중 또는 빙결 중에는 수평 입력 이동 차단 — 중력·넉백은 유지
        Vector3 vMoveDir = Vector3.zero;
        
        vMoveDir = transform.right * MoveDir.x + transform.forward * MoveDir.y;

        float fSpeed = _stat.Get_Stat(isSprint ? Stat.STAT_TAG.RUN_SPEED : Stat.STAT_TAG.WALK_SPEED);
        // 넉백 적용 (수평)

        _cct.Move(vMoveDir * Time.deltaTime * fSpeed);
    
    }

    public void Gravity()
    {
        if (_animator.applyRootMotion)
            return;

        ApplyGravity(_cct.isGrounded);
    }

    private void ApplyGravity(bool isGrounded)
    {
        if (isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // 바닥 감지를 위한 최소 하강값
        else if (!isGrounded)
            verticalVelocity += playerData.fGravity * Time.deltaTime;

        Vector3 vGravity= Vector3.zero;

        vGravity.y = verticalVelocity;
        PushAwayFromCharacter();
        _cct.Move(vGravity * Time.deltaTime);
    }

    public void Jumping()
    {
        if (_cct.isGrounded)
            verticalVelocity = Mathf.Sqrt(playerData.fJumpAmount * -2f * playerData.fGravity);
    }

    public void Teleport(Vector3 vPosition)
    {
        if (!IsServer)
            return;

        _cct.enabled = false;
        verticalVelocity = 0f;
        _vCharacterPushDirection = Vector3.zero;
        GetComponent<NetworkTransform>().Teleport(vPosition, transform.rotation, transform.localScale);
        _cct.enabled = true;
    }

    // 앞방향으로 순간 전진 — fDashSpeed 속도로 fDashDistance 거리만큼 이동
    public void Dash(float fDashSpeed, float fDashDistance)
    {
        if (_dashRoutine != null)
            StopCoroutine(_dashRoutine);

        _dashRoutine = StartCoroutine(DashRoutine(fDashSpeed, fDashDistance));
    }

    // 빙결·에어본·넘어짐·스턴·사망은 상태머신과 별개로 걸리므로 대시가 직접 확인해 멈춘다
    private bool IsDashBlocked => _damagable._isDead
        || _crowdController.IsApply(CrowdController.CC_TAG.FREEZE)
        || _crowdController.IsApply(CrowdController.CC_TAG.AIRBORNE)
        || _crowdController.IsApply(CrowdController.CC_TAG.KNOCKDOWN)
        || _crowdController.IsApply(CrowdController.CC_TAG.STUN);

    private IEnumerator DashRoutine(float fDashSpeed, float fDashDistance)
    {
        float fMoved = 0f;

        while (fMoved < fDashDistance && IsDashBlocked == false)
        {
            float fStep = fDashSpeed * Time.deltaTime;
            // 이번 프레임 이동량이 남은 거리를 넘지 않도록 보정
            fStep = Mathf.Min(fStep, fDashDistance - fMoved);

            _cct.Move(transform.forward * fStep);
            fMoved += fStep;

            yield return null;
        }

        _dashRoutine = null;
    }

    private void OnAnimatorMove()
    {
        if (!IsServer || !_animator.applyRootMotion)
            return;

        bool isGrounded = _cct.isGrounded;
        _cct.transform.rotation *= _animator.deltaRotation;
        _cct.Move(_animator.deltaPosition);
        ApplyGravity(isGrounded);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!IsServer || hit.collider is not CharacterController otherCharacter ||
            otherCharacter.GetComponent<Entity>() == null)
            return;

        Vector3 vAway = transform.position - otherCharacter.transform.position;
        vAway.y = 0f;
        if (vAway.sqrMagnitude <= Mathf.Epsilon)
        {
            vAway = hit.normal;
            vAway.y = 0f;
        }

        _vCharacterPushDirection = vAway.sqrMagnitude > Mathf.Epsilon
            ? vAway.normalized
            : transform.forward;
    }

    private void PushAwayFromCharacter()
    {
        if (_vCharacterPushDirection == Vector3.zero)
            return;

        Vector3 vPush = _vCharacterPushDirection;
        _vCharacterPushDirection = Vector3.zero;
        _cct.Move(vPush * _fPlayerSeparationSpeed * Time.deltaTime);
    }
}
