using UnityEngine;
using UnityEngine.SceneManagement;

// ステージ中にもらった「距離ボーナス」（近くで倒したボーナス）の合計を数える
// ScoreManager の OnScoreAwarded を聞くだけなので、髙梨さんのスクリプトは変えていない
// ScoreManager のあるシーンを読みこむと、自動で出てくる。シーンに置く必要はない
public class CloseBonusTracker : MonoBehaviour
{
    // 最後に遊んだステージの距離ボーナスの合計（リザルトで読む）
    public static int Total { get; private set; }

    private ScoreManager _scoreManager;

    /// <summary>
    /// シーンが読みこまれたときに呼ばれるように登録する。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>
    /// ScoreManager のあるシーン（ステージ）なら、合計を 0 にして数え始める。
    /// </summary>
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
        if (scoreManager == null) return;

        Total = 0;
        CloseBonusTracker tracker = new GameObject("CloseBonusTracker").AddComponent<CloseBonusTracker>();
        tracker._scoreManager = scoreManager;
        scoreManager.OnScoreAwarded += tracker.OnScoreAwarded;
    }

    /// <summary>
    /// 撃破で点が入るたびに、距離ボーナスの分だけ足す。
    /// </summary>
    private void OnScoreAwarded(int points, bool isStealth, float stealthMultiplier, float comboMultiplier, int closeBonus, Vector2 position)
    {
        Total += Mathf.Max(0, closeBonus);
    }

    /// <summary>
    /// シーンを出るときに、聞くのをやめる。
    /// </summary>
    private void OnDestroy()
    {
        if (_scoreManager != null) _scoreManager.OnScoreAwarded -= OnScoreAwarded;
    }
}
