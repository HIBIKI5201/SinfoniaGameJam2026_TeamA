using System;
using UnityEngine;

public class EnemyTakeDamage : MonoBehaviour, IDamageable
{
    // 敵が倒れたときの知らせ。どの敵か、！になる前だったかを渡す
    public static event Action<EnemyTakeDamage, bool> Defeated;

    // 敵のヒットポイント
    [SerializeField] int _hp = 100;
    // 敵に入るダメージが上がる距離の境目
    [SerializeField] float _maxBonusRange = 10f;
    // 近づいたときのダメージ倍率
    [SerializeField] float _maxMultipiler = 2f;

    // ！になったか（あとで見つかり判定のスクリプトから受け取る）
    bool _isAlerted;
    // もう倒れたか（同じフレームに弾が 2 発当たっても 1 回だけ倒れるように）
    bool _isDefeated;

    /// <summary>
    /// ダメージを受けて HP を減らす。近いほどダメージが上がり、0 になったら倒れる。
    /// </summary>
    public void TakeDamage(int damage, Vector2 from)
    {
        if (_isDefeated) return;

        float distance = Vector2.Distance(from, transform.position);
        // 距離が近いほどダメージが上がる
        float closeness = Mathf.Clamp01(1f - (distance / _maxBonusRange));
        float multipiler = Mathf.Lerp(1f, _maxMultipiler, closeness);
        int finalDamage = Mathf.RoundToInt(damage * multipiler);

        _hp -= finalDamage;
        if (_hp <= 0)
        {
            _isDefeated = true;
            // 登録しているスクリプト全員に知らせる
            Defeated?.Invoke(this, !_isAlerted);
            Destroy(gameObject);
        }
    }
}
