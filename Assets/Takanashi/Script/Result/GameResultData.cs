using UnityEngine;

/// <summary>
/// ステージの結果をリザルト画面へ渡すための置き場所。
/// GameFlowControllerが書き込み、ResultScreenControllerが読む。
/// </summary>
public static class GameResultData
{
    /// <summary>結果が入っているかどうか。</summary>
    public static bool HasResult { get; private set; }

    /// <summary>クリアしたかどうか。falseならゲームオーバー。</summary>
    public static bool IsClear { get; private set; }

    /// <summary>ステージ終了時のスコア。</summary>
    public static int Score { get; private set; }

    /// <summary>ステージ開始から終了までの秒数。</summary>
    public static float ElapsedSeconds { get; private set; }

    /// <summary>
    /// 結果を保存する。GameFlowControllerがシーン遷移の前に呼ぶ。
    /// </summary>
    /// <param name="isClear">クリアしたかどうか。</param>
    /// <param name="score">終了時のスコア。</param>
    /// <param name="elapsedSeconds">開始から終了までの秒数。</param>
    public static void SetResult(bool isClear, int score, float elapsedSeconds)
    {
        HasResult = true;
        IsClear = isClear;
        Score = score;
        ElapsedSeconds = elapsedSeconds;
    }

    /// <summary>
    /// 前のステージの結果を消す。ステージ開始時に呼ぶ。
    /// </summary>
    public static void Clear()
    {
        HasResult = false;
        IsClear = false;
        Score = 0;
        ElapsedSeconds = 0f;
    }

    // Playを押すたびにドメインが読み直されない設定でも、
    // 前の再生の結果が残らないようにする。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Clear();
    }
}
