using UnityEngine;

// 「！」になった瞬間に、敵がびっくりする動き
// ぴょんと跳ねて、体がぷるっとふくらむ。そのあいだ（0.5 秒）は泳ぎも攻撃も待ち、終わってから襲ってくる
// AnglerSwim と EnemyShooter が IsReacting を見て待つ
// 敵の Prefab の一番上（EnemyAwearness と同じ所）に付ける
[RequireComponent(typeof(EnemyAwearness))]
public class EnemySurprise : MonoBehaviour
{
    [Tooltip("びっくりしている秒数。このあと襲ってくる")]
    [SerializeField] private float _duration = 0.5f;

    [Tooltip("跳ねる速さ（1 秒に何マス）。上がってもとの高さに戻る。0 なら跳ねない")]
    [SerializeField] private float _hopSpeed = 3f;

    [Tooltip("体がふくらむ大きさ（1 なら変わらない）")]
    [SerializeField] private float _punchScale = 1.3f;

    [Tooltip("ぷるぷる揺れる回数")]
    [SerializeField] private float _wobbleCount = 1.5f;

    private EnemyAwearness _awareness;

    // もとの大きさ
    private Vector3 _baseScale;

    // びっくりが終わるまでの秒数
    private float _timer;

    // びっくりしている最中か
    public bool IsReacting => _timer > 0f;

    // 跳ねる動きの上下の速さ（AnglerSwim がこの速さで動かす）
    public float HopVelocityY
    {
        get
        {
            if (!IsReacting || _duration <= 0f) return 0f;
            // 上がって戻る（cos を 0〜π で足すと 0 になるので、もとの高さに戻る）
            return _hopSpeed * Mathf.Cos(Progress * Mathf.PI);
        }
    }

    // びっくりの進み具合（0〜1）
    private float Progress => _duration > 0f ? 1f - _timer / _duration : 1f;

    /// <summary>
    /// 使う部品を探し、もとの大きさを覚える。
    /// </summary>
    private void Awake()
    {
        _awareness = GetComponent<EnemyAwearness>();
        _baseScale = transform.localScale;
    }

    /// <summary>
    /// 気づき具合が変わったら知らせてもらう。
    /// </summary>
    private void OnEnable()
    {
        if (_awareness != null && _awareness.OnStateChange != null)
        {
            _awareness.OnStateChange.AddListener(OnStateChanged);
        }
    }

    /// <summary>
    /// 知らせを止めて、大きさをもとに戻す。
    /// </summary>
    private void OnDisable()
    {
        if (_awareness != null && _awareness.OnStateChange != null)
        {
            _awareness.OnStateChange.RemoveListener(OnStateChanged);
        }
        _timer = 0f;
        transform.localScale = _baseScale;
    }

    /// <summary>
    /// 「！」になった瞬間に、びっくりを始める。
    /// </summary>
    private void OnStateChanged(AwarenessState state)
    {
        if (state != AwarenessState.Alerted) return;
        _timer = _duration;
    }

    /// <summary>
    /// びっくりしているあいだ、体をぷるっとふくらませる。
    /// </summary>
    private void Update()
    {
        if (!IsReacting) return;

        _timer -= Time.deltaTime;
        if (!IsReacting)
        {
            transform.localScale = _baseScale;
            return;
        }

        // 最初に大きくふくらみ、だんだん小さく揺れて戻る
        float p = Progress;
        float wobble = Mathf.Sin(p * Mathf.PI * 2f * _wobbleCount) * (1f - p);
        transform.localScale = _baseScale * (1f + (_punchScale - 1f) * wobble);
    }
}
