using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using System;
using Unity.Netcode.Components;
using Unity.VisualScripting;
public abstract class Player : Entity
{

    [SerializeField]
    AnimData upperAnimData;


    NetworkVariable<uint> _upperState = new(0);

    // 서버만 쓰는 표시 이름 — 오너가 스폰 시 로컬 이름을 보내면 서버가 검증 후 기록한다
    private readonly NetworkVariable<FixedString32Bytes> _displayName = new();

    public Player_Input         _input {get; protected set;}
    public StateMachine         _upperStateMachine {get; protected set;}
    public EntityAnimator       _upperAniController {get; protected set;}
    public IJumpMovement        _jump {get; protected set;}
    public IEntityRotate        _rotate {get; protected set;}   // 회전 소스가 엔티티마다 달라 생성은 파생 클래스가 담당
    public SkillCaster          _skillCaster {get; protected set;}
    public PlayerLevel          _level {get; protected set;}
    public override ENTITY.Faction Faction => ENTITY.Faction.PLAYER;

    // 이름이 아직 도착하지 않았거나 디버그 더미면 기존 표기를 쓴다
    public string DisplayName => _displayName.Value.IsEmpty
        ? DebugDummies.GetDisplayName(NetworkObject)
        : _displayName.Value.ToString();
    public event Action<string> DisplayNameChanged;

    protected override void Awake()
    {
        base.Awake();
       //인풋 컴포넌트
       _input = GetComponent<Player_Input>();
       //스킬 생성·마나·쿨타임 관리 컴포넌트
       _skillCaster = GetComponent<SkillCaster>();
       //레벨·경험치 컴포넌트
       _level = GetComponent<PlayerLevel>();
       // 점프 컴포넌트
       _jump = GetComponent<IJumpMovement>();
       // 회전 객체 생성 — 플레이어는 조준 입력을 회전 소스로 쓴다
       _rotate = new PlayerCameraRotate(transform, _input);

       // 애니메이션 컨트롤러 생성
       Animator _animator = GetComponent<Animator>();
       NetworkAnimator _netAnimator = GetComponent<NetworkAnimator>();
 
       _upperAniController = new EntityAnimator(_animator , _netAnimator , upperAnimData, _upperState);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        _upperStateMachine = new StateMachine();
        _upperAniController.Bind();

        _displayName.OnValueChanged += OnDisplayNameChanged;
        if(DebugDummies.IsLocalControlled(NetworkObject))
            SubmitName_ServerRpc(PlayerNameStorage.Name);
    }

    public override void OnNetworkDespawn()
    {
        _displayName.OnValueChanged -= OnDisplayNameChanged;
        _upperAniController.Unbind();
        base.OnNetworkDespawn();
    }

    protected override void OnNetworkPostSpawn()
    {
        base.OnNetworkPostSpawn();
        _upperAniController.Refresh();
    }

    // Update is called once per frame
    protected override void Update()
    {
        base.Update();

        ServerUpdate();
        ClinetUpdate();
        Simulate();
    }

    // 클라이언트 입력은 신뢰하지 않고 같은 규칙으로 재검증, 실패하면 기본 이름을 쓴다
    [ServerRpc]
    private void SubmitName_ServerRpc(FixedString32Bytes rawName)
    {
        string strName = PlayerNameStorage.TryNormalize(rawName.ToString(), out string strValid)
            ? strValid
            : PlayerNameStorage.Fallback(OwnerClientId);

        _displayName.Value = strName;
        GameManager.Instance.scoreManager.SetName(OwnerClientId, strName);
    }

    private void OnDisplayNameChanged(FixedString32Bytes previous, FixedString32Bytes current)
    {
        DisplayNameChanged?.Invoke(DisplayName);
    }

    void ServerUpdate()
    {
        if(IsServer == false) return;
        _upperStateMachine.State_Update(Time.deltaTime);

    }

    void ClinetUpdate()
    {
        if(IsOwner == false) return;
    }

    void Simulate()
    {
        _upperAniController.AnimUpdate(Time.deltaTime);   
    }
}
