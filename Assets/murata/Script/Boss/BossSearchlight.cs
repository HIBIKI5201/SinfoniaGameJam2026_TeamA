using UnityEngine;
using UnityEngine.Rendering.Universal;

// 提灯の光をサーチライトのように首振りさせる。光と同じ扇形の当たり判定も作る
// 提灯（BossLantern）と同じ GameObject に付ける。Light 2D は Point にして、角度（Outer Angle）を絞ると細長い光になる
// Light 2D は Transform の上向き（y）を照らすので、GameObject を回して向きを変える
// 再生中にインスペクターで数値（この部品の欄や Light 2D の半径・角度）を変えても、すぐ反映される
[RequireComponent(typeof(Light2D))]
[RequireComponent(typeof(PolygonCollider2D))]
public class BossSearchlight : MonoBehaviour
{
    // 真ん中の向き（度）。0 で上、90 で左、180 で下。ボスは左を向いているので 90 が正面
    // BossSearchlightPhase の Align Beams がオンのときは、そちらで決め直される
    [SerializeField, Tooltip("首振りの真ん中の向き（度）。0 で上、90 で左。Align Beams がオンのときは Phase が決め直すので使われない")] private float _centerAngle = 90f;

    // 真ん中から片側に振る角度（度）。Align Beams がオンのときは、そちらで決め直される
    [SerializeField, Tooltip("首振りの幅（度）。真ん中から片側にどれだけ振る。Align Beams がオンのときは Phase が決め直すので使われない")] private float _swingAngle = 45f;

    // 1 往復にかかる秒数（速さ 1 倍のとき）
    [SerializeField, Tooltip("1 往復にかかる秒数（速さ 1 倍のとき）。小さいほど速い。光をそろえるなら全部の提灯で同じ値にする")] private float _swingPeriod = 6f;

    // 首振りのずれ（0〜1 で 1 往復分）。Align Beams がオフのとき、提灯ごとに変えるとばらばらに動く
    [SerializeField, Tooltip("首振りのずれ（1 で 1 往復分）。Align Beams がオフのときだけ使う"), Range(0f, 1f)] private float _phaseOffset;

    // 光ごとの小さな揺れの大きさ（度）。0 で揺れない。大きくしすぎると隙間がなくなる
    [SerializeField, Tooltip("この光だけの小さな揺れの大きさ（度）。0 で揺れない。大きいと光の間の隙間が狭くなる")] private float _wobbleAngle = 4f;

    // 光ごとの小さな揺れの速さ
    [SerializeField, Tooltip("小さな揺れの速さ")] private float _wobbleSpeed = 0.6f;

    // 当たり判定の扇の弧を何分割するか（多いほど光の形に近い）
    [SerializeField, Tooltip("当たり判定の扇の丸い部分を何本の線で作るか。ふつうは触らなくていい")] private int _arcSegments = 8;

    private Light2D _light;
    private PolygonCollider2D _area;

    // 首振りの進み具合（1 で 1 往復）
    private float _phase;

    // 揺れ方を光ごとに変えるための値
    private float _wobbleSeed;

    // 当たり判定を作ったときの光の半径・角度（変わったら作り直す）
    private float _builtRadius = -1f;
    private float _builtAngle = -1f;

    // 首振りの速さの倍率。BossSearchlightPhase が残りの提灯の数などで変える
    public float SpeedMultiplier { get; set; } = 1f;

    // 首振りするか。周回のとき（丸い光）は首を振らない
    public bool SwingEnabled { get; set; } = true;

    /// <summary>
    /// 光の形に合わせて当たり判定を作り、最初の向きにする。
    /// </summary>
    private void Awake()
    {
        _light = GetComponent<Light2D>();
        _area = GetComponent<PolygonCollider2D>();
        _phase = _phaseOffset;
        _wobbleSeed = Random.Range(0f, 100f);

        RebuildAreaIfChanged();
        ApplyRotation();
    }

