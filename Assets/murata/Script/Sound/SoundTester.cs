using SymphonyFramework.SonorityModule;
using UnityEngine;

// 音の土台を試すためのスクリプト。本番では使わない。
// 音のファイルがまだなくても試せるように、ピーという仮の音をその場で作って鳴らす。
// 使い方：空のオブジェクトに付けてプレイ。右上の︙から鳴らし、Inspector のスライダーで音量を変える。
public class SoundTester : MonoBehaviour
{
    [Header("音量（プレイ中に動かすとすぐ変わる）")]
    [SerializeField, Range(0f, 1f)] private float _masterVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float _bgmVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float _seVolume = 1f;

    // 仮の音の高さ（Hz）
    private const float BgmToneFrequency = 220f;
    private const float SeToneFrequency = 880f;
    private const int SampleRate = 44100;

    private AudioClip _bgmTone;
    private AudioClip _seTone;

    // 最後に反映した音量（変わったときだけ書き込むため）
    private float _appliedMaster = -1f;
    private float _appliedBgm = -1f;
    private float _appliedSe = -1f;

    private void Awake()
    {
        _bgmTone = CreateTone("TestBgmTone", BgmToneFrequency, 2f, 0.15f);
        _seTone = CreateTone("TestSeTone", SeToneFrequency, 0.15f, 0.3f);
    }

    /// <summary>
    /// Inspector のスライダーが動いたら、その音量を AudioMixer に反映する。
    /// </summary>
    private void Update()
    {
        if (_masterVolume != _appliedMaster) { LumenSound.SetVolume(VolumeGroup.Master, _masterVolume); _appliedMaster = _masterVolume; }
        if (_bgmVolume != _appliedBgm) { LumenSound.SetVolume(VolumeGroup.BGM, _bgmVolume); _appliedBgm = _bgmVolume; }
        if (_seVolume != _appliedSe) { LumenSound.SetVolume(VolumeGroup.SE, _seVolume); _appliedSe = _seVolume; }
    }

    private void OnDestroy()
    {
        if (_bgmTone != null) Destroy(_bgmTone);
        if (_seTone != null) Destroy(_seTone);
    }

    /// <summary>
    /// BGM のグループで、仮の低い音をループで流す。
    /// </summary>
    [ContextMenu("テスト：仮の BGM を流す")]
    private void TestPlayBgmTone()
    {
        if (!Sonority.TryGetSource(nameof(VolumeGroup.BGM), out AudioSource source))
        {
            Debug.LogWarning("BGM の AudioSource が取れません。AudioConfig に AudioMixer と BGM のグループが入っているか確かめてください");
            return;
        }
        source.clip = _bgmTone;
        source.loop = true;
        source.Play();
    }

    /// <summary>
    /// BGM を止める。
    /// </summary>
    [ContextMenu("テスト：BGM を止める")]
    private void TestStopBgm()
    {
        LumenSound.StopBgm();
    }

    /// <summary>
    /// SE のグループで、仮の高い音を 1 回鳴らす。
    /// </summary>
    [ContextMenu("テスト：仮の効果音を鳴らす")]
    private void TestPlaySeTone()
    {
        if (!Sonority.TryGetSource(nameof(VolumeGroup.SE), out AudioSource source))
        {
            Debug.LogWarning("SE の AudioSource が取れません。AudioConfig に AudioMixer と SE のグループが入っているか確かめてください");
            return;
        }
        source.PlayOneShot(_seTone);
    }

    /// <summary>
    /// SoundLibrary に入れた本物のショットの音を鳴らす（音を入れたあとに試す）。
    /// </summary>
    [ContextMenu("テスト：SoundLibrary のショットの音を鳴らす")]
    private void TestPlayShot()
    {
        LumenSound.PlaySe(SeType.Shot);
    }

    /// <summary>
    /// 指定した高さのピーという音を作る。始めと終わりは小さくして、プツッと鳴らないようにする。
    /// </summary>
    private static AudioClip CreateTone(string clipName, float frequency, float seconds, float loudness)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * seconds);
        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, SampleRate, false);

        float[] samples = new float[sampleCount];
        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / SampleRate;
            float fade = Mathf.Clamp01(Mathf.Min(time, seconds - time) * 40f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * time) * loudness * fade;
        }

        clip.SetData(samples, 0);
        return clip;
    }
}
