using UnityEngine;

// ボス戦の効果音のうち、GameEvents から分かるものを鳴らす。シーンに置く必要はない（ゲーム開始時に自動で動き出す）。
//   怒りレベルが上がった → うなり声などの音（レベルが下がったときは鳴らさない）
// 撃破の音は、倒れた瞬間に BossHealth が鳴らす（OnBossDefeated は撃破の演出が終わってから来るため）。
// 提灯が消えた音とボスの弾の音も、ボスのスクリプトから LumenSound.PlaySe を直接呼んでいる。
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
        _angerLevel = 1;

        // Play を押すたびにドメインが読み直されない設定なので、前の再生の登録を外してから付け直す（二重に鳴らないように）
        GameEvents.OnBossStarted -= HandleBossStarted;
        GameEvents.OnBossAngerChanged -= HandleAngerChanged;
        GameEvents.OnBossStarted += HandleBossStarted;
        GameEvents.OnBossAngerChanged += HandleAngerChanged;
    }

    /// <summary>
    /// ボス戦が始まったら、怒りレベルを 1 に戻す（始まりのレベル 1 の知らせでは鳴らさない）。
    /// </summary>
    private static void HandleBossStarted()
    {
        _angerLevel = 1;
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
}
