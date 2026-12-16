using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Audio;

// BGM·SFX를 각각의 믹서 그룹으로 보내 로컬에서 재생하는 매니저.
// 판정은 서버가 하고, 사운드는 클라가 이펙트 RPC를 받은 지점에서만 호출한다.
public class SoundManager
{
    private const string MASTER_VOLUME_PARAM = "MasterVolume";
    private const string BGM_VOLUME_PARAM = "BGMVolume";
    private const string SFX_VOLUME_PARAM = "SFXVolume";
    private const float MIN_LINEAR_VOLUME = 0.0001f;
    private const float DECIBEL_PER_LOG = 20f;
    private const float SPATIAL_BLEND_2D = 0f;
    private const float SPATIAL_BLEND_3D = 1f;
    private const int BGM_SOURCE_COUNT = 2;
    private const int HIGHEST_PRIORITY = 0;

    private readonly SoundData _soundData;
    private readonly MonoBehaviour _coroutineHost;
    private readonly Dictionary<BgmType, SoundData.Entry<BgmType>> _bgmEntries = new();
    // 같은 키에 여러 클립을 등록하면 재생할 때마다 무작위로 고른다
    private readonly Dictionary<SfxType, List<SoundData.Entry<SfxType>>> _sfxEntries = new();
    private readonly Dictionary<SfxType, float> _lastSfxPlayTimes = new();
    private readonly AudioSource[] _bgmSources = new AudioSource[BGM_SOURCE_COUNT];
    private readonly AudioSource[] _sfxSources;

    private int _iActiveBgmIndex;
    private int _iNextSfxIndex;
    private Coroutine _bgmFadeCoroutine;

    public SoundManager(SoundData soundData, MonoBehaviour coroutineHost)
    {
        _soundData = soundData;
        _coroutineHost = coroutineHost;
        _sfxSources = new AudioSource[soundData.SfxPoolSize];

        CacheEntries(soundData.BgmEntries, _bgmEntries);
        CacheSfxEntries(soundData.SfxEntries);

        // 호스트 자식으로 두어 DontDestroyOnLoad를 함께 적용받는다
        Transform root = new GameObject("SoundRoot").transform;
        root.SetParent(coroutineHost.transform);

        for (int i = 0; i < _bgmSources.Length; i++)
        {
            _bgmSources[i] = CreateSource(root, $"BGM_{i}", soundData.BgmGroup);
            _bgmSources[i].loop = true;
            _bgmSources[i].priority = HIGHEST_PRIORITY;
        }

        for (int i = 0; i < _sfxSources.Length; i++)
            _sfxSources[i] = CreateSource(root, $"SFX_{i}", soundData.SfxGroup);
    }

    // 재생 중인 BGM과 크로스페이드한다
    public void PlayBgm(BgmType type)
    {
        if (IsAudioDisabled()) return;

        SoundData.Entry<BgmType> entry = _bgmEntries[type];
        AudioSource current = _bgmSources[_iActiveBgmIndex];
        if (current.isPlaying && current.clip == entry.Clip) return;

        _iActiveBgmIndex = (_iActiveBgmIndex + 1) % BGM_SOURCE_COUNT;
        AudioSource next = _bgmSources[_iActiveBgmIndex];
        next.clip = entry.Clip;
        next.volume = 0f;
        next.Play();

        StartBgmFade(next, entry.Volume, current);
    }

    public void StopBgm()
    {
        StartBgmFade(null, 0f, _bgmSources[_iActiveBgmIndex]);
    }

    public void PlaySfx2D(SfxType type)
    {
        PlaySfx(type, Vector3.zero, SPATIAL_BLEND_2D);
    }

    public void PlaySfx3D(SfxType type, Vector3 vPosition)
    {
        PlaySfx(type, vPosition, SPATIAL_BLEND_3D);
    }

    // fVolume: 0~1 선형값 → 믹서 dB로 변환
    public void SetVolume(SoundChannel channel, float fVolume)
    {
        float fDecibel = Mathf.Log10(Mathf.Max(fVolume, MIN_LINEAR_VOLUME)) * DECIBEL_PER_LOG;
        _soundData.Mixer.SetFloat(GetVolumeParam(channel), fDecibel);
    }

