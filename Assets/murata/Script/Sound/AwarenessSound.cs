using UnityEngine;

// 敵が「？」や「！」になったときの効果音を鳴らす。シーンに置く必要はない（ゲーム開始時に自動で動き出す）。
// 気づき具合は EnemyAwarenessBoard から受け取る（佐野くんが SetState を呼ぶと鳴る）。
// 何匹も同時に気づいても、短い間に同じ音は 1 回だけ鳴らす。
public static class AwarenessSound
{
    // 同じ音をもう一度鳴らせるまでの秒数
    private const float MinInterval = 0.3f;

    /// <summary>
    /// ゲーム開始時に、敵の気づき具合が上がった知らせを受け取れるようにする。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        // Play を押すたびにドメインが読み直されない設定なので、前の再生の登録を外してから付け直す（二重に鳴らないように）
        EnemyAwarenessBoard.StateRaised -= HandleStateRaised;
        EnemyAwarenessBoard.StateRaised += HandleStateRaised;
    }

    /// <summary>
    /// ？になったら軽い音、！になったら警告音を鳴らす。
    /// </summary>
    private static void HandleStateRaised(Transform enemy, AwarenessState state)
    {
        if (state == AwarenessState.Suspicious)
        {
            LumenSound.PlaySe(SeType.Suspicious, MinInterval);
        }
        else if (state == AwarenessState.Alerted)
        {
            LumenSound.PlaySe(SeType.Alerted, MinInterval);
        }
    }
}
