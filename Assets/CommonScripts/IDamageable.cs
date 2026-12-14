using UnityEngine;

// ダメージを受けられるもの（敵・ボス）に付ける。
// 呼ぶ人：自機の弾（Aさん）。弾が当たった相手にこれがあれば TakeDamage を呼ぶ。
// 作る人：敵・ボス（Bさん）。HP を減らし、0 になったら倒れる。
public interface IDamageable
{
    /// <summary>ダメージを受ける。</summary>
    /// <param name="damage">受けるダメージ量。</param>
    /// <param name="from">攻撃してきた位置（自機の位置）。近距離ボーナスやノックバックに使う。</param>
    void TakeDamage(int damage, Vector2 from);
}
