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

    /// <summary>倒した数。クリアした場合はボスも含む。</summary>
    public static int DefeatedCount { get; private set; }

    /// <summary>ステルスキルで倒した雑魚敵の数。</summary>
    public static int StealthKillCount { get; private set; }

    /// <summary>このステージで記録した最大の連続キル倍率。</summary>
    public static float HighestComboMultiplier { get; private set; } = 1f;

    /// <summary>ボス戦のタイムが記録されているかどうか。</summary>
    public static bool HasBossTime { get; private set; }

    /// <summary>ボス戦開始から撃破までの秒数。</summary>
    public static float BossElapsedSeconds { get; private set; }

    /// <summary>ボス撃破時のタイムボーナス。</summary>
    public static int BossTimeBonus { get; private set; }

    /// <summary>このステージのハイスコア。</summary>
    public static int HighScore { get; private set; }

    /// <summary>今回のスコアでハイスコアを更新したかどうか。</summary>
    public static bool IsNewRecord { get; private set; }

    /// <summary>もう一度遊ぶときに読み込むステージのシーン名。</summary>
    public static string StageSceneName { get; private set; } = string.Empty;

    /// <summary>
    /// 結果を保存する。GameFlowControllerがシーン遷移の前に呼ぶ。
    /// </summary>
    /// <param name="isClear">クリアしたかどうか。</param>
    /// <param name="score">タイムボーナスを加えた終了時の合計スコア。</param>
    /// <param name="elapsedSeconds">ステージ開始から終了までの秒数。</param>
    /// <param name="defeatedCount">倒した数。クリアした場合はボスも含む。</param>
    /// <param name="stealthKillCount">ステルスキルで倒した雑魚敵の数。</param>
    /// <param name="highestComboMultiplier">最大の連続キル倍率。</param>
    /// <param name="bossElapsedSeconds">ボス戦開始から撃破までの秒数。</param>
    /// <param name="bossTimeBonus">ボス撃破時のタイムボーナス。</param>
    /// <param name="hasBossTime">ボス戦のタイムが記録されているかどうか。</param>
    /// <param name="highScore">このステージのハイスコア。</param>
    /// <param name="isNewRecord">今回のスコアでハイスコアを更新したかどうか。</param>
    /// <param name="stageSceneName">もう一度遊ぶときに読み込むステージのシーン名。</param>
    public static void SetResult(
        bool isClear,
        int score,
        float elapsedSeconds,
        int defeatedCount,
        int stealthKillCount,
        float highestComboMultiplier,
        float bossElapsedSeconds,
        int bossTimeBonus,
        bool hasBossTime,
        int highScore,
        bool isNewRecord,
        string stageSceneName)
    {
        HasResult = true;
        IsClear = isClear;
        Score = score;
        ElapsedSeconds = elapsedSeconds;
        DefeatedCount = defeatedCount;
        StealthKillCount = stealthKillCount;
        HighestComboMultiplier = highestComboMultiplier;
        BossElapsedSeconds = bossElapsedSeconds;
        BossTimeBonus = bossTimeBonus;
        HasBossTime = hasBossTime;
        HighScore = highScore;
        IsNewRecord = isNewRecord;
        StageSceneName = stageSceneName ?? string.Empty;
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
        DefeatedCount = 0;
        StealthKillCount = 0;
        HighestComboMultiplier = 1f;
        HasBossTime = false;
        BossElapsedSeconds = 0f;
        BossTimeBonus = 0;
        HighScore = 0;
        IsNewRecord = false;
        StageSceneName = string.Empty;
    }

    // Playを押すたびにドメインが読み直されない設定でも、
    // 前の再生の結果が残らないようにする。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Clear();
    }
}
