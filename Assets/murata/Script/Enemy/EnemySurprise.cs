using UnityEngine;
using UnityEngine.Rendering.Universal;

// 「！」になった瞬間に、敵がびっくりする動き
// ぴょんと跳ねて、体がぷるっとふくらむ。そのあいだ（0.5 秒）は泳ぎも攻撃も待ち、終わってから襲ってくる
// 光（提灯など）は体と一緒に動かさず、びっくりが始まった位置と大きさのまま止めておく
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

    [Tooltip("びっくりしても動かさないもの。空なら、すぐ下の子で Light 2D が付いているもの（提灯）を自動で使う")]
    [SerializeField] private Transform[] _stillParts;

    private EnemyAwearness _awareness;

    // もとの大きさ
    private Vector3 _baseScale;

    // びっくりが終わるまでの秒数
    private float _timer;

    // 止めておくもののもとの位置と大きさ（体から見た位置）
    private Vector3[] _stillLocalPositions;
    private Vector3[] _stillLocalScales;

    // 止めておくもののびっくりが始まったときの位置（世界の位置）
    private Vector3[] _stillWorldPositions;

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

        if (_stillParts == null || _stillParts.Length == 0)
        {
            _stillParts = FindLightChildren();
        }

        int n = _stillParts.Length;
        _stillLocalPositions = new Vector3[n];
        _stillLocalScales = new Vector3[n];
        _stillWorldPositions = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            if (_stillParts[i] == null) continue;
            _stillLocalPositions[i] = _stillParts[i].localPosition;
            _stillLocalScales[i] = _stillParts[i].localScale;
        }
    }

    /// <summary>
    /// すぐ下の子のうち、Light 2D が付いているものを集める。
    /// </summary>
    private Transform[] FindLightChildren()
    {
        var list = new System.Collections.Generic.List<Transform>();
        foreach (Transform child in transform)
        {
            if (child.GetComponent<Light2D>() != null) list.Add(child);
        }
        return list.ToArray();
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
    /// 知らせを止めて、大きさと位置をもとに戻す。
    /// </summary>
    private void OnDisable()
    {
        if (_awareness != null && _awareness.OnStateChange != null)
        {
            _awareness.OnStateChange.RemoveListener(OnStateChanged);
        }
        _timer = 0f;
        ResetShape();
    }

    /// <summary>
    /// 「！」になった瞬間に、びっくりを始める。
    /// </summary>
    private void OnStateChanged(AwarenessState state)
    {
        if (state != AwarenessState.Alerted) return;
        _timer = _duration;

        // 光をこの位置に止めておく
        for (int i = 0; i < _stillParts.Length; i++)
        {
            if (_stillParts[i] == null) continue;
            _stillWorldPositions[i] = _stillParts[i].position;
        }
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
            ResetShape();
            return;
        }

        // 最初に大きくふくらみ、だんだん小さく揺れて戻る
        float p = Progress;
        float wobble = Mathf.Sin(p * Mathf.PI * 2f * _wobbleCount) * (1f - p);
        float factor = 1f + (_punchScale - 1f) * wobble;
        transform.localScale = _baseScale * factor;

        // 光は体がふくらんだ分だけ小さくして、もとの大きさに見せる
        for (int i = 0; i < _stillParts.Length; i++)
        {
            if (_stillParts[i] == null) continue;
            _stillParts[i].localScale = factor != 0f ? _stillLocalScales[i] / factor : _stillLocalScales[i];
        }
    }

    /// <summary>
    /// 体が跳ねても、光はびっくりが始まった位置に置いておく（体が動いたあとに直す）。
    /// </summary>
    private void LateUpdate()
    {
        if (!IsReacting) return;

        for (int i = 0; i < _stillParts.Length; i++)
        {
            if (_stillParts[i] == null) continue;
            _stillParts[i].position = _stillWorldPositions[i];
        }
    }

    /// <summary>
    /// 体と光の大きさ・位置をもとに戻す。
    /// </summary>
    private void ResetShape()
    {
        transform.localScale = _baseScale;
        if (_stillParts == null) return;
        for (int i = 0; i < _stillParts.Length; i++)
        {
            if (_stillParts[i] == null) continue;
            _stillParts[i].localPosition = _stillLocalPositions[i];
            _stillParts[i].localScale = _stillLocalScales[i];
        }
    }
}
