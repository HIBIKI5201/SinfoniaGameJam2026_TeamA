using UnityEngine;

// 敵が倒れたときの効果音を鳴らす。シーンに置く必要はない（ゲーム開始時に自動で動き出す）。
// 気づかれる前に倒したとき（ステルスキル）は、ふつうに倒したときと別の音を鳴らす。
// 敵が倒れた知らせは、佐野くんの EnemyTakeDamage.Defeated から受け取る。
public static class EnemyKillSound
{
    /// <summary>
    /// ゲーム開始時に、敵が倒れた知らせを受け取れるようにする。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        // Play を押すたびにドメインが読み直されない設定なので、前の再生の登録を外してから付け直す（二重に鳴らないように）
        EnemyTakeDamage.Defeated -= HandleDefeated;
        EnemyTakeDamage.Defeated += HandleDefeated;
    }

    /// <summary>
    /// 敵が倒れたら、ステルスキルかどうかで鳴らす音を変える。
    /// </summary>
    private static void HandleDefeated(EnemyTakeDamage enemy, bool isStealth)
    {
        // 金の魚は、回復するごほうびの音（入っていなければ、ふつうの音）
        if (enemy != null && enemy.Type == EnemyType.GoldFish && LumenSound.HasSe(SeType.GoldFishKilled))
        {
            LumenSound.PlaySe(SeType.GoldFishKilled);
            return;
        }
        LumenSound.PlaySe(isStealth ? SeType.StealthKill : SeType.EnemyKilled);
    }
}
