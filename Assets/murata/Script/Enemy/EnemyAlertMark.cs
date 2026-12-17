using TMPro;
using UnityEngine;

// 敵の頭の上に「？」「！」のマークと、？の丸いゲージを出す
// ふだん：何も出さない
// ？：黄色の「?」と、そのまわりに丸いゲージ（たまった分だけ線がのびる。満タンで一周）
// ！：赤い「!」。出た瞬間にぽんと大きくなり、そのあとゆっくり脈打つ
// 文字（TextMeshPro）と線（LineRenderer）はライトに関係なく光るので、暗闇でも見える
// マークは敵の子にしない（敵が傾いたり、びっくりでふくらんだりしても、マークはまっすぐ同じ大きさのまま）
// 使い方：敵の Prefab の一番上（EnemyAwearness と同じ所）に付けるだけ。マークはこのスクリプトが作る
[RequireComponent(typeof(EnemyAwearness))]
public class EnemyAlertMark : MonoBehaviour
{
    [Header("位置と大きさ")]
    [Tooltip("敵の中心から、どれだけ上に出すか（マス）")]
    [SerializeField] private float _height = 1.1f;

    [Tooltip("文字の大きさ")]
    [SerializeField] private float _fontSize = 7f;

    [Tooltip("丸いゲージの半径（マス）")]
    [SerializeField] private float _ringRadius = 0.42f;

    [Tooltip("丸いゲージの線の太さ（マス）")]
    [SerializeField] private float _ringWidth = 0.08f;

    [Header("色")]
    [Tooltip("「？」とゲージの色")]
    [SerializeField] private Color _suspiciousColor = new Color(1f, 0.85f, 0.2f);

    [Tooltip("「！」の色")]
    [SerializeField] private Color _alertColor = new Color(1f, 0.2f, 0.25f);

    [Tooltip("ゲージのたまっていない所の濃さ（0 で見えない）")]
    [SerializeField, Range(0f, 1f)] private float _ringBackAlpha = 0.25f;

    [Header("「！」の動き")]
    [Tooltip("出た瞬間に、何倍まで大きくするか")]
    [SerializeField] private float _popScale = 1.8f;

    [Tooltip("大きくしたところから、もとに戻るまでの秒数")]
    [SerializeField] private float _popTime = 0.25f;

    [Tooltip("脈打つ速さ（1 秒に何回）。0 なら脈打たない")]
    [SerializeField] private float _pulsePerSecond = 2f;

    [Header("描き方")]
    [Tooltip("線に使うマテリアル。空なら Sprites/Default で作る（Sprite-Unlit-Default を入れておくとよい）")]
    [SerializeField] private Material _lineMaterial;

    [Tooltip("描く順番のソーティングレイヤー")]
    [SerializeField] private string _sortingLayerName = "Effect";

    [Tooltip("ソーティングレイヤーの中での順番")]
    [SerializeField] private int _sortingOrder = 10;

    // 丸を何個の点で描くか
    private const int RingSegments = 40;

    private EnemyAwearness _awareness;

    // 作ったマーク一式
    private GameObject _root;
    private TextMeshPro _text;
    private LineRenderer _ringBack;
    private LineRenderer _ringFill;

    // 今の状態とゲージ
    private AwarenessState _state = AwarenessState.Normal;
    private float _gauge;

    // 「！」が出てからの秒数
    private float _alertTime;

    /// <summary>
    /// 使う部品を探し、マークを作る。
    /// </summary>
    private void Awake()
    {
        _awareness = GetComponent<EnemyAwearness>();
        CreateMark();
        Apply();
    }

    /// <summary>
    /// 気づき具合とゲージが変わったら知らせてもらう。
    /// </summary>
    private void OnEnable()
    {
        if (_awareness == null) return;

        if (_awareness.OnStateChange != null) _awareness.OnStateChange.AddListener(OnStateChanged);
        if (_awareness.OnGaugeChanged != null) _awareness.OnGaugeChanged.AddListener(OnGaugeChanged);

        _state = _awareness.CurrentState;
        _gauge = _awareness.GaugeNormalized;
        Apply();
    }

    /// <summary>
    /// 知らせを止めて、マークを隠す。
    /// </summary>
    private void OnDisable()
    {
        if (_awareness != null)
        {
            if (_awareness.OnStateChange != null) _awareness.OnStateChange.RemoveListener(OnStateChanged);
            if (_awareness.OnGaugeChanged != null) _awareness.OnGaugeChanged.RemoveListener(OnGaugeChanged);
        }
        if (_root != null) _root.SetActive(false);
    }

    /// <summary>
    /// 敵が消えたら、マークも一緒に消す（マークは敵の子ではないため）。
    /// </summary>
    private void OnDestroy()
    {
        if (_root != null) Destroy(_root);
    }

    /// <summary>
    /// 状態が変わったら表示を切り替える。
    /// </summary>
    private void OnStateChanged(AwarenessState state)
    {
        if (state == AwarenessState.Alerted && _state != AwarenessState.Alerted) _alertTime = 0f;
        _state = state;
        Apply();
    }

