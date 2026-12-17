using UnityEngine;

public class PlayerBullet : MonoBehaviour
{
    [SerializeField] private float _speed = 10f;

    // 敵に与える基本のダメージ。近いほど増える計算は敵側（IDamageable）で行う
    [SerializeField] private int _damage = 10;

    // ダメージを与える相手のレイヤー。最初は Enemy（6 番）だけ
    // 提灯やサーチライトの光（LightArea）に触れてもダメージを与えないように、敵の体だけに絞る
    [SerializeField] private LayerMask _hitLayers = 1 << 6;

    // 弾が飛べる距離。これだけ飛んだら消える。0 なら画面の外に出るまで飛ぶ
    // 画面の端から撃つだけでは奥の敵に届かないようにして、近づく理由を作るためのもの（企画書の講評より）
    // 画面の横幅は約 17.8 なので、半分くらい（8〜9）が目安
    [SerializeField] private float _maxDistance = 0f;

    // 弾の本体の当たり判定。子の BulletLight の Collider2D と区別するために使う
    private Collider2D _bodyCollider;

    // 撃った時の自機の位置。近距離ボーナスの距離はここから測る
    private Vector2 _shotFrom;

    // 弾が生まれた位置。飛んだ距離はここから測る
    private Vector2 _spawnPosition;

    // もう当たったか（同じフレームに 2 体へ当たっても 1 体にだけダメージを与えるように）
    private bool _hasHit;

    /// <summary>
    /// 本体の当たり判定と、撃った時の自機の位置を覚える。
    /// </summary>
    private void Awake()
    {
        _bodyCollider = GetComponent<Collider2D>();

        // 生成された瞬間の自機の位置を覚えておく
        _shotFrom = PlayerLocator.Position;

        _spawnPosition = transform.position;
    }

    /// <summary>
    /// 弾を移動させ、画面外に出たか判定する。
    /// </summary>
    void Update()
    {
        // 弾を右方向へ移動させる
        transform.Translate(Vector3.right * _speed * Time.deltaTime);

        // 決めた距離を飛んだら消える
        if (_maxDistance > 0f &&
            Vector2.Distance(_spawnPosition, transform.position) >= _maxDistance)
        {
            Destroy(gameObject);
            return;
        }

        // 弾のワールド座標をビューポート座標に変換する
        // ビューポート座標は画面左下が(0, 0)、右上が(1, 1)
        Vector3 viewportPosition =
            Camera.main.WorldToViewportPoint(transform.position);

        // 弾が画面の外に出ているか判定する
        if (viewportPosition.x < 0f ||
            viewportPosition.x > 1f ||
            viewportPosition.y < 0f ||
            viewportPosition.y > 1f || 
            viewportPosition.z < 0f)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 敵に当たったらダメージを与えて、弾を消す。
    /// </summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hasHit) return;

        // ダメージを与える相手のレイヤーでなければ何もしない
        if ((_hitLayers.value & (1 << other.gameObject.layer)) == 0) return;

        // 子の BulletLight（光の範囲）が触れただけなら何もしない。弾の本体が触れたときだけ当てる
        if (!_bodyCollider.IsTouching(other)) return;

        // 当たった相手か、その親に IDamageable があればダメージを与える
        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target == null) return;

        _hasHit = true;
        target.TakeDamage(_damage, _shotFrom);
        LumenSound.PlaySe(SeType.Hit);
        // 当たったところを一瞬光らせる（爽快感）
        GameFeel.HitSpark(transform.position);
        Destroy(gameObject);
    }
}
