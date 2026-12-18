using UnityEngine;
using UnityEngine.UI;

// どのシーンのボタン・スライダー・入力欄にも、UI の効果音（UiSound）を自動で付ける
// シーンに置く必要はない。あとから作られたボタン（タイトルのパネルなど）にも、少しおきに探して付ける
// 「もどる」「とじる」と書いてあるボタンは、押したときにキャンセルの音になる
public class UiSoundAuto : MonoBehaviour
{
    // 新しいボタンを探す間隔（秒）
    private const float ScanInterval = 0.25f;

    private float _nextScan;

    /// <summary>
    /// ゲーム開始時に、探す係を 1 つ作る。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (FindFirstObjectByType<UiSoundAuto>() != null) return;
        GameObject runner = new GameObject("UiSoundAuto");
        DontDestroyOnLoad(runner);
        runner.AddComponent<UiSoundAuto>().Scan();
    }

    /// <summary>
    /// 少しおきに、まだ音が付いていないボタンを探す（ポーズ中も動くように実時間で）。
    /// </summary>
    private void Update()
    {
        if (Time.unscaledTime < _nextScan) return;
        Scan();
    }

    /// <summary>
    /// 音が付いていないボタンやスライダーに UiSound を付ける。
    /// </summary>
    private void Scan()
    {
        _nextScan = Time.unscaledTime + ScanInterval;
        foreach (Selectable selectable in FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (selectable.GetComponent<UiSound>() != null) continue;
            UiSound sound = selectable.gameObject.AddComponent<UiSound>();
            sound.SetDetectCancelByLabel(true);
        }
    }
}
