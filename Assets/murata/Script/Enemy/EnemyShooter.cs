using UnityEngine;

// 「！」になった敵が、自機をねらって光る弾を撃つ
// チョウチンアンコウの Prefab の一番上に付ける。弾は BossBullet（ボスと同じ動き）を使い、色だけ違う Prefab を入れる
public class EnemyShooter : MonoBehaviour
{
    [Header("弾")]
    [Tooltip("撃つ弾の Prefab（BossBullet が付いているもの）")]
    [SerializeField] private BossBullet _bulletPrefab;

    [Tooltip("弾が出る位置（敵の中心からのずれ。マス）")]
    [SerializeField] private Vector2 _muzzleOffset = new Vector2(-0.6f, 0.3f);

    [Tooltip("弾の速さ（1 秒に何マス）")]
    [SerializeField] private float _bulletSpeed = 4f;

    [Header("撃ち方")]
    [Tooltip("「！」になってから最初に撃つまでの秒数（気づいたことを見せる間）。EnemySurprise があれば、びっくりが終わるまでは撃たない")]
    [SerializeField] private float _firstDelay = 0.6f;

    [Tooltip("何秒ごとに撃つか")]
    [SerializeField] private float _interval = 1.8f;

    [Tooltip("1 回に撃つ弾の数。2 発以上なら扇形に広げる")]
    [SerializeField] private int _count = 3;

    [Tooltip("扇形の広さ（度）")]
    [SerializeField] private float _spreadAngle = 30f;

    [Tooltip("画面の外にいるときは撃たない（画面の外からの見えない弾を防ぐ）")]
    [SerializeField] private bool _onlyOnScreen = true;

    private EnemyAwearness _awareness;
    private EnemySurprise _surprise;
    private Camera _camera;

    // 次に撃つまでの秒数。「！」になる前は負の値
    private float _timer = -1f;

    /// <summary>
    /// 使う部品を探す。
    /// </summary>
    private void Awake()
    {
        _awareness = GetComponent<EnemyAwearness>();
        _surprise = GetComponent<EnemySurprise>();
        _camera = Camera.main;
    }

    /// <summary>
    /// 「！」になったら、決まった間隔で自機をねらって撃つ。
    /// </summary>
    private void Update()
    {
        if (_awareness == null || _awareness.CurrentState != AwarenessState.Alerted) return;

        if (_timer < 0f)
        {
            _timer = _firstDelay;
        }

        _timer -= Time.deltaTime;
        if (_timer > 0f) return;

        // びっくりが終わるまでは撃たない
        if (_surprise != null && _surprise.IsReacting) return;
        _timer = _interval;

        if (_onlyOnScreen && !IsOnScreen()) return;
        Shoot();
    }

    /// <summary>
    /// 自機の方向へ、扇形に弾を撃つ。
    /// </summary>
    private void Shoot()
    {
        if (_bulletPrefab == null) return;

        Vector2 muzzle = (Vector2)transform.position + _muzzleOffset;
        Vector2 aim = PlayerLocator.Position - muzzle;
        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.left;
        float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        int count = Mathf.Max(1, _count);
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : (float)i / (count - 1) - 0.5f;
            float angle = (baseAngle + t * _spreadAngle) * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * _bulletSpeed;

            BossBullet bullet = Instantiate(_bulletPrefab, muzzle, Quaternion.identity);
            bullet.Launch(muzzle, velocity, null);
        }
    }

    /// <summary>
    /// 敵が画面の中にいるか。
    /// </summary>
    private bool IsOnScreen()
    {
        if (_camera == null) return true;
        Vector3 p = _camera.WorldToViewportPoint(transform.position);
        return p.x >= 0f && p.x <= 1f && p.y >= 0f && p.y <= 1f;
    }

    /// <summary>
    /// 弾が出る位置をシーンビューに表示する。
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.7f, 1f, 0.3f);
        Gizmos.DrawWireSphere(transform.position + (Vector3)_muzzleOffset, 0.15f);
    }
}
