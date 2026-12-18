using UnityEngine;

// 金色のボーナス魚の泳ぎ
// ふだんは光らず、左へゆっくり泳ぎながら上下に小さく波打つ（スケルトンフィッシュと同じ）
// 光（自機の光・弾の光）が少しでも当たったら、ゲージを飛ばしてすぐ「！」になる
// 「！」になったら（びっくりが終わってから）、決まった秒数だけ画面の右半分の中をすばやく逃げ回り、時間が来たら画面の外へ逃げて消える
// 敵の Prefab の一番上に付ける。Rigidbody2D（Dynamic・Gravity 0・回転を止める）の速さを変えて動かす
// 絵は左向き（SpriteRenderer の Flip X をオン）にしておく
[RequireComponent(typeof(Rigidbody2D))]
public class GoldFishEscape : MonoBehaviour
{
    [Header("ふだん")]
    [Tooltip("左へ進む速さ（1 秒に何マス）。画面のスクロールとは別に進む")]
    [SerializeField] private float _swimSpeed = 0.6f;

    [Tooltip("上下に波打つ幅（マス）")]
    [SerializeField] private float _waveHeight = 0.12f;

    [Tooltip("上下に 1 往復する秒数")]
    [SerializeField] private float _wavePeriod = 1.6f;

    [Header("逃げ回るとき")]
    [Tooltip("画面の右半分を逃げ回る秒数。過ぎたら画面の外へ逃げる")]
    [SerializeField] private float _escapeSeconds = 8f;

    [Tooltip("逃げ回る速さ（1 秒に何マス）")]
    [SerializeField] private float _dashSpeed = 6f;

    [Tooltip("速さを変えるときの勢い（1 秒に何マス/秒 変えられるか）。小さいほどゆるく曲がる")]
    [SerializeField] private float _steering = 30f;

    [Tooltip("次の行き先を選び直すまでの秒数")]
    [SerializeField] private float _retargetSeconds = 0.5f;

    [Tooltip("行き先を、画面の端からこれだけ内側にする（マス）")]
    [SerializeField] private float _areaMargin = 1f;

    [Tooltip("行き先にこれだけ近づいたら、時間を待たずに次の行き先を選ぶ（マス）")]
    [SerializeField] private float _arriveDistance = 0.5f;

    [Header("画面の外へ逃げるとき")]
    [Tooltip("画面の外へ逃げる速さ（1 秒に何マス）")]
    [SerializeField] private float _leaveSpeed = 9f;

    [Tooltip("画面の外にこれだけ出たら消す（マス）")]
    [SerializeField] private float _offscreenMargin = 2f;

    [Tooltip("進む向きに体を向ける")]
    [SerializeField] private bool _faceMoveDirection = true;

    private Rigidbody2D _body;
    private EnemyAwearness _awareness;
    private EnemySurprise _surprise;
    private Camera _camera;

    // 泳ぎ始めてからの秒数（敵ごとにずらす）
    private float _time;

    // 逃げ回り中か、逃げ始めてからの秒数、画面の外へ逃げているところか
    private bool _isEscaping;
    private float _escapeTime;
    private bool _isLeaving;

    // 今の行き先（カメラの真ん中からのずれ。カメラが進んでも画面の中の同じ場所を目指すため）と、選び直すまでの秒数
    private Vector2 _targetOffset;
    private float _retargetTimer;

    // 画面の外へ逃げる向き
    private Vector2 _leaveDirection;

    // 逃げているか（ほかのスクリプトが見る）
    public bool IsEscaping => _isEscaping;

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
    /// 光が当たったら「！」にし、状態に合わせて速さを決める。
    /// </summary>
    private void FixedUpdate()
    {
        _time += Time.fixedDeltaTime;

        // 光が少しでも当たって「？」になったら、すぐ「！」にする（ゲージがたまるのを待たない）
        if (_awareness != null && _awareness.CurrentState == AwarenessState.Suspicious)
        {
            _awareness.ForceAlert();
        }

        // 「！」になった直後のびっくり中は、その場で跳ねるだけ
        if (_surprise != null && _surprise.IsReacting)
        {
            _body.linearVelocity = new Vector2(0f, _surprise.HopVelocityY);
            return;
        }

        bool alerted = _awareness != null && _awareness.CurrentState == AwarenessState.Alerted;
        if (alerted && !_isEscaping) StartEscape();

        if (_isLeaving)
        {
            Leave();
            return;
        }

        if (_isEscaping)
        {
            Escape();
            return;
        }

        // 上下に波打つ位置の変わり方（sin を時間で微分したもの）
        float omega = _wavePeriod > 0f ? Mathf.PI * 2f / _wavePeriod : 0f;
        float vy = _waveHeight * omega * Mathf.Cos(_time * omega);
        _body.linearVelocity = new Vector2(-_swimSpeed, vy);
    }

    /// <summary>
    /// 逃げ回り始める。最初の行き先をすぐ選ぶ。
    /// </summary>
    private void StartEscape()
    {
        _isEscaping = true;
        _escapeTime = 0f;
        PickTarget();
    }