    /// <summary>
    /// 時間で首を振る。光の形が変わっていたら当たり判定を作り直す。
    /// </summary>
    private void Update()
    {
        RebuildAreaIfChanged();

        if (!SwingEnabled)
        {
            transform.localRotation = Quaternion.identity;
            return;
        }

        if (_swingPeriod > 0f)
        {
            _phase += Time.deltaTime * SpeedMultiplier / _swingPeriod;
        }
        ApplyRotation();
    }

    /// <summary>
    /// 真ん中の向きと首振りの幅を決め直す。首振りの進み具合はそのまま。
    /// </summary>
    public void Arrange(float centerAngle, float swingAngle)
    {
        _centerAngle = centerAngle;
        _swingAngle = swingAngle;
    }

    /// <summary>
    /// 光の長さ（半径）・明るい芯の半径・幅（角度、360 で丸い光）を決め直す。当たり判定は次の Update で作り直す。
    /// </summary>
    public void SetLightShape(float outerRadius, float innerRadius, float angle)
    {
        _light.pointLightOuterRadius = outerRadius;
        _light.pointLightInnerRadius = Mathf.Min(innerRadius, outerRadius);
        _light.pointLightOuterAngle = angle;

        // 内側の明るいところは半分の幅（丸い光なら丸のまま）
        _light.pointLightInnerAngle = angle >= 360f ? 360f : angle * 0.5f;
    }

    /// <summary>
    /// 首振りの進み具合を最初に戻す。光をそろえるときに全部の提灯で呼ぶ。
    /// </summary>
    public void ResetPhase()
    {
        _phase = 0f;
    }

    /// <summary>
    /// 今の進み具合と揺れに合わせて向きを変える。
    /// </summary>
    private void ApplyRotation()
    {
        float swing = Mathf.Sin(_phase * Mathf.PI * 2f) * _swingAngle;

        // パーリンノイズは 0〜1 なので、-1〜1 にしてから揺れの大きさをかける
        float wobble = (Mathf.PerlinNoise(_wobbleSeed, Time.time * _wobbleSpeed) * 2f - 1f) * _wobbleAngle;

        transform.localRotation = Quaternion.Euler(0f, 0f, _centerAngle + swing + wobble);
    }

    /// <summary>
    /// Light 2D の半径か角度が前と変わっていたら、扇形の当たり判定を作り直す。
    /// </summary>
    private void RebuildAreaIfChanged()
    {
        float radius = _light.pointLightOuterRadius;
        float angle = _light.pointLightOuterAngle;
        if (Mathf.Approximately(radius, _builtRadius) && Mathf.Approximately(angle, _builtAngle)) return;

        _builtRadius = radius;
        _builtAngle = angle;

        // 丸い光なら円、細い光なら扇にする（円は角が目立たないように 16 分割以上）
        bool fullCircle = angle >= 359.9f;
        int segments = Mathf.Max(fullCircle ? 16 : 1, _arcSegments);
        float halfAngle = fullCircle ? 180f : angle * 0.5f;

        // Light 2D の点光源は親のスケールを受けない（半径がそのままワールドの長さ）が、
        // 当たり判定は受けるので、スケールで割って同じ大きさにそろえる
        Vector3 scale = transform.lossyScale;
        float scaleX = Mathf.Abs(scale.x) > 0.0001f ? scale.x : 1f;
        float scaleY = Mathf.Abs(scale.y) > 0.0001f ? scale.y : 1f;

        // 扇は光の出どころ（0, 0）＋弧の点。円は弧の点だけ（最後の点は最初と重なるので入れない）
        int start = fullCircle ? 0 : 1;
        int arcCount = fullCircle ? segments : segments + 1;
        Vector2[] points = new Vector2[start + arcCount];
        for (int i = 0; i < arcCount; i++)
        {
            float a = Mathf.Lerp(-halfAngle, halfAngle, (float)i / segments) * Mathf.Deg2Rad;

            // 上向き（y）を a だけ左に回した向き
            Vector2 direction = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            points[start + i] = new Vector2(direction.x * radius / scaleX, direction.y * radius / scaleY);
        }

        _area.isTrigger = true;
        _area.pathCount = 1;
        _area.SetPath(0, points);
    }
}
