using UnityEngine;
using UnityEngine.Rendering.Universal;

// 光が届く範囲。光を出すもの（自機・弾・提灯・サーチライト）に付ける。
// 付ける人：自機・弾（笹）、提灯・サーチライト（佐野）。
// 読む人：敵・ボス（佐野）。OnTriggerEnter2D などで LightArea を見つけたら Kind を見て反応する。
// 範囲は同じ GameObject の Collider2D（Is Trigger をオン）で決める。
// 同じ GameObject に丸い Light 2D と CircleCollider2D があれば、当たり判定の円を光の大きさ（Radius Outer）に自動で合わせる。
// （光の半径は Scale の影響を受けないが、当たり判定は受けるので、Scale で割って合わせる）
// 扇形の光は、Build Cone Collider をオンにして PolygonCollider2D を付けると、扇の形の当たり判定を自動で作る。
[RequireComponent(typeof(Collider2D))]
public class LightArea : MonoBehaviour
{
    [SerializeField] private LightKind _kind;

    [Tooltip("当たり判定の円を、同じ所の Light 2D の Radius Outer に自動で合わせる（丸い CircleCollider2D のときだけ）")]
    [SerializeField] private bool _matchLightRadius = true;

    [Tooltip("扇形の光のとき、PolygonCollider2D を光と同じ扇の形に自動で作る（自機の光など）。ボスのサーチライトは自分で作るのでオフ")]
    [SerializeField] private bool _buildConeCollider = false;

    [Tooltip("扇の弧を何個に分けて作るか。多いほどなめらか")]
    [SerializeField, Range(1, 32)] private int _coneSegments = 8;

    // この光の種類
    public LightKind Kind => _kind;

    // 大きさを合わせる光と当たり判定（どちらかがなければ合わせない）
    private Light2D _light;
    private CircleCollider2D _circle;
    private PolygonCollider2D _polygon;

    // 扇形の当たり判定を作ったときの半径・角度・Scale（変わったときだけ作り直す）
    private float _builtRadius = -1f;
    private float _builtAngle = -1f;
    private Vector3 _builtScale;

    private void Awake()
    {
        // 光の範囲はぶつかる壁ではなく「入ったかどうか」を調べる場所なので、トリガーにしておく必要がある
        Collider2D area = GetComponent<Collider2D>();
        if (!area.isTrigger)
        {
            Debug.LogError($"{name} の LightArea：Collider2D の Is Trigger をオンにしてください", this);
        }

        _light = GetComponent<Light2D>();
        _circle = area as CircleCollider2D;
        _polygon = area as PolygonCollider2D;
        MatchLightRadius();
        BuildConeIfChanged();
    }

    /// <summary>
    /// 光の大きさや Scale が途中で変わっても、毎フレーム当たり判定を合わせる。
    /// </summary>
    private void Update()
    {
        MatchLightRadius();
        BuildConeIfChanged();
    }

    /// <summary>
    /// 光の半径・角度・Scale が変わっていたら、PolygonCollider2D を光と同じ扇の形に作り直す。
    /// </summary>
    private void BuildConeIfChanged()
    {
        if (!_buildConeCollider || _light == null || _polygon == null) return;
        if (_light.lightType != Light2D.LightType.Point) return;

        float radius = _light.pointLightOuterRadius;
        float angle = _light.pointLightOuterAngle;
        Vector3 scale = transform.lossyScale;
        if (Mathf.Approximately(radius, _builtRadius) && Mathf.Approximately(angle, _builtAngle) && scale == _builtScale) return;

        _builtRadius = radius;
        _builtAngle = angle;
        _builtScale = scale;

        // 丸い光なら円、細い光なら扇にする
        bool fullCircle = angle >= 359.9f;
        int segments = Mathf.Max(fullCircle ? 16 : 1, _coneSegments);
        float halfAngle = fullCircle ? 180f : angle * 0.5f;

        // 光の半径は Scale の影響を受けないが、当たり判定は受けるので、Scale で割ってそろえる
        float scaleX = Mathf.Abs(scale.x) > 0.0001f ? scale.x : 1f;
        float scaleY = Mathf.Abs(scale.y) > 0.0001f ? scale.y : 1f;

        // 扇は光の出どころ（0, 0）と弧の点。円は弧の点だけ
        int start = fullCircle ? 0 : 1;
        int arcCount = fullCircle ? segments : segments + 1;
        Vector2[] points = new Vector2[start + arcCount];
        for (int i = 0; i < arcCount; i++)
        {
            // Light 2D の扇は、オブジェクトの上（y）の向きを真ん中にして開く
            float a = Mathf.Lerp(-halfAngle, halfAngle, (float)i / segments) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            points[start + i] = new Vector2(direction.x * radius / scaleX, direction.y * radius / scaleY);
        }

        _polygon.pathCount = 1;
        _polygon.SetPath(0, points);
    }

    /// <summary>
    /// 当たり判定の円の半径を、光の Radius Outer と同じ大きさにする。
    /// </summary>
    private void MatchLightRadius()
    {
        if (!_matchLightRadius || _light == null || _circle == null) return;

        // 丸い光（Point で 360 度）のときだけ。扇形の光は円では表せないので合わせない
        if (_light.lightType != Light2D.LightType.Point || _light.pointLightOuterAngle < 359.9f) return;

        // CircleCollider2D は、Scale の x と y の大きい方で大きさが変わる
        Vector3 scale = transform.lossyScale;
        float s = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
        if (s <= 0.0001f) return;

        float radius = _light.pointLightOuterRadius / s;
        if (!Mathf.Approximately(_circle.radius, radius))
        {
            _circle.radius = radius;
        }
    }
}
