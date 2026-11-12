using UnityEngine;

[CreateAssetMenu(fileName = "RoundData", menuName = "Scriptable Objects/RoundData")]
public class RoundData : ScriptableObject
{
    public int WinningPoints => _winningPoints;
    public int WaitingSeconds => _waitingSeconds;
    public int FullRoomStartSeconds => _fullRoomStartSeconds;
    public int PreparationSeconds => _preparationSeconds;
    public int RoundSeconds => _roundSeconds;
    public int ResultSeconds => _resultSeconds;

    [SerializeField] private int _winningPoints = 5;
    [SerializeField] private int _waitingSeconds = 60;
    [SerializeField] private int _fullRoomStartSeconds = 5;
    [SerializeField] private int _preparationSeconds = 3;
    [SerializeField] private int _roundSeconds = 180;
    [SerializeField] private int _resultSeconds = 5;
}
