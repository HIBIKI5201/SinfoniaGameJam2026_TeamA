using UnityEngine;

// スケルトンフィッシュの泳ぎ
// ふだんは左へゆっくり泳ぎながら、上下に小さく波打つ
// 「！」になったら（びっくりが終わってから）、自機へ向かって突っ込む。少しずつ曲がって追いかけ、決まった秒数たったらまっすぐ泳ぎ去る
// 突っ込んで画面の外に出たら消える
// 敵の Prefab の一番上に付ける。Rigidbody2D（Dynamic・Gravity 0・回転を止める）の速さを変えて動かす
// 絵は左向き（SpriteRenderer の Flip X をオン）にしておく
[RequireComponent(typeof(Rigidbody2D))]
public class SkeletonSwim : MonoBehaviour
{
    [Header("ふだん")]
    [Tooltip("左へ進む速さ（1 秒に何マス）。画面のスクロールとは別に進む")]
    [SerializeField] private float _swimSpeed = 0.6f;

    [Tooltip("上下に波打つ幅（マス）")]
    [SerializeField] private float _waveHeight = 0.25f;

    [Tooltip("上下に 1 往復する秒数")]
    [SerializeField] private float _wavePeriod = 1.6f;

    [Header("「！」のとき")]
    [Tooltip("突っ込む速さ（1 秒に何マス）")]
    [SerializeField] private float _rushSpeed = 7f;

    [Tooltip("突っ込み始めてから、だんだん速くなるまでの秒数（0 ならすぐ全速）")]
    [SerializeField] private float _rushAccelTime = 0.15f;

    [Tooltip("自機のほうへ曲がる速さ（1 秒に何度）。小さいほど大回りになり、引きつけてよけやすい。0 ならまっすぐ")]
    [SerializeField] private float _turnSpeed = 100f;

    [Tooltip("追いかける秒数。過ぎたら曲がるのをやめて、そのまままっすぐ泳ぎ去る（ずっと回り続けないように）")]
    [SerializeField] private float _homingTime = 3f;

    [Tooltip("突っ込む向きに体を傾ける")]
    [SerializeField] private bool _faceRushDirection = true;

    [Tooltip("突っ込んだあと、画面の外にこれだけ出たら消す（マス）")]
    [SerializeField] private float _offscreenMargin = 2f;

    private Rigidbody2D _body;
    private EnemyAwearness _awareness;
    private EnemySurprise _surprise;
    private Camera _camera;

    // 泳ぎ始めてからの秒数（敵ごとにずらす）
    private float _time;

    // 突っ込み中か、突っ込む向き、突っ込み始めてからの秒数
    private bool _isRushing;
    private Vector2 _rushDirection;
    private float _rushTime;

    // 突っ込んでいるか（ほかのスクリプトが見る）
    public bool IsRushing => _isRushing;

    /// <summary>
    /// 使う部品を探し、泳ぐ動きを敵ごとにずらす。
    /// </summary>
    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _awareness = GetComponent<EnemyAwearness>();
        _surprise = GetComponent<EnemySurprise>();
        _camera = Camera.main;
        _time = Random.value * _wavePeriod;
    }

    /// <summary>
    /// 上下の波打ちの始まりをそろえる（隊列で出すとき、EnemyFormation が呼ぶ）。0〜1 で 1 往復分。
    /// </summary>
    public void SetWavePhase(float phase)
    {
        _time = phase * _wavePeriod;
    }

    /// <summary>
    /// 状態に合わせて速さを決める。
    /// </summary>
    private void FixedUpdate()
    {
        _time += Time.fixedDeltaTime;

        // 「！」になった直後のびっくり中は、その場で跳ねるだけ
        if (_surprise != null && _surprise.IsReacting)
        {
            _body.linearVelocity = new Vector2(0f, _surprise.HopVelocityY);
            return;
        }

        bool alerted = _awareness != null && _awareness.CurrentState == AwarenessState.Alerted;
        if (alerted && !_isRushing)
        {
            StartRush();
        }

        if (_isRushing)
        {
            _rushTime += Time.fixedDeltaTime;
            if (_rushTime < _homingTime) TurnTowardPlayer();

            float speed = _rushAccelTime > 0f ? _rushSpeed * Mathf.Clamp01(_rushTime / _rushAccelTime) : _rushSpeed;
            _body.linearVelocity = _rushDirection * speed;

            if (IsFarOffscreen()) Destroy(gameObject);
            return;
        }

        // 上下に波打つ位置の変わり方（sin を時間で微分したもの）
        float omega = _wavePeriod > 0f ? Mathf.PI * 2f / _wavePeriod : 0f;
        float vy = _waveHeight * omega * Mathf.Cos(_time * omega);
        _body.linearVelocity = new Vector2(-_swimSpeed, vy);
    }

    /// <summary>
    /// 今の自機の位置へ向きを決めて、突っ込み始める。
    /// </summary>
    private void StartRush()
    {
        _isRushing = true;
        _rushTime = 0f;

        Vector2 toPlayer = PlayerLocator.Position - _body.position;
        _rushDirection = toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector2.left;

        if (_faceRushDirection) FaceDirection(_rushDirection);
    }

    /// <summary>
    /// 進む向きを、自機のほうへ少しだけ回す（1 回で回せる角度は Turn Speed で決まる）。
    /// </summary>
    private void TurnTowardPlayer()
    {
        if (_turnSpeed <= 0f) return;

        Vector2 toPlayer = PlayerLocator.Position - _body.position;
        if (toPlayer.sqrMagnitude < 0.0001f) return;

        // 今の向きと自機の向きの角度の差（-180〜180 度）を、回せる分だけ回す
        float current = Mathf.Atan2(_rushDirection.y, _rushDirection.x) * Mathf.Rad2Deg;
        float target = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg;
        float next = Mathf.MoveTowardsAngle(current, target, _turnSpeed * Time.fixedDeltaTime) * Mathf.Deg2Rad;
        _rushDirection = new Vector2(Mathf.Cos(next), Mathf.Sin(next));

        if (_faceRushDirection) FaceDirection(_rushDirection);
    }

    /// <summary>
    /// 体を突っ込む向きに向ける。右へ行くときは左右を反転してから傾ける（逆さまにならないように）。
    /// </summary>
    private void FaceDirection(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Vector3 scale = transform.localScale;

        if (direction.x > 0f)
        {
            // 左向きの絵を左右反転して右向きにし、そのまま傾ける
            scale.x = -Mathf.Abs(scale.x);
        }
        else
        {
            // 左向きの絵のまま。真左（180 度）を 0 度として傾ける
            scale.x = Mathf.Abs(scale.x);
            angle -= 180f;
        }

        transform.localScale = scale;
        _body.rotation = angle;
    }

    /// <summary>
    /// 画面（カメラの映す範囲）の外に、余白より遠く出たか。
    /// </summary>
    private bool IsFarOffscreen()
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null || !_camera.orthographic) return false;

        float halfHeight = _camera.orthographicSize + _offscreenMargin;
        float halfWidth = _camera.orthographicSize * _camera.aspect + _offscreenMargin;
        Vector2 offset = _body.position - (Vector2)_camera.transform.position;
        return Mathf.Abs(offset.x) > halfWidth || Mathf.Abs(offset.y) > halfHeight;
    }

    /// <summary>
    /// 止まったら動きも止める。
    /// </summary>
    private void OnDisable()
    {
        if (_body != null) _body.linearVelocity = Vector2.zero;
    }
}