    /// <summary>
    /// ゲージが変わったら、丸いゲージを描き直す。
    /// </summary>
    private void OnGaugeChanged(float value)
    {
        _gauge = Mathf.Clamp01(value);
        if (_state == AwarenessState.Suspicious) DrawFill(_gauge);
    }

    /// <summary>
    /// マークを敵の頭の上に動かし、「！」をぽんと出して脈打たせる。
    /// </summary>
    private void LateUpdate()
    {
        if (_root == null || !_root.activeSelf) return;

        _root.transform.position = transform.position + Vector3.up * _height;

        if (_state != AwarenessState.Alerted) return;

        _alertTime += Time.deltaTime;
        float scale = 1f;
        if (_popTime > 0f && _alertTime < _popTime)
        {
            // 大きいところから 1 倍へ、だんだんゆっくり戻る
            float t = _alertTime / _popTime;
            scale = Mathf.Lerp(_popScale, 1f, 1f - (1f - t) * (1f - t));
        }
        else if (_pulsePerSecond > 0f)
        {
            scale = 1f + 0.12f * Mathf.Sin((_alertTime - _popTime) * Mathf.PI * 2f * _pulsePerSecond);
        }
        _text.transform.localScale = Vector3.one * scale;
    }

    /// <summary>
    /// 今の状態に合わせて、マークとゲージを出したり隠したりする。
    /// </summary>
    private void Apply()
    {
        if (_root == null) return;

        bool show = _state != AwarenessState.Normal && isActiveAndEnabled;
        _root.SetActive(show);
        if (!show) return;

        _root.transform.position = transform.position + Vector3.up * _height;

        if (_state == AwarenessState.Alerted)
        {
            _text.text = "!";
            _text.color = _alertColor;
            _ringBack.enabled = false;
            _ringFill.enabled = false;
        }
        else
        {
            _text.text = "?";
            _text.color = _suspiciousColor;
            _text.transform.localScale = Vector3.one;
            _ringBack.enabled = true;
            _ringFill.enabled = true;
            DrawFill(_gauge);
        }
    }

    /// <summary>
    /// マーク一式（文字・ゲージの下地・ゲージ）を作る。
    /// </summary>
    private void CreateMark()
    {
        _root = new GameObject($"{name}_AlertMark");

        // 文字
        GameObject textObject = new GameObject("Text");
        textObject.transform.SetParent(_root.transform, false);
        _text = textObject.AddComponent<TextMeshPro>();
        _text.fontSize = _fontSize;
        _text.fontStyle = FontStyles.Bold;
        _text.alignment = TextAlignmentOptions.Center;
        _text.rectTransform.sizeDelta = new Vector2(2f, 2f);
        _text.sortingLayerID = SortingLayer.NameToID(_sortingLayerName);
        _text.sortingOrder = _sortingOrder + 1;

        // 丸いゲージ（下地は一周、ゲージはたまった分だけ）
        Material material = _lineMaterial != null ? _lineMaterial : new Material(Shader.Find("Sprites/Default"));
        _ringBack = CreateLine("RingBack", material, _sortingOrder);
        _ringFill = CreateLine("RingFill", material, _sortingOrder + 1);

        Color back = _suspiciousColor;
        back.a = _ringBackAlpha;
        _ringBack.startColor = back;
        _ringBack.endColor = back;
        _ringFill.startColor = _suspiciousColor;
        _ringFill.endColor = _suspiciousColor;

        DrawArc(_ringBack, 1f);
        _root.SetActive(false);
    }

    /// <summary>
    /// 線を 1 本作る。マークの中心からの位置で描く。
    /// </summary>
    private LineRenderer CreateLine(string lineName, Material material, int order)
    {
        GameObject lineObject = new GameObject(lineName);
        lineObject.transform.SetParent(_root.transform, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = material;
        line.startWidth = _ringWidth;
        line.endWidth = _ringWidth;
        line.numCapVertices = 2;
        line.sortingLayerName = _sortingLayerName;
        line.sortingOrder = order;
        return line;
    }

    /// <summary>
    /// ゲージの線を、たまった割合だけ描く。
    /// </summary>
    private void DrawFill(float amount)
    {
        if (_ringFill == null) return;
        DrawArc(_ringFill, amount);
    }

    /// <summary>
    /// 真上から時計回りに、amount（0〜1）の割合だけ丸い線を描く。
    /// </summary>
    private void DrawArc(LineRenderer line, float amount)
    {
        amount = Mathf.Clamp01(amount);
        int count = Mathf.Max(2, Mathf.CeilToInt(RingSegments * amount) + 1);
        line.positionCount = amount <= 0f ? 0 : count;
        if (amount <= 0f) return;

        for (int i = 0; i < count; i++)
        {
            // 真上（90 度）から、時計回り（角度を減らす向き）に進む
            float t = (float)i / (count - 1) * amount;
            float angle = (90f - t * 360f) * Mathf.Deg2Rad;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * _ringRadius);
        }
    }
}
