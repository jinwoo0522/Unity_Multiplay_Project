using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using System;
using Unity.Cinemachine;

public class Player_Input : NetworkBehaviour , IEntityMoveInput , IEntityInputState
{
    PlayerInput _inputAction;
    private InputCommand _input = new();
    private Camera _mainCamera;
    private bool _isControlsBlocked;
    private const float fMaxMoveInput = 1f;

    private readonly NetworkVariable<Vector3> _aimDir =
        new(Vector3.forward, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    // 숄더 카메라 시차 보정 — 화면 중앙이 가리키는 월드 지점, 발사 방향은 발사 위치에서 이 지점으로 계산한다
    private readonly NetworkVariable<Vector3> _aimPoint =
        new(Vector3.zero, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    [SerializeField] private LayerMask _aimMask;
    private const float fMaxAimDistance = 100f;

    // 스킬 구간 동안 카메라 회전 잠금 — 서버(상태머신)가 쓰고, 오너가 시네머신 입력을 끈다
    private readonly NetworkVariable<bool> _isCameraLocked =
        new(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private CinemachineInputAxisController _cameraInput;

    // 오너가 쓰는 값이라 서버가 받기 전에 검증할 수 없다 — 읽는 시점에 유한성 검사·정규화한다
    public Vector3 AimDir => SanitizeAimDir(_aimDir.Value);
    // 화면 중앙이 가리키는 월드 지점 — 오너가 쓰는 값이라 사용하는 쪽에서 거리 등을 검증한다
    public Vector3 AimPoint => _aimPoint.Value;
    public Vector2 MoveInput => IsMoveBlocked ? Vector2.zero : _input.MoveDir;
    public bool isSprint => !IsMoveBlocked && (_input.InputFlag & ENTITY.InputFlagType.SPRINT) == ENTITY.InputFlagType.SPRINT;
    public ushort inputState => IsPreparing ? (ushort)0
        : IsMoveBlocked ? (ushort)(_input.InputFlag & ~(ENTITY.InputFlagType.MOVE | ENTITY.InputFlagType.SPRINT))
        : (ushort)_input.InputFlag;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 디버그 씬의 정지 버튼 — 이동과 회전(조준 갱신)만 막고 점프·스킬·카메라 입력은 유지한다
    public bool IsDebugFrozen { get; set; }
    // 디버그 씬의 회전 고정 버튼 — 조준 갱신만 막아 이동 중에도 몸통 방향을 유지한다
    public bool IsDebugAimLocked { get; set; }
    private bool IsMoveBlocked => IsPreparing || IsDebugFrozen;
    private bool IsAimBlocked => IsMoveBlocked || IsDebugAimLocked;
#else
    private bool IsMoveBlocked => IsPreparing;
    private bool IsAimBlocked => IsMoveBlocked;
#endif

    private bool IsPreparing => RoundManager.Instance != null &&
        RoundManager.Instance.Phase == RoundManager.RoundPhase.PREPARING;

    public override void OnNetworkSpawn()
    {
        if(DebugDummies.IsLocalControlled(NetworkObject) == false) return;

        _inputAction = GetComponent<PlayerInput>();
        _mainCamera = GameManager.Instance.cameraManager.Get_Camera(CameraManager.CameraTag.MAIN);
        _cameraInput = GameManager.Instance.cameraManager
            .Get_Cinemachine(CameraManager.CinemachineTag.PLAYER)
            .GetComponent<CinemachineInputAxisController>();
        _isCameraLocked.OnValueChanged += OnCameraLockChanged;

        _inputAction.actions["Player/Move"].performed += OnMovePerformed;
        _inputAction.actions["Player/Move"].canceled += OnMoveCanceled;

        _inputAction.actions["Player/Sprint"].performed += OnSprintPerformed;
        _inputAction.actions["Player/Sprint"].canceled += OnSprintCanceled;

        _inputAction.actions["Player/Jump"].performed += OnJumpPerformed;
        _inputAction.actions["Player/Jump"].canceled += OnJumpCanceled;

        _inputAction.actions["Player/Attack"].performed += OnAttackPerformed;
        _inputAction.actions["Player/Attack"].canceled += OnAttackCanceled;

        _inputAction.actions["Player/Attack_Skill"].performed += OnAttack_SkillPerformed;
        _inputAction.actions["Player/Attack_Skill"].canceled += OnAttack_SkillCanceled;

        _inputAction.actions["Player/Q"].performed += OnQSkillPerformed;
        _inputAction.actions["Player/Q"].canceled += OnQSkillCanceled;

    }

    public override void OnNetworkDespawn()
    {
        if(_inputAction == null) return;

        // 카메라는 씬 공용이라 잠긴 채 디스폰되면 다음 플레이어도 카메라를 못 돌린다 — 풀어두고 나간다
        _isCameraLocked.OnValueChanged -= OnCameraLockChanged;
        _cameraInput.enabled = true;

        _inputAction.actions["Player/Move"].performed -= OnMovePerformed;
        _inputAction.actions["Player/Move"].canceled -= OnMoveCanceled;

        _inputAction.actions["Player/Sprint"].performed -= OnSprintPerformed;
        _inputAction.actions["Player/Sprint"].canceled -= OnSprintCanceled;

        _inputAction.actions["Player/Jump"].performed -= OnJumpPerformed;
        _inputAction.actions["Player/Jump"].canceled -= OnJumpCanceled;

        _inputAction.actions["Player/Attack"].performed -= OnAttackPerformed;
        _inputAction.actions["Player/Attack"].canceled -= OnAttackCanceled;

        _inputAction.actions["Player/Attack_Skill"].performed -= OnAttack_SkillPerformed;
        _inputAction.actions["Player/Attack_Skill"].canceled -= OnAttack_SkillCanceled;

        _inputAction.actions["Player/Q"].performed -= OnQSkillPerformed;
        _inputAction.actions["Player/Q"].canceled -= OnQSkillCanceled;

    }

    // 조준 방향은 로컬 카메라(시네머신)에만 존재 → Owner가 서버로 동기화
    private void Update()
    {
        if(DebugDummies.IsLocalControlled(NetworkObject) == false) return;

        bool isPreparing = IsPreparing;
        if (_isControlsBlocked != isPreparing)
        {
            _isControlsBlocked = isPreparing;
            _input = default;
            if (isPreparing)
                _inputAction.DeactivateInput();
            else
                _inputAction.ActivateInput();
        }

        if (IsAimBlocked) return;

        Transform camTransform = _mainCamera.transform;
        Vector3 vForward = camTransform.forward;
        _aimDir.Value = vForward;

        // 레이를 플레이어 깊이부터 쏴서 자기 콜라이더와 카메라~캐릭터 사이 물체를 무시한다
        Vector3 vOrigin = camTransform.position
            + vForward * Vector3.Dot(transform.position - camTransform.position, vForward);
        _aimPoint.Value = Physics.Raycast(vOrigin, vForward, out RaycastHit hit, fMaxAimDistance, _aimMask, QueryTriggerInteraction.Ignore)
            ? hit.point
            : vOrigin + vForward * fMaxAimDistance;
    }

    // Inpu처리는 클라에서 행하는 것이기 때문에 서버가 모름
    void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;
        _input.MoveDir = ctx.ReadValue<Vector2>();

        AddFlag(ENTITY.InputFlagType.MOVE);
        SyncInputData_ServerRpc(_input);
    }
    void OnMoveCanceled(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        _input.MoveDir = Vector2.zero;
        SubFlag(ENTITY.InputFlagType.MOVE);
        SyncInputData_ServerRpc(_input);
    }

    void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        AddFlag(ENTITY.InputFlagType.JUMP);
        SyncInputData_ServerRpc(_input);
    }
    void OnJumpCanceled(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        SubFlag(ENTITY.InputFlagType.JUMP);
        SyncInputData_ServerRpc(_input);
    }  

    void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        AddFlag(ENTITY.InputFlagType.MOUSE_LEFT);
        SyncInputData_ServerRpc(_input);
    }
    void OnAttackCanceled(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        SubFlag(ENTITY.InputFlagType.MOUSE_LEFT);
        SyncInputData_ServerRpc(_input);
    }  

