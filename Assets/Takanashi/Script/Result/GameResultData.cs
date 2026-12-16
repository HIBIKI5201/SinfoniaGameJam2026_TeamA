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

    /// <summary>ボス戦のタイムが記録されているかどうか。</summary>
    public static bool HasBossTime { get; private set; }

    /// <summary>ボス戦開始から撃破までの秒数。</summary>
    public static float BossElapsedSeconds { get; private set; }

    /// <summary>ボス撃破時のタイムボーナス。</summary>
    public static int BossTimeBonus { get; private set; }

    /// <summary>
    /// 結果を保存する。GameFlowControllerがシーン遷移の前に呼ぶ。
    /// </summary>
    /// <param name="isClear">クリアしたかどうか。</param>
    /// <param name="score">タイムボーナスを加えた終了時のスコア。</param>
    /// <param name="elapsedSeconds">ステージ開始から終了までの秒数。</param>
    /// <param name="bossElapsedSeconds">ボス戦開始から撃破までの秒数。</param>
    /// <param name="bossTimeBonus">ボス撃破時のタイムボーナス。</param>
    /// <param name="hasBossTime">ボス戦のタイムが記録されているかどうか。</param>
    public static void SetResult(
        bool isClear,
        int score,
        float elapsedSeconds,
        float bossElapsedSeconds,
        int bossTimeBonus,
        bool hasBossTime)
    {
        HasResult = true;
        IsClear = isClear;
        Score = score;
        ElapsedSeconds = elapsedSeconds;
        BossElapsedSeconds = bossElapsedSeconds;
        BossTimeBonus = bossTimeBonus;
        HasBossTime = hasBossTime;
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
        HasBossTime = false;
        BossElapsedSeconds = 0f;
        BossTimeBonus = 0;
    }

    // Playを押すたびにドメインが読み直されない設定でも、
    // 前の再生の結果が残らないようにする。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Clear();
    }
}
