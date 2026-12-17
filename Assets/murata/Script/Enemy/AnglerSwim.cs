using UnityEngine;

// チョウチンアンコウの泳ぎ
// ふだんはその場でゆっくり上下にただよう（画面はスクロールするので、だんだん左へ流れていく）
// 「！」になったら、自機の高さに少しずつ寄っていく（撃った弾を当てやすくするため）
// 敵の Prefab の一番上に付ける。Rigidbody2D（Dynamic・Gravity 0）の速さを変えて動かす
[RequireComponent(typeof(Rigidbody2D))]
public class AnglerSwim : MonoBehaviour
{
    [Header("ふだん")]
    [Tooltip("上下にただよう幅（マス）")]
    [SerializeField] private float _bobHeight = 0.4f;

    [Tooltip("上下に 1 往復する秒数")]
    [SerializeField] private float _bobPeriod = 3f;

    [Tooltip("左へ進む速さ（1 秒に何マス）。0 ならその場にとどまる（画面のスクロールで流れる）")]
    [SerializeField] private float _driftSpeed = 0f;

    [Header("「！」のとき")]
    [Tooltip("自機の高さに寄っていく速さ（1 秒に何マス）")]
    [SerializeField] private float _chaseSpeed = 1.2f;

    private Rigidbody2D _body;
    private EnemyAwearness _awareness;
    private EnemySurprise _surprise;

    // ただよい始めてからの秒数（敵ごとにずらす）
    private float _time;

    /// <summary>
    /// 使う部品を探し、ただよう動きを敵ごとにずらす。
    /// </summary>
    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _awareness = GetComponent<EnemyAwearness>();
        _surprise = GetComponent<EnemySurprise>();
        _time = Random.value * _bobPeriod;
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

        float vy;
        if (_awareness != null && _awareness.CurrentState == AwarenessState.Alerted)
        {
            float dy = PlayerLocator.Position.y - _body.position.y;
            vy = Mathf.Clamp(dy * 2f, -_chaseSpeed, _chaseSpeed);
        }
        else
        {
            // 上下に揺れる位置の変わり方（sin を時間で微分したもの）
            float omega = _bobPeriod > 0f ? Mathf.PI * 2f / _bobPeriod : 0f;
            vy = _bobHeight * omega * Mathf.Cos(_time * omega);
        }

        _body.linearVelocity = new Vector2(-_driftSpeed, vy);
    }

    /// <summary>
    /// 止まったら動きも止める。
    /// </summary>
    private void OnDisable()
    {
        if (_body != null) _body.linearVelocity = Vector2.zero;
    }
}
