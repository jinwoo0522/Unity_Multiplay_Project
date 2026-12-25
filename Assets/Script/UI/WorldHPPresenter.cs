using UnityEngine;

public class WorldHPPresenter : MonoBehaviour
{
    [SerializeField] private WorldHPView _view;
    [SerializeField] private Stat _stat;
    [SerializeField] private Entity_Data _data;

    private void Awake()
    {
        _stat.StatChanged += HPStatEvent;
    }

    private void Start()
    {
        if (_data != null)
            SetName(_data.strName);

    }

    public void SetName(string strName)
    {
        _view.SetName(strName);
    }

    public void SetLevel(int iLevel)
    {
        _view.SetLevel(iLevel);
    }

    private void HPStatEvent(Stat.STAT_TAG tag)
    {
        if (tag == Stat.STAT_TAG.HP || tag == Stat.STAT_TAG.MAX_HP)
        {
            _view.SetHp(_stat.Get_Stat(Stat.STAT_TAG.HP), _stat.Get_Stat(Stat.STAT_TAG.MAX_HP));
        }
    }

    private void OnDestroy()
    {
        _stat.StatChanged -= HPStatEvent;
    }

}
