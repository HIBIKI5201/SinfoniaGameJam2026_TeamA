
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
        // 入力方向を取得して正規化する
        Vector2 moveInput = _input.Player.Move.ReadValue<Vector2>();
        _moveDirection = moveInput.normalized;

        // 低速移動ボタンが押されているか取得する
        _isSlowMoving = _input.Player.Slow.IsPressed();
    }

    /// <summary>入力とスクロールによる移動を実行する。</summary>
    void FixedUpdate()
    {
        // 低速移動か通常移動かを決定する
        float currentSpeed = _isSlowMoving
            ? _slowMoveSpeed
            : _moveSpeed;

        // 入力による移動量を計算する
        Vector2 inputMovement =
            _moveDirection * currentSpeed * Time.fixedDeltaTime;

        // スクロールによる移動量を計算する
        Vector2 scrollMovement = Vector2.zero;

        if (_scrollController != null && _scrollController.IsScrolling)
        {
            scrollMovement =
                Vector2.right * _scrollController.ScrollSpeed * Time.fixedDeltaTime;
        }

        // 入力移動とスクロール移動を合算する
        Vector2 movement = inputMovement + scrollMovement;

        // 現在位置に移動量を加えて移動先を計算する
        Vector2 targetPosition = _rigidbody2D.position + movement;

        // 移動先が画面外にならないように制限する
        targetPosition = _boundsLimiter.ClampPosition(targetPosition);

        // 制限後の位置へ移動する
        _rigidbody2D.MovePosition(targetPosition);
    }
}
