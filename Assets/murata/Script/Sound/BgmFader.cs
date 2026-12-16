using System.Collections;
using UnityEngine;

// BGM をフェードさせながら切り替える係。LumenSound が最初に使ったときに自動で作る。
// シーンをまたいでも消えない。シーンに置く必要はない。
public class BgmFader : MonoBehaviour
{
    // 自動で作った 1 つだけの係
    private static BgmFader _instance;

    // 今動いているフェード（新しい切り替えが来たら止めて差し替える）
    private Coroutine _running;

    /// <summary>
    /// 係を返す。まだなければ、シーンをまたいでも消えないオブジェクトとして作る。
    /// </summary>
    public static BgmFader Get()
    {
        if (_instance == null)
        {
            GameObject go = new GameObject(nameof(BgmFader));
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BgmFader>();
        }
        return _instance;
    }

    /// <summary>
    /// 今の曲をフェードアウトしてから、次の曲をフェードインする。clip が null なら止めるだけ。
    /// </summary>
    public void SwitchTo(AudioSource source, AudioClip clip, float volume, float fadeSeconds)
    {
        if (_running != null) StopCoroutine(_running);
        _running = StartCoroutine(Switch(source, clip, volume, fadeSeconds));
    }

    /// <summary>
    /// フェードアウト → 曲の差し替え → フェードインを順に行う。
    /// </summary>
    private IEnumerator Switch(AudioSource source, AudioClip clip, float volume, float fadeSeconds)
    {
        // ポーズ中（Time.timeScale = 0）でも止まらないように、時間は unscaled で数える
        if (source.isPlaying && fadeSeconds > 0f)
        {
            yield return Fade(source, source.volume, 0f, fadeSeconds);
        }

        source.Stop();
        if (clip == null)
        {
            _running = null;
            yield break;
        }

        source.clip = clip;
        source.loop = true;
        source.volume = fadeSeconds > 0f ? 0f : volume;
        source.Play();

        if (fadeSeconds > 0f)
        {
            yield return Fade(source, 0f, volume, fadeSeconds);
        }
        _running = null;
    }

    /// <summary>
    /// 音量を from から to へ、seconds 秒かけて変える。
    /// </summary>
    private IEnumerator Fade(AudioSource source, float from, float to, float seconds)
    {
        float time = 0f;
        while (time < seconds)
        {
            time += Time.unscaledDeltaTime;
            source.volume = Mathf.Lerp(from, to, time / seconds);
            yield return null;
        }
        source.volume = to;
    }
}
