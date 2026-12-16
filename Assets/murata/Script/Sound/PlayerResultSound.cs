using UnityEngine;

// 自機の被弾・ゲームオーバー・クリアの効果音を鳴らす。シーンに置く必要はない（ゲーム開始時に自動で動き出す）。
// 被弾とゲームオーバーは笹くんの PlayerLife が出すイベント、クリアはボスを倒したイベントで鳴る（撃破の音のあとに少し遅れて）。
// 最後の 1 機がやられたときは、被弾の音とゲームオーバーの音が続けて鳴る。
public static class PlayerResultSound
{
    // ボスを倒してからクリアの音を鳴らすまでの秒数（ボス撃破の音と重ならないように）
    private const float ClearDelaySeconds = 1.2f;

    /// <summary>
    /// ゲーム開始時に、被弾・ゲームオーバー・ボス撃破のイベントを受け取れるようにする。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        // Play を押すたびにドメインが読み直されない設定なので、前の再生の登録を外してから付け直す（二重に鳴らないように）
        GameEvents.OnPlayerHit -= HandlePlayerHit;
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        GameEvents.OnBossDefeated -= HandleBossDefeated;
        GameEvents.OnPlayerHit += HandlePlayerHit;
        GameEvents.OnPlayerDied += HandlePlayerDied;
        GameEvents.OnBossDefeated += HandleBossDefeated;
    }

    /// <summary>
    /// 自機が被弾したら、被弾の音を鳴らす。
    /// </summary>
    private static void HandlePlayerHit()
    {
        LumenSound.PlaySe(SeType.PlayerHit);
    }

    /// <summary>
    /// 残機がなくなったら、ゲームオーバーの音を鳴らす。
    /// </summary>
    private static void HandlePlayerDied()
    {
        LumenSound.PlaySe(SeType.GameOver);
    }

    /// <summary>
    /// ボスを倒したら、撃破の音と重ならないように少し待ってから、クリアの音を鳴らす。
    /// </summary>
    private static async void HandleBossDefeated()
    {
        await Awaitable.WaitForSecondsAsync(ClearDelaySeconds);

        // 待っている間にプレイを止めたときは鳴らさない
        if (!Application.isPlaying) return;
        LumenSound.PlaySe(SeType.Clear);
    }
}