    void OnAttack_SkillPerformed(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        AddFlag(ENTITY.InputFlagType.MOUSE_RIGHT);
        SyncInputData_ServerRpc(_input);
    }
    void OnAttack_SkillCanceled(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        SubFlag(ENTITY.InputFlagType.MOUSE_RIGHT);
        SyncInputData_ServerRpc(_input);
    }  

    void OnQSkillPerformed(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        AddFlag(ENTITY.InputFlagType.Q);
        SyncInputData_ServerRpc(_input);
    }
    void OnQSkillCanceled(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        SubFlag(ENTITY.InputFlagType.Q);
        SyncInputData_ServerRpc(_input);
    }

    void OnSprintPerformed(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        if(ctx.ReadValue<float>() > 0.5f)
            AddFlag(ENTITY.InputFlagType.SPRINT);

        SyncInputData_ServerRpc(_input);
    }

    void OnSprintCanceled(InputAction.CallbackContext ctx)
    {
        if(IsOwner != true) return;

        SubFlag(ENTITY.InputFlagType.SPRINT);
        SyncInputData_ServerRpc(_input);

        Debug.Log("Sprint 해제");
    }

    // 발사 위치에서 조준점으로 향하는 방향 — 조준점이 비정상이거나 조준 방향 뒤쪽이면 카메라 방향을 쓴다
    // fMinDistance: 조준점이 이보다 가까우면 조준선을 따라 밀어내 방향이 급격히 꺾이지 않게 한다
    public Vector3 GetAimDirFrom(Vector3 vOrigin, float fMinDistance = 0f)
    {
        Vector3 vAimDir = AimDir;
        Vector3 vAimPoint = _aimPoint.Value;
        bool isFinite = float.IsFinite(vAimPoint.x) && float.IsFinite(vAimPoint.y) && float.IsFinite(vAimPoint.z);
        if (isFinite == false) return vAimDir;

        float fAlong = Vector3.Dot(vAimPoint - vOrigin, vAimDir);
        if (fAlong < fMinDistance)
            vAimPoint += vAimDir * (fMinDistance - fAlong);

        Vector3 vToPoint = vAimPoint - vOrigin;
        if (vToPoint.sqrMagnitude < 0.0001f || Vector3.Dot(vToPoint, vAimDir) <= 0f) return vAimDir;

        return vToPoint.normalized;
    }

