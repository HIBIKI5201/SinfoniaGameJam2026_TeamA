using UnityEngine;

// ボス戦の効果音のうち、GameEvents から分かるものを鳴らす。シーンに置く必要はない（ゲーム開始時に自動で動き出す）。
//   怒りレベルが上がった → うなり声などの音（レベルが下がったときは鳴らさない）
//   ボスを倒した       → 撃破の音
// 提灯が消えた音とボスの弾の音は、ボスのスクリプト（佐野くん）から LumenSound.PlaySe を直接呼んでもらう。
public static class BossSound
{
    // 今の怒りレベル（上がったかどうかを比べるため）
    private static int _angerLevel;

    /// <summary>
    /// ゲーム開始時に、ボス戦のイベントを受け取れるようにする。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        _angerLevel = 0;

        // Play を押すたびにドメインが読み直されない設定なので、前の再生の登録を外してから付け直す（二重に鳴らないように）
        GameEvents.OnBossStarted -= HandleBossStarted;
        GameEvents.OnBossAngerChanged -= HandleAngerChanged;
        GameEvents.OnBossDefeated -= HandleBossDefeated;
        GameEvents.OnBossStarted += HandleBossStarted;
        GameEvents.OnBossAngerChanged += HandleAngerChanged;
        GameEvents.OnBossDefeated += HandleBossDefeated;
    }

    /// <summary>
    /// ボス戦が始まったら、怒りレベルを数え直す。
    /// </summary>
    private static void HandleBossStarted()
    {
        _angerLevel = 0;
    }

    /// <summary>
    /// 怒りレベルが上がったときだけ、怒りの音を鳴らす。
    /// </summary>
    private static void HandleAngerChanged(int level)
    {
        if (level > _angerLevel)
        {
            LumenSound.PlaySe(SeType.BossAngerUp);
        }
        _angerLevel = level;
    }

    /// <summary>
    /// ボスを倒したら、撃破の音を鳴らす（クリアの音は PlayerResultSound が少し遅れて鳴らす）。
    /// </summary>
    private static void HandleBossDefeated()
    {
        LumenSound.PlaySe(SeType.BossDefeated);
    }
}
