using SymphonyFramework.SonorityModule;
using UnityEngine;

// どのスクリプトからも同じやり方で BGM と効果音を鳴らす入口。
// 使い方：
//   LumenSound.PlaySe(SeType.Shot);              // 効果音を鳴らす
//   LumenSound.PlayBgm(BgmType.Stage);           // BGM をフェードしながら切り替える（同じ曲なら何もしない）
//   LumenSound.SetVolume(VolumeGroup.BGM, 0.5f); // 音量を 0〜1 で変える（音量設定画面から呼ぶ）
// 音のファイルは Resources の SoundLibrary に入れる。鳴らすのは Symphony Framework の Sonority。
public static class LumenSound
{
    // Resources から読み込むときの名前
    private const string LibraryPath = "SoundLibrary";

    // 読み込んだ対応表。最初に使ったときに 1 回だけ読む
    private static SoundLibrary _library;

    // 読み込みを試したか（見つからないときに、毎回探して警告を出し続けないように）
    private static bool _triedLoad;

    // BGM を切り替えるときのフェードの秒数（何も指定しないとき）
    public const float DefaultFadeSeconds = 0.8f;

    // 今流している BGM の曲（同じ曲をもう一度頼まれたら、最初から流し直さない）
    private static AudioClip _currentClip;

    // 効果音ごとの、最後に鳴らした時刻（短い間に同じ音を何度も鳴らさないため）
    private static readonly System.Collections.Generic.Dictionary<SeType, float> _lastSeTimes =
        new System.Collections.Generic.Dictionary<SeType, float>();

    /// <summary>
    /// 効果音を 1 回鳴らす。重なってもよい。音が入っていなければ何もしない。
    /// </summary>
    public static void PlaySe(SeType type)
    {
        SoundLibrary library = GetLibrary();
        if (library == null) return;

        if (!library.TryGetSe(type, out SoundLibrary.SeEntry entry))
        {
            Debug.LogWarning($"効果音 {type} の音が SoundLibrary に入っていません");
            return;
        }

        if (!Sonority.TryGetSource(nameof(VolumeGroup.SE), out AudioSource source)) return;
        source.PlayOneShot(entry.Clip, entry.Volume);
    }

    /// <summary>
    /// 効果音を鳴らす。ただし同じ音を minInterval 秒以内にもう鳴らしていたら鳴らさない（たくさん重なってうるさくならないように）。
    /// </summary>
    public static void PlaySe(SeType type, float minInterval)
    {
        float now = Time.unscaledTime;
        if (_lastSeTimes.TryGetValue(type, out float last) && now - last < minInterval) return;

        _lastSeTimes[type] = now;
        PlaySe(type);
    }

    /// <summary>
    /// 効果音を、ふだんより小さい音で鳴らす（volumeScale は 0〜1）。minInterval 秒以内に同じ音を鳴らしていたら鳴らさない。
    /// カウントアップの「チチチ」のように、何回も重ねて鳴らす音を割れにくくするために使う。
    /// </summary>
    public static void PlaySeQuiet(SeType type, float volumeScale, float minInterval = 0f)
    {
        float now = Time.unscaledTime;
        if (minInterval > 0f && _lastSeTimes.TryGetValue(type, out float last) && now - last < minInterval) return;
        _lastSeTimes[type] = now;

        SoundLibrary library = GetLibrary();
        if (library == null || !library.TryGetSe(type, out SoundLibrary.SeEntry entry)) return;
        if (!Sonority.TryGetSource(nameof(VolumeGroup.SE), out AudioSource source)) return;
        source.PlayOneShot(entry.Clip, entry.Volume * Mathf.Clamp01(volumeScale));
    }

    /// <summary>
    /// BGM をフェードしながら切り替える。今と同じ曲なら流し直さない。音が入っていなければ BGM を止める。
    /// </summary>
    public static void PlayBgm(BgmType type, float fadeSeconds = DefaultFadeSeconds)
    {
        if (!Sonority.TryGetSource(nameof(VolumeGroup.BGM), out AudioSource source)) return;

        SoundLibrary library = GetLibrary();
        if (library == null || !library.TryGetBgm(type, out SoundLibrary.BgmEntry entry))
        {
            Debug.LogWarning($"BGM {type} の音が SoundLibrary に入っていません");
            StopBgm(fadeSeconds);
            return;
        }

        // 種類が違っても同じ曲（タイトルとステージ選択で同じ曲など）なら、続けて流す
        if (_currentClip == entry.Clip) return;

        _currentClip = entry.Clip;
        BgmFader.Get().SwitchTo(source, entry.Clip, entry.Volume, fadeSeconds);
    }

    /// <summary>
    /// BGM をフェードアウトして止める。
    /// </summary>
    public static void StopBgm(float fadeSeconds = DefaultFadeSeconds)
    {
        _currentClip = null;
        if (Sonority.TryGetSource(nameof(VolumeGroup.BGM), out AudioSource source))
        {
            BgmFader.Get().SwitchTo(source, null, 0f, fadeSeconds);
        }
    }

    /// <summary>
    /// 音量を 0〜1 で変える。AudioMixer の公開パラメーターへ書き込まれる。
    /// </summary>
    public static void SetVolume(VolumeGroup group, float volume)
    {
        Sonority.SetVolume(group.ToString(), Mathf.Clamp01(volume));
    }

    /// <summary>
    /// type の BGM が SoundLibrary に入っているか調べる。
    /// </summary>
    public static bool HasBgm(BgmType type)
    {
        SoundLibrary library = GetLibrary();
        return library != null && library.TryGetBgm(type, out _);
    }

    /// <summary>
    /// type の効果音が SoundLibrary に入っているか調べる。
    /// </summary>
    public static bool HasSe(SeType type)
    {
        SoundLibrary library = GetLibrary();
        return library != null && library.TryGetSe(type, out _);
    }

    /// <summary>
    /// SoundLibrary を Resources から読み込んで返す。なければ 1 回だけ警告して null。
    /// </summary>
    private static SoundLibrary GetLibrary()
    {
        if (_library == null && !_triedLoad)
        {
            _triedLoad = true;
            _library = Resources.Load<SoundLibrary>(LibraryPath);
            if (_library == null)
            {
                Debug.LogWarning("SoundLibrary が見つかりません。Assets/murata/Resources に「SoundLibrary」という名前で作ってください");
            }
        }
        return _library;
    }

    // Play を押すたびにドメインが読み直されない設定なので、前の再生の状態を消しておく
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        _library = null;
        _triedLoad = false;
        _currentClip = null;
        _lastSeTimes.Clear();
    }
}