    // 서버 전용 — 상태머신이 스킬 구간에 맞춰 호출한다
    public void SetCameraLock(bool isLocked) => _isCameraLocked.Value = isLocked;

    void OnCameraLockChanged(bool wasLocked, bool isLocked) => _cameraInput.enabled = !isLocked;

    private void AddFlag(ENTITY.InputFlagType flag) =>_input.InputFlag |= flag;
    private void ToggleFlag(ENTITY.InputFlagType flag) =>_input.InputFlag ^= flag;
    private void SubFlag(ENTITY.InputFlagType flag) =>_input.InputFlag &= ~flag;
    public  void Reset() => _input.InputFlag = ENTITY.InputFlagType.NONE; 

    [ServerRpc]
    void SyncInputData_ServerRpc(InputCommand command)
    {
        if (IsPreparing)
        {
            _input = default;
            return;
        }

        _input = command;
        _input.MoveDir = SanitizeMoveDir(command.MoveDir);
    }

    // 이동량이 MoveDir × 속도라 벡터 길이가 곧 속도 배율이 된다 — 길이를 입력 장치 최대값 이하로 자른다
    private static Vector2 SanitizeMoveDir(Vector2 vMoveDir)
    {
        if (float.IsFinite(vMoveDir.x) == false || float.IsFinite(vMoveDir.y) == false)
            return Vector2.zero;

        return Vector2.ClampMagnitude(vMoveDir, fMaxMoveInput);
    }

    private Vector3 SanitizeAimDir(Vector3 vAimDir)
    {
        bool isFinite = float.IsFinite(vAimDir.x) && float.IsFinite(vAimDir.y) && float.IsFinite(vAimDir.z);
        Vector3 vNormalized = isFinite ? vAimDir.normalized : Vector3.zero;

        return vNormalized == Vector3.zero ? transform.forward : vNormalized;
    }


    // 인풋 네트워크 구조체
    public struct InputCommand : INetworkSerializable
    {
        public Vector2 MoveDir;
        public ENTITY.InputFlagType InputFlag;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref MoveDir);

            // enum은 캐스팅을 해서 직렬화 하는게 안전하다
            ushort raw = (ushort)InputFlag; 
            serializer.SerializeValue(ref raw);
            InputFlag = (ENTITY.InputFlagType)raw; 
            //다시 캐스팅 하는 이유는 SerializeValue함수가 지역 변수인 raw 값에 써버리기 때문이다.
        }
    }
}
