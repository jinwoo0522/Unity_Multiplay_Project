using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(-100)]
public class GameManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private static GameManager instance;
    private CinemachineCamera PlayerCinemachine;
    private Camera PlayerCamera;
    [SerializeField] private GameData _gameData;
    [SerializeField] private SoundData _soundData;
    [SerializeField] private VolumeProfile _dashVolumeProfile;
    [SerializeField] private ScriptableRendererFeature _dashBlurFeature;

    public GameData GameData => _gameData;
    public SessionManager sessionManager {get; private set;}
    public SoundManager soundManager {get; private set;}
    // 게임 씬의 SoundNetwork가 스폰·디스폰될 때 등록·해제한다
    public SoundNetwork soundNetwork {get; private set;}

    public CameraManager cameraManager {get; private set;}
    public ObjectPoolManager objectPoolManager {get; private set;}
    public SkillFactory skillFactory {get; private set;}
    public ScoreManager scoreManager {get; private set;}
    public DebugManager debugManager {get; private set;}

    // 씬에 배치된 엔티티의 OnNetworkSpawn이 Start보다 먼저 돌 수 있어 필드에서 바로 생성한다
    public EntityRegistry entityRegistry {get; private set;}
    public static GameManager Instance
    {
        get
        {
            return instance;
        }
    }

    // Awake는 가장 먼저 실행되는 함수로,
    // 여기서 인스턴스에 대한 초기화를 진행해줍니다.
    private void Awake()
    {
        // 인스턴스가 비어있다면 할당해주고, 
        //해당 오브젝트를 씬 이동간 파괴하지 않게합니다.
        if (instance == null)
        {
            instance = this;
            sessionManager = new SessionManager(_gameData);
            cameraManager = new CameraManager(this, _dashVolumeProfile, _dashBlurFeature);
            soundManager = new SoundManager(_soundData, this);
            DontDestroyOnLoad(gameObject);
        }
        // 인스턴스가 이미 할당돼있다면(2개 이상이라면) 파괴합니다.
        else
        {
            Destroy(gameObject);
        }


    }

    private void Start()
    {
        if(objectPoolManager == null)
            objectPoolManager = new ObjectPoolManager(_gameData.PoolPrefabTable, 20 , 100);

        if(skillFactory == null)
            skillFactory = new SkillFactory();

        if(scoreManager == null)
            scoreManager = new ScoreManager();

        if(debugManager == null)
            debugManager = new DebugManager();

        if(entityRegistry == null)
            entityRegistry = new EntityRegistry();

        debugManager.Check();
    }

    public void RegisterSoundNetwork(SoundNetwork network)
    {
        soundNetwork = network;
    }

    public void DebugMessage<T>(string message)
    {
        Debug.Log(typeof(T).Name + ": 디버그 메세지 발생! " + message);
    }

}
