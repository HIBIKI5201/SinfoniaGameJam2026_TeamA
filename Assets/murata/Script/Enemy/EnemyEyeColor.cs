using UnityEngine;

// 敵の目の色を、気づき具合に合わせて変える（ふだん・？は白、！は赤）
// 目は暗闇でも見えるように、ライトに関係なく光る絵（Sprite-Unlit-Default）にしておく
// 目に Light 2D は付けない（付けると体が照らされて、暗闇でも姿が見えてしまうため）
// 敵の Prefab の一番上（EnemyAwearness と同じ所）に付け、Eye に目の SpriteRenderer を入れる
[RequireComponent(typeof(EnemyAwearness))]
public class EnemyEyeColor : MonoBehaviour
{
    [Tooltip("色を変える目の絵")]
    [SerializeField] private SpriteRenderer _eye;

    [Tooltip("ふだんと「？」のときの目の色")]
    [SerializeField] private Color _normalColor = Color.white;

    [Tooltip("「！」のときの目の色")]
    [SerializeField] private Color _alertColor = new Color(1f, 0.1f, 0.1f);

    [Tooltip("「！」になった瞬間に、目を少し大きくする倍率（1 なら変えない）")]
    [SerializeField] private float _alertEyeScale = 1.4f;

    [Tooltip("オンにすると、ふだん（何も気づいていないとき）は目を消す。「？」「！」のときだけ光る")]
    [SerializeField] private bool _hideWhenNormal;

    private EnemyAwearness _awareness;

    // 目のもとの大きさ
    private Vector3 _eyeBaseScale;

    /// <summary>
    /// 使う部品を探し、目のもとの大きさを覚える。
    /// </summary>
    private void Awake()
    {
        _awareness = GetComponent<EnemyAwearness>();
        if (_eye != null) _eyeBaseScale = _eye.transform.localScale;
        Apply(AwarenessState.Normal);
    }

    /// <summary>
    /// 気づき具合が変わったら知らせてもらう。
    /// </summary>
    private void OnEnable()
    {
        if (_awareness != null && _awareness.OnStateChange != null)
        {
            _awareness.OnStateChange.AddListener(Apply);
            Apply(_awareness.CurrentState);
        }
    }

    /// <summary>
    /// 知らせを止める。
    /// </summary>
    private void OnDisable()
    {
        if (_awareness != null && _awareness.OnStateChange != null)
        {
            _awareness.OnStateChange.RemoveListener(Apply);
        }
    }

    /// <summary>
    /// 状態に合わせて目の色と大きさを変える。
    /// </summary>
    private void Apply(AwarenessState state)
    {
        if (_eye == null) return;

        bool alerted = state == AwarenessState.Alerted;
        _eye.enabled = !_hideWhenNormal || state != AwarenessState.Normal;
        _eye.color = alerted ? _alertColor : _normalColor;
        _eye.transform.localScale = alerted ? _eyeBaseScale * _alertEyeScale : _eyeBaseScale;
    }
}
