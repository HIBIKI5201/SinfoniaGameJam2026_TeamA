using System;
using UnityEngine;

// ボスの光る弾。まっすぐ飛び、自機の体に当たったら HP を減らして消える（アンコウの弾もこれを使う）
// 消えるときは Destroy せず、撃った BossShooter のプールに戻す（たくさん撃っても重くならないように）
// 弾の Prefab の一番上に付ける。レイヤーは EnemyBullet、Collider2D は Is Trigger、Rigidbody2D は Kinematic
[RequireComponent(typeof(Rigidbody2D))]
public class BossBullet : MonoBehaviour
{
    [SerializeField, Tooltip("自機に当たったときに減らす HP"), Min(0)] private int _damage = 15;

    [SerializeField, Tooltip("撃ってから自然に消えるまでの秒数")] private float _lifeTime = 8f;

    [SerializeField, Tooltip("画面の外にこれだけ出たら消す（ワールドの長さ）")] private float _offscreenMargin = 2f;

    [SerializeField, Tooltip("当たったら消えるレイヤー（地形など）。自機はここに入れなくても当たる")] private LayerMask _blockLayers = 1 << 10;

    // 飛ぶ向きと速さ（ワールドの長さ / 秒）
    private Vector2 _velocity;

    // 撃ってからの秒数
    private float _age;

    // プールに戻す処理。撃った BossShooter が渡す（なければ Destroy する）
    private Action<BossBullet> _release;

    // もう消えたか（同じフレームに 2 回消さないように）
    private bool _released;

    /// <summary>
    /// 弾を撃ち出す。プールから取り出すたびに呼ぶ。
    /// </summary>
    public void Launch(Vector2 position, Vector2 velocity, Action<BossBullet> release)
    {
        transform.position = position;
        _velocity = velocity;
        _age = 0f;
        _release = release;
        _released = false;
    }

    /// <summary>
    /// まっすぐ飛ぶ。時間がたつか、画面の外に出たら消える。
    /// </summary>
    private void Update()
    {
        transform.position += (Vector3)(_velocity * Time.deltaTime);

        _age += Time.deltaTime;
        if (_age >= _lifeTime || IsOffscreen())
        {
            Release();
        }
    }

    /// <summary>
    /// 自機の体に当たったら HP を減らして消える。地形に当たっても消える。光の範囲（Trigger）は素通りする。
    /// </summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_released) return;

        // 自機のライトや提灯の光など、Trigger の範囲には当たらない
        if (other.isTrigger) return;

        PlayerLife player = other.GetComponentInParent<PlayerLife>();
        if (player != null)
        {
            player.TakeDamage(_damage);
            Release();
            return;
        }

        if ((_blockLayers.value & (1 << other.gameObject.layer)) != 0)
        {
            Release();
        }
    }

    /// <summary>
    /// 画面（カメラの映す範囲）の外に、余白より遠く出たか。
    /// </summary>
    private bool IsOffscreen()
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic) return false;

        float halfHeight = cam.orthographicSize + _offscreenMargin;
        float halfWidth = cam.orthographicSize * cam.aspect + _offscreenMargin;
        Vector2 offset = (Vector2)transform.position - (Vector2)cam.transform.position;
        return Mathf.Abs(offset.x) > halfWidth || Mathf.Abs(offset.y) > halfHeight;
    }

    /// <summary>
    /// 弾を消す（プールに戻す）。
    /// </summary>
    public void Release()
    {
        if (_released) return;
        _released = true;

        if (_release != null)
        {
            _release(this);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