    /// <summary>
    /// 画面の右半分の中で、行き先へ向かって泳ぐ。時間が来たら行き先を選び直し、決まった秒数たったら外へ逃げ始める。
    /// </summary>
    private void Escape()
    {
        _escapeTime += Time.fixedDeltaTime;
        if (_escapeTime >= _escapeSeconds)
        {
            StartLeave();
            return;
        }

        Vector2 target = CameraCenter() + _targetOffset;
        Vector2 toTarget = target - _body.position;

        _retargetTimer -= Time.fixedDeltaTime;
        if (_retargetTimer <= 0f || toTarget.sqrMagnitude < _arriveDistance * _arriveDistance)
        {
            PickTarget();
            toTarget = CameraCenter() + _targetOffset - _body.position;
        }

        // 行き先へ向かう速さに、少しずつ近づける（急に向きが変わらないように）
        Vector2 wanted = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized * _dashSpeed : Vector2.zero;
        _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, wanted, _steering * Time.fixedDeltaTime);

        if (_faceMoveDirection) FaceDirection(_body.linearVelocity);
    }

    /// <summary>
    /// 画面の右半分の中から、次の行き先をでたらめに選ぶ。今いる所から近すぎる所は選ばない。
    /// </summary>
    private void PickTarget()
    {
        _retargetTimer = _retargetSeconds;
        if (!TryGetHalfSize(out float halfWidth, out float halfHeight))
        {
            _targetOffset = Vector2.right;
            return;
        }

        float minX = _areaMargin;
        float maxX = Mathf.Max(minX, halfWidth - _areaMargin);
        float minY = -halfHeight + _areaMargin;
        float maxY = Mathf.Max(minY, halfHeight - _areaMargin);

        Vector2 current = _body.position - CameraCenter();
        // 何回か選んで、今いる所から一番遠い所にする（同じ所でもたもたしないように）
        Vector2 best = current;
        float bestDistance = -1f;
        for (int i = 0; i < 3; i++)
        {
            Vector2 candidate = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
            float distance = (candidate - current).sqrMagnitude;
            if (distance > bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }
        _targetOffset = best;
    }

    /// <summary>
    /// 画面の外へ逃げ始める。右・上・下のうち、一番近い端へ向かう。
    /// </summary>
    private void StartLeave()
    {
        _isLeaving = true;

        Vector2 offset = _body.position - CameraCenter();
        if (!TryGetHalfSize(out float halfWidth, out float halfHeight))
        {
            _leaveDirection = Vector2.right;
            return;
        }

        float toRight = halfWidth - offset.x;
        float toTop = halfHeight - offset.y;
        float toBottom = halfHeight + offset.y;

        if (toRight <= toTop && toRight <= toBottom) _leaveDirection = Vector2.right;
        else if (toTop <= toBottom) _leaveDirection = Vector2.up;
        else _leaveDirection = Vector2.down;
    }

    /// <summary>
    /// 画面の外へまっすぐ逃げ、十分外に出たら消える。
    /// </summary>
    private void Leave()
    {
        Vector2 wanted = _leaveDirection * _leaveSpeed;
        _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, wanted, _steering * Time.fixedDeltaTime);
        if (_faceMoveDirection) FaceDirection(_body.linearVelocity);

        if (IsFarOffscreen()) Destroy(gameObject);
    }

    /// <summary>
    /// 体を進む向きに向ける。右へ行くときは左右を反転する（逆さまにならないように、傾きは小さめにする）。
    /// </summary>
    private void FaceDirection(Vector2 velocity)
    {
        if (velocity.sqrMagnitude < 0.01f) return;

        Vector3 scale = transform.localScale;
        scale.x = velocity.x > 0f ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
        transform.localScale = scale;

        // 上下に進むときだけ少し傾ける（左向きの絵が基準。右向きのときは傾きを逆にする）
        float tilt = Mathf.Clamp(Mathf.Atan2(velocity.y, Mathf.Abs(velocity.x)) * Mathf.Rad2Deg, -40f, 40f);
        _body.rotation = velocity.x > 0f ? tilt : -tilt;
    }

    /// <summary>
    /// カメラの真ん中の位置。カメラがなければ自分の位置。
    /// </summary>
    private Vector2 CameraCenter()
    {
        if (_camera == null) _camera = Camera.main;
        return _camera != null ? (Vector2)_camera.transform.position : _body.position;
    }

    /// <summary>
    /// 画面（カメラの映す範囲）の半分の幅と高さ。カメラがなければ false。
    /// </summary>
    private bool TryGetHalfSize(out float halfWidth, out float halfHeight)
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null || !_camera.orthographic)
        {
            halfWidth = 0f;
            halfHeight = 0f;
            return false;
        }

        halfHeight = _camera.orthographicSize;
        halfWidth = halfHeight * _camera.aspect;
        return true;
    }

    /// <summary>
    /// 画面の外に、余白より遠く出たか。
    /// </summary>
    private bool IsFarOffscreen()
    {
        if (!TryGetHalfSize(out float halfWidth, out float halfHeight)) return false;

        Vector2 offset = _body.position - CameraCenter();
        return Mathf.Abs(offset.x) > halfWidth + _offscreenMargin || Mathf.Abs(offset.y) > halfHeight + _offscreenMargin;
    }

    /// <summary>
    /// 止まったら動きも止める。
    /// </summary>
    private void OnDisable()
    {
        if (_body != null) _body.linearVelocity = Vector2.zero;
    }
}
