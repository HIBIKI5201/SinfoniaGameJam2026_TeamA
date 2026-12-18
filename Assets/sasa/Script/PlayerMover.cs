
using UnityEngine;

public class PlayerMover : MonoBehaviour
{
    private LumenInput _input;
    private Rigidbody2D _rigidbody2D;
    private PlayerBoundsLimiter _boundsLimiter;

    // Updateで取得した入力を保持する
    private Vector2 _moveDirection;
    private bool _isSlowMoving;

    // 次の弾を発射するまでの残り時間
    private float _shotTimer;

    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _slowMoveSpeed = 2f;

    // 発射する弾のPrefab
    [SerializeField] private GameObject _bulletPrefab;

    // 弾を発射する位置
    [SerializeField] private Transform _shootPoint;

    // 弾を発射する間隔（秒）
    [SerializeField] private float _shotInterval = 0.3f;

    [SerializeField, Tooltip("オンにすると、画面のスクロールといっしょに自機も右へ進む（手を離しても画面の中で止まって見える）。Move Speed は画面の中での速さになる")]
    private bool _moveWithScroll = true;

    // カメラのスクロール（いっしょに動くときに使う）
    private ScrollController _scroll;

    // 自機の HP（無敵の間は弾を撃てないようにするために使う。村田が追加）
    private PlayerLife _life;

    /// <summary>必要なコンポーネントを取得する。</summary>
    void Start()
    {
        _input = new LumenInput();
        _input.Player.Enable();

        _rigidbody2D = GetComponent<Rigidbody2D>();
        _boundsLimiter = GetComponent<PlayerBoundsLimiter>();
        _life = GetComponent<PlayerLife>();

        if (Camera.main != null)
        {
            _scroll = Camera.main.GetComponent<ScrollController>();
        }
    }

    /// <summary>入力を止めて片づける（止めずに捨てると、Unity がメモリもれの警告を出す）。</summary>
    void OnDestroy()
    {
        if (_input == null) return;

        _input.Player.Disable();
        _input.Dispose();
    }

    /// <summary>プレイヤーの移動・ショット入力を取得する。</summary>
    void Update()
    {
        Vector2 moveInput = _input.Player.Move.ReadValue<Vector2>();

        // 斜め移動が速くなりすぎないようにする
        _moveDirection = Vector2.ClampMagnitude(moveInput, 1f);

        _isSlowMoving = _input.Player.Slow.IsPressed();

        // 被弾したあとの無敵の間は撃てない（村田が追加）
        bool canShoot = _life == null || !_life.IsInvincible;

        // Shootを押している間、弾を発射する
        if (_input.Player.Shoot.IsPressed() && canShoot)
        {
            _shotTimer -= Time.deltaTime;

            // 発射可能な時間になったら弾を発射する
            if (_shotTimer <= 0f)
            {
                Shoot();

                // 次の発射までの時間を設定する
                _shotTimer = _shotInterval;
            }
        }
        else
        {
            // ボタンを離したら次回の発射をすぐにできるようにする
            _shotTimer = 0f;
        }
    }

    /// <summary>入力に応じた移動速度を設定する。</summary>
    void FixedUpdate()
    {
        float currentSpeed = _isSlowMoving
            ? _slowMoveSpeed
            : _moveSpeed;

        // 入力方向と移動速度から速度を設定する
        Vector2 velocity = _moveDirection * currentSpeed;

        // スクロール中は、画面といっしょに右へ流れる分を足す
        if (_moveWithScroll && _scroll != null && _scroll.IsScrolling)
        {
            velocity.x += _scroll.ScrollSpeed;
        }

        _rigidbody2D.linearVelocity = velocity;
    }

    /// <summary>弾を発射する。</summary>
    void Shoot()
    {
        // 弾を発射位置に生成する
        Instantiate(
            _bulletPrefab,
            _shootPoint.position,
            Quaternion.identity
        );
        LumenSound.PlaySe(SeType.Shot);
    }

    /// <summary>画面内に自機を収め、位置情報を更新する。</summary>
    void LateUpdate()
    {
        // カメラの表示範囲から出ないように位置を制限する
        _rigidbody2D.position = _boundsLimiter.ClampPosition(
            _rigidbody2D.position
        );

        // 敵などが参照するプレイヤーの位置を更新
        PlayerLocator.Position = _rigidbody2D.position;
    }
}