    private void PlaySfx(SfxType type, Vector3 vPosition, float fSpatialBlend)
    {
        if (IsAudioDisabled()) return;

        // 같은 SFX가 짧은 간격으로 몰리면(다중 피격 등) 겹쳐 재생하지 않는다
        float fNow = Time.unscaledTime;
        if (_lastSfxPlayTimes.TryGetValue(type, out float fLastTime) && fNow - fLastTime < _soundData.SfxMinInterval) return;
        _lastSfxPlayTimes[type] = fNow;

        List<SoundData.Entry<SfxType>> variants = _sfxEntries[type];
        SoundData.Entry<SfxType> entry = variants[UnityEngine.Random.Range(0, variants.Count)];

        // 풀이 다 차면 가장 오래 전에 쓴 소스를 덮어쓴다
        AudioSource source = _sfxSources[_iNextSfxIndex];
        _iNextSfxIndex = (_iNextSfxIndex + 1) % _sfxSources.Length;

        source.transform.position = vPosition;
        source.spatialBlend = fSpatialBlend;
        source.clip = entry.Clip;
        source.volume = entry.Volume;
        source.Play();
    }

    private void StartBgmFade(AudioSource fadeIn, float fTargetVolume, AudioSource fadeOut)
    {
        if (_bgmFadeCoroutine != null)
            _coroutineHost.StopCoroutine(_bgmFadeCoroutine);

        _bgmFadeCoroutine = _coroutineHost.StartCoroutine(FadeBgm(fadeIn, fTargetVolume, fadeOut));
    }

    // 일시정지(timeScale 0) 중에도 페이드가 진행되도록 unscaled 시간을 쓴다
    private IEnumerator FadeBgm(AudioSource fadeIn, float fTargetVolume, AudioSource fadeOut)
    {
        float fFadeTime = _soundData.BgmFadeTime;
        float fFadeOutStart = fadeOut.volume;
        float fElapsed = 0f;

        while (fElapsed < fFadeTime)
        {
            fElapsed += Time.unscaledDeltaTime;
            float fT = fElapsed / fFadeTime;

            if (fadeIn != null)
                fadeIn.volume = Mathf.Lerp(0f, fTargetVolume, fT);
            fadeOut.volume = Mathf.Lerp(fFadeOutStart, 0f, fT);
            yield return null;
        }

        if (fadeIn != null)
            fadeIn.volume = fTargetVolume;
        fadeOut.Stop();
        _bgmFadeCoroutine = null;
    }

    // 전용 서버는 오디오를 낼 필요가 없다
    private static bool IsAudioDisabled()
    {
        NetworkManager network = NetworkManager.Singleton;
        return network != null && network.IsServer && network.IsClient == false;
    }

    private static string GetVolumeParam(SoundChannel channel)
    {
        switch (channel)
        {
            case SoundChannel.BGM: return BGM_VOLUME_PARAM;
            case SoundChannel.SFX: return SFX_VOLUME_PARAM;
            default: return MASTER_VOLUME_PARAM;
        }
    }

    private static AudioSource CreateSource(Transform root, string name, AudioMixerGroup group)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(root);

        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.outputAudioMixerGroup = group;
        return source;
    }

    private void CacheSfxEntries(IReadOnlyList<SoundData.Entry<SfxType>> entries)
    {
        foreach (SoundData.Entry<SfxType> entry in entries)
        {
            if (entry.Clip == null)
            {
                Debug.LogError($"SoundData: {entry.Type} 항목의 클립이 비어 있습니다.");
                continue;
            }

            if (_sfxEntries.TryGetValue(entry.Type, out List<SoundData.Entry<SfxType>> variants) == false)
            {
                variants = new List<SoundData.Entry<SfxType>>();
                _sfxEntries.Add(entry.Type, variants);
            }
            variants.Add(entry);
        }
    }

    // 테이블은 인스펙터 입력이라 시작할 때 빈 클립·중복 키를 검증한다
    private static void CacheEntries<TType>(IReadOnlyList<SoundData.Entry<TType>> entries, Dictionary<TType, SoundData.Entry<TType>> cache)
        where TType : Enum
    {
        foreach (SoundData.Entry<TType> entry in entries)
        {
            if (entry.Clip == null || cache.ContainsKey(entry.Type))
            {
                Debug.LogError($"SoundData: {entry.Type} 항목의 클립이 비어 있거나 중복입니다.");
                continue;
            }
            cache.Add(entry.Type, entry);
        }
    }
}
