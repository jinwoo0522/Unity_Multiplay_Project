using UnityEngine;
using UnityEngine.Experimental.Rendering;

[CreateAssetMenu(fileName = "GameData", menuName = "Scriptable Objects/GameData")]
public class GameData : ScriptableObject
{
    public int MaxPlayers => _iMaxPlayers;
    public int MinimumMatchPlayers => _iMinimumMatchPlayers;
    public string GameSceneName => _gameSceneName;
    public string MainMenuSceneName => _mainMenuSceneName;
    public string LoadingSceneName => _loadingSceneName;
    public string DebugSceneName => _debugSceneName;
    public PoolPrefabTable PoolPrefabTable => _poolPrefabTable;
    public GraphicsStateCollection GraphicsStates => _graphicsStates;
    public LevelExpTable LevelExpTable => _levelExpTable;

    [SerializeField] private int _iMaxPlayers = 5;
    [SerializeField] private int _iMinimumMatchPlayers = 2;
    [SerializeField] private string _gameSceneName = "Dungeon_Level_1";
    [UnityEngine.Serialization.FormerlySerializedAs("_introSceneName")]
    [SerializeField] private string _mainMenuSceneName = "MainMenu";
    [SerializeField] private string _loadingSceneName = "Loading";
    [SerializeField] private string _debugSceneName = "DebugScene";
    [SerializeField] private PoolPrefabTable _poolPrefabTable;
    [SerializeField] private LevelExpTable _levelExpTable;
    [SerializeField] private GraphicsStateCollection _graphicsStates;   // 로딩 화면에서 미리 준비할 그래픽 상태 (GraphicsStateRecorder로 기록)
}
