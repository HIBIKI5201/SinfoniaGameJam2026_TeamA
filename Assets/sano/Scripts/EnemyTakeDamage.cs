using System;
using UnityEngine;

public class EnemyTakeDamage : MonoBehaviour, IDamageable
{
    // 敵が倒れたときの知らせ。どの敵か、！になる前だったかを渡す
    public static event Action<EnemyTakeDamage, bool> Defeated;

    [Tooltip("敵の種類。スコアの点数が変わる（スケルトン 100点 ／ アンコウ 300点）")]
    [SerializeField] EnemyType _type = EnemyType.SkeletonFish;
    [Tooltip("敵のヒットポイント。自機の弾は 1 発 10（近いほど最大 2 倍）")]
    [SerializeField] int _hp = 100;
    [Tooltip("敵に入るダメージが上がる距離の境目（マス）")]
    [SerializeField] float _maxBonusRange = 10f;
    [Tooltip("近づいたときのダメージ倍率")]
    [SerializeField] float _maxMultipiler = 2f;
    [Tooltip("「！」になる前（気づかれる前）に当てた弾のダメージ倍率。不意打ち。1 なら変わらない")]
    [SerializeField] float _sneakMultiplier = 1f;

    // 気づき具合（！になる前に倒したかを調べるため）。なければいつもステルスキル扱い
    EnemyAwearness _awareness;
    // もう倒れたか（同じフレームに弾が 2 発当たっても 1 回だけ倒れるように）
    bool _isDefeated;

    // 敵の種類
    public EnemyType Type => _type;

    // 今の HP
    public int Hp => _hp;

    /// <summary>
    /// 同じ敵に付いている気づき具合を探す。
    /// </summary>
    void Awake()
    {
        _awareness = GetComponentInParent<EnemyAwearness>();
    }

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
        // 気づかれる前の弾は、不意打ちで強くなる
        bool isSneak = _awareness != null && _awareness.CurrentState != AwarenessState.Alerted;
        if (isSneak) multipiler *= _sneakMultiplier;
        int finalDamage = Mathf.RoundToInt(damage * multipiler);

        _hp -= finalDamage;
        if (_hp <= 0)
        {
            _isDefeated = true;
            bool isStealth = _awareness == null || _awareness.CurrentState != AwarenessState.Alerted;

            // 登録しているスクリプト全員に知らせる（倒した音）
            Defeated?.Invoke(this, isStealth);
            // スコア（髙梨くんの ScoreManager）に知らせる
            GameEvents.RaiseEnemyKilled(_type, isStealth, transform.position);

            // ライトの縁の弧から外す
            EnemyAwarenessBoard.SetState(transform, AwarenessState.Normal);
            Destroy(gameObject);
        }
    }
}
