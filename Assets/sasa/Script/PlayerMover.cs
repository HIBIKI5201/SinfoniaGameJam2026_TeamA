
using UnityEngine;

public class PlayerMover : MonoBehaviour
{
    private LumenInput _input;
    private Rigidbody2D _rigidbody2D;
    private ScrollController _scrollController;
    private PlayerBoundsLimiter _boundsLimiter;

    // Updateで取得した入力を保持する
    private Vector2 _moveDirection;
    private bool _isSlowMoving;

    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _slowMoveSpeed = 2f;

    /// <summary>必要なコンポーネントを取得する。</summary>
    void Start()
    {
        _input = new LumenInput();
        _input.Player.Enable();

        _rigidbody2D = GetComponent<Rigidbody2D>();
        _scrollController = FindFirstObjectByType<ScrollController>();
        _boundsLimiter = GetComponent<PlayerBoundsLimiter>();
    }

    /// <summary>プレイヤーの移動入力を取得する。</summary>
    void Update()
    {
        Vector2 moveInput = _input.Player.Move.ReadValue<Vector2>();

        // 斜め移動が速くなりすぎないようにする
        _moveDirection = Vector2.ClampMagnitude(moveInput, 1f);

        _isSlowMoving = _input.Player.Slow.IsPressed();
    }

    /// <summary>入力とスクロールによる速度を設定する。</summary>
    void FixedUpdate()
    {
        float currentSpeed = _isSlowMoving
            ? _slowMoveSpeed
            : _moveSpeed;

        // 入力による移動速度
        Vector2 inputVelocity = _moveDirection * currentSpeed;

        // スクロールによる移動速度
        Vector2 scrollVelocity = Vector2.zero;

        if (_scrollController != null && _scrollController.IsScrolling)
        {
            scrollVelocity = Vector2.right * _scrollController.ScrollSpeed;
        }

        // 入力速度とスクロール速度を合算する
        Vector2 velocity = inputVelocity + scrollVelocity;

        // 画面端から外へ向かう速度を制限する
        velocity = _boundsLimiter.ClampVelocity(
            velocity,
            scrollVelocity
        );

        _rigidbody2D.linearVelocity = velocity;

        // 敵などが参照するプレイヤーの位置を更新
        PlayerLocator.Position = _rigidbody2D.position;
    }
}
