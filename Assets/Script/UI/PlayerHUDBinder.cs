using Unity.Netcode;
using UnityEngine;

public class PlayerHUDBinder : NetworkBehaviour
{
    private Stat _stat;
    private Player _player;
    private PlayerHUD _hud;
    private float _fPrevHp;

    private void Awake()
    {
        _stat = GetComponent<Stat>();
        _player = GetComponent<Player>();
    }

    public void Bind(PlayerHUD hud)
    {
        Unbind();

        _hud = hud;
        _fPrevHp = _stat.Get_Stat(Stat.STAT_TAG.HP);
        _stat.StatChanged += OnStatChanged;
        _player.DisplayNameChanged += _hud.SetName;
        _player._level.Changed += RefreshExp;

        _hud.SetName(_player.DisplayName);
        Player_Data data = (Player_Data)_stat._data;
        _hud.SetIcon(data.Icon, data.IdleFrames, data.IdleFrameRate);
        _hud.SetHitFrames(data.HitFrames, data.HitFrameRate);
        RefreshHp();
        RefreshMana();
        RefreshExp();
    }

    public void Unbind()
    {
        if (_hud == null) return;

        _stat.StatChanged -= OnStatChanged;
        _player.DisplayNameChanged -= _hud.SetName;
        _player._level.Changed -= RefreshExp;
        _hud = null;
    }

    public override void OnNetworkDespawn()
    {
        Unbind();
    }

    private void OnStatChanged(Stat.STAT_TAG tag)
    {
        if (tag == Stat.STAT_TAG.HP || tag == Stat.STAT_TAG.MAX_HP)
            RefreshHp();

        if (tag == Stat.STAT_TAG.MP || tag == Stat.STAT_TAG.MAX_MP)
            RefreshMana();
    }

    private void RefreshHp()
    {
        float fHp = _stat.Get_Stat(Stat.STAT_TAG.HP);
        if (fHp < _fPrevHp)
            _hud.PlayHit();
        _fPrevHp = fHp;

        _hud.SetHp(fHp, _stat.Get_Stat(Stat.STAT_TAG.MAX_HP));
    }

    private void RefreshExp()
    {
        _hud.SetExp(_player._level.Level, _player._level.Exp, _player._level.RequiredExp);
    }

    private void RefreshMana()
    {
        _hud.SetMana(
            _stat.Get_Stat(Stat.STAT_TAG.MP),
            _stat.Get_Stat(Stat.STAT_TAG.MAX_MP));
    }
}
