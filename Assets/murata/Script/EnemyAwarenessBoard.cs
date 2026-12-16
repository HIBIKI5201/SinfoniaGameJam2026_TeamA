using System.Collections.Generic;
using UnityEngine;

// 「？」か「！」になっている敵を、どの敵か・どの状態かと一緒に覚えておく置き場所。
// 入れる人：敵（佐野）。気づき具合が変わったら SetState(自分の transform, 新しい状態) を呼ぶ。
// 読む人：ライトの縁の弧（笹）。敵ごとの方向と色を出すのに使う。？と！の効果音もここから鳴る。
// Normal にした敵と、倒れて消えた敵は自動でいなくなる。
public static class EnemyAwarenessBoard
{
    // 敵の気づき具合が上がったとき（ふつう → ？、？ → ！ など）の知らせ。効果音が使う
    public static event System.Action<Transform, AwarenessState> StateRaised;

    // 気づいている敵と、その状態
    private static readonly Dictionary<Transform, AwarenessState> _states = new Dictionary<Transform, AwarenessState>();

    // 消えた敵を取り除くときに使う入れ物（毎回作らないように使い回す）
    private static readonly List<Transform> _removeList = new List<Transform>();

    /// <summary>敵の気づき具合を入れる。Normal なら取り除く。</summary>
    /// <param name="enemy">その敵の transform。</param>
    /// <param name="state">新しい状態。</param>
    public static void SetState(Transform enemy, AwarenessState state)
    {
        if (enemy == null) return;

        // 前の状態（入っていなければ「ふつう」）より上がったときだけ知らせる。同じ状態を何度入れても鳴らない
        if (!_states.TryGetValue(enemy, out AwarenessState before)) before = AwarenessState.Normal;
        if (state > before) StateRaised?.Invoke(enemy, state);

        if (state == AwarenessState.Normal)
        {
            _states.Remove(enemy);
        }
        else
        {
            _states[enemy] = state;
        }
    }

    /// <summary>今「？」か「！」の敵を、results に入れて返す。消えた敵はここで取り除く。</summary>
    /// <param name="results">結果を入れるリスト。中身は最初に空にする。</param>
    public static void GetAwareEnemies(List<KeyValuePair<Transform, AwarenessState>> results)
    {
        results.Clear();
        _removeList.Clear();

        foreach (KeyValuePair<Transform, AwarenessState> pair in _states)
        {
            // Destroy された敵は null と同じになる
            if (pair.Key == null)
            {
                _removeList.Add(pair.Key);
                continue;
            }
            results.Add(pair);
        }

        foreach (Transform dead in _removeList)
        {
            _states.Remove(dead);
        }
    }

    // Play を押すたびにドメインが読み直されない設定なので、前の再生の敵が残らないように空にする
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        _states.Clear();
        _removeList.Clear();
    }
}
