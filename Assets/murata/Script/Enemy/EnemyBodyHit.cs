using UnityEngine;

// 敵の体が自機の体にぶつかったら、自機の HP を減らす（体当たり）
// ぶつかった敵は消える（スコアは入らない）
// 敵の Prefab の一番上（Rigidbody2D と、Is Trigger ではない Collider2D がある所）に付ける
public class EnemyBodyHit : MonoBehaviour
{
    [Tooltip("ぶつかったときに減らす自機の HP")]
    [SerializeField, Min(0)] private int _damage = 20;

    [Tooltip("ぶつかったら自分も消えるか")]
    [SerializeField] private bool _destroyOnHit = true;

    [Tooltip("「！」のときだけ当たるか。オフなら、ふだんでもぶつかると当たる")]
    [SerializeField] private bool _onlyWhenAlerted = false;

    private EnemyAwearness _awareness;

    // もう当たったか（同じフレームに 2 回当たらないように）
    private bool _hit;

    /// <summary>
    /// 使う部品を探す。
    /// </summary>
    private void Awake()
    {
        _awareness = GetComponent<EnemyAwearness>();
    }

    /// <summary>
    /// 自機の体にぶつかったら HP を減らす。
    /// </summary>
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_hit || !enabled) return;
        if (_onlyWhenAlerted && (_awareness == null || _awareness.CurrentState != AwarenessState.Alerted)) return;

        PlayerLife player = collision.collider.GetComponentInParent<PlayerLife>();
        if (player == null) return;

        player.TakeDamage(_damage);

        if (_destroyOnHit)
        {
            _hit = true;
            Destroy(gameObject);
        }
    }
}
