using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// 사운드 설정 — enum 키와 클립을 짝짓고 믹서 그룹·재생 설정값을 한 곳에서 관리한다
[CreateAssetMenu(fileName = "SoundData", menuName = "Scriptable Objects/SoundData")]
public class SoundData : ScriptableObject
{
    [Serializable]
    public class Entry<TType> where TType : Enum
    {
        public TType Type => _type;
        public AudioClip Clip => _clip;
        public float Volume => _fVolume;

        [SerializeField] private TType _type;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _fVolume = 1f;
    }

    public AudioMixer Mixer => _mixer;
    public AudioMixerGroup BgmGroup => _bgmGroup;
    public AudioMixerGroup SfxGroup => _sfxGroup;
    public IReadOnlyList<Entry<BgmType>> BgmEntries => _bgmEntries;
    public IReadOnlyList<Entry<SfxType>> SfxEntries => _sfxEntries;
    public float BgmFadeTime => _fBgmFadeTime;
    public int SfxPoolSize => _iSfxPoolSize;
    public float SfxMinInterval => _fSfxMinInterval;

    [SerializeField] private AudioMixer _mixer;
    [SerializeField] private AudioMixerGroup _bgmGroup;
    [SerializeField] private AudioMixerGroup _sfxGroup;
    [SerializeField] private List<Entry<BgmType>> _bgmEntries = new();
    [SerializeField] private List<Entry<SfxType>> _sfxEntries = new();
    [SerializeField] private float _fBgmFadeTime = 1f;
    [SerializeField] private int _iSfxPoolSize = 16;
    // 같은 SFX가 이 간격(초) 안에 다시 요청되면 무시한다
    [SerializeField] private float _fSfxMinInterval = 0.05f;
}
